// ============================================================================
// RedeNavegacaoEditor.cs  (só Editor)
// Ferramentas da rede de pontos do modo Navegação por Setas:
//   - Viana > Navegação > Gerar rede : apaga os pontos que existam e gera uma rede nova.
//   - Viana > Navegação > Validar    : procura problemas (pontos dentro de paredes, sem chão,
//                                       sem vizinhos, ligações que atravessam paredes...).
//
// Como a rede é gerada (Gerar rede):
//   1. Faz uma NavMesh TEMPORÁRIA a partir dos colliders do modelo (Viana_STARTS_Modelo).
//      Ela diz onde uma pessoa consegue andar (chão, escadas, rampas). É apagada no fim:
//      não fica nada no projeto nem na cena.
//   2. Lança raios de cima para baixo numa grelha fina (0,75 m): cada chão atingido é um "candidato".
//      Só ficam candidatos sobre chão andável, com ~0,5 m de folga às paredes e alcançáveis a pé
//      a partir da posição inicial do Jogador (assim ficam de fora telhados e sítios fechados).
//   3. Põe primeiro um ponto junto a cada POI (dentro da zona de ativação e com vista para o marcador).
//      Depois escolhe candidatos, os mais afastados das paredes primeiro, a pelo menos 3,5 m uns dos outros.
//   4. Liga como vizinhos os pontos com linha de vista direta (raios a 0,5 m, 1 m e 1,6 m do chão)
//      e com um caminho a pé quase em linha reta (para não "atravessar" paredes nem saltar pisos).
//   5. Onde dois pontos estão perto a pé mas longe na rede (uma porta, um vão, umas escadas),
//      acrescenta pontos "ponte" ao longo do caminho a pé.
//   6. Tira ligações redundantes (quase na mesma direção de outra mais curta), para não haver
//      setas sobrepostas.
// Depois de gerar, os pontos podem mover-se e ligar-se à mão; o Validar ajuda a confirmar.
// ============================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;  // NavMesh, NavMeshBuilder: só para saber onde se anda

namespace Viana.EditorTools
{
    public static class RedeNavegacaoEditor
    {
        // ---------------- Valores ajustáveis ----------------

        const string NomeModelo = "Viana_STARTS_Modelo";
        const string NomeRede = "PontosNavegacao";

        const float Espacamento = 3.5f;          // distância mínima entre pontos (m)
        const float PassoGrelha = 0.75f;         // passo da grelha de candidatos (m)
        const float MargemExterior = 5f;         // quanto do exterior à volta do edifício se cobre (m)
        const float DistanciaParede = 0.5f;      // folga mínima às paredes (m)
        const float DistanciaParedePonte = 0.35f;// folga mínima nos pontos "ponte" (portas estreitas)
        const float RaioAgente = 0.3f;           // igual ao CharacterController do Jogador
        const float AlturaAgente = 1.8f;
        const float DegrauMaximo = 0.35f;
        const float DistanciaMaxLigacao = 7.5f;  // dois pontos mais afastados do que isto não se ligam
        const float AnguloRedundante = 35f;      // graus: ligações quase na mesma direção de outra mais curta saem
        const float DistanciaFusao = 2.2f;       // pontos mais perto do que isto (no mesmo piso) juntam-se num só
        const float MesmoPisoAltura = 1.2f;      // diferença de altura até à qual dois pontos estão "no mesmo sítio"
        const float DistanciaSemCobertura = 4.5f;// chão andável a mais do que isto de um ponto conta como "sem cobertura"

        // Chãos onde NÃO se põem pontos (coberturas e zonas técnicas: não fazem parte da visita),
        // pelo início do nome da peça do modelo.
        static readonly string[] ChaosExcluidos = { "Cobertura", "Terraco_Plataforma_Tecnica", "Casa_Giratoria_Paredes" };

        // PASSAGENS que a NavMesh não consegue seguir, mas por onde se passa (ligadas à força).
        // Cada passagem é uma lista de posições aproximadas, pela ordem; o gerador encosta-as ao chão.
        // Escada interior: é em U, à volta do elevador, e o patamar em leque tem um degrau irregular
        // (~0,5 m) que a NavMesh não sobe. Sem esta passagem, o piso 1 ficava sem pontos.
        static readonly Vector3[][] Passagens =
        {
            new[]
            {
                new Vector3(0.8f, 0.0f, 0.9f),    // fundo da escada (piso 0)
                new Vector3(0.8f, 1.1f, 3.0f),    // meio do primeiro lanço
                new Vector3(-0.3f, 2.2f, 4.25f),  // patamar
                new Vector3(-1.6f, 3.6f, 3.0f),   // meio do segundo lanço
                new Vector3(-1.4f, 4.5f, 0.3f),   // chegada ao piso 1
            },
        };

        // ---------------- Estado durante a geração ----------------

        static HashSet<Collider> collidersModelo;  // só estes contam como paredes/chão
        static NavMeshQueryFilter filtro;
        static readonly List<Vector3> origensAlcance = new List<Vector3>();  // um ponto é bom se se chega a ele a pé a partir de uma destas

        // Um ponto da rede enquanto está a ser gerado.
        class Pt
        {
            public Vector3 pos;      // no chão real (collider)
            public Vector3 posNav;   // na NavMesh (para os caminhos)
            public float folga;      // distância à parede mais próxima (m)
            public string poiId;
            public Vector3 alvoPoi;  // posição do marcador do POI (para virar a câmara)
            public bool passagem;    // ponto de uma passagem forçada (escada interior)
            public readonly HashSet<Pt> viz = new HashSet<Pt>();
        }

        struct Candidato
        {
            public Vector3 pos, posNav;
            public float folga;
        }

        // =====================================================================
        // Gerar rede
        // =====================================================================

        [MenuItem("Viana/Navegação/Gerar rede")]
        public static void Gerar()
        {
            GameObject modelo = GameObject.Find(NomeModelo);
            if (modelo == null) { Debug.LogError("[Navegação] Não encontrei o objeto \"" + NomeModelo + "\" na cena aberta."); return; }

            PrepararColliders(modelo);
            bool backfacesAntes = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;  // apanha paredes feitas de um só plano (vidros)
            Physics.SyncTransforms();

            NavMeshDataInstance instancia = new NavMeshDataInstance();
            NavMeshData dados = null;
            try
            {
                EditorUtility.DisplayProgressBar("Rede de navegação", "A calcular onde se pode andar...", 0.05f);
                Bounds limites = LimitesEdificio();
                dados = ConstruirNavMesh(modelo, limites);
                instancia = NavMesh.AddNavMeshData(dados);

                if (!DefinirOrigem(modelo)) return;
                List<Pt> pontos = new List<Pt>();
                List<Pt[]> cadeiasPassagem = ColocarPassagens(pontos);

                EditorUtility.DisplayProgressBar("Rede de navegação", "A procurar chão andável...", 0.2f);
                List<Candidato> candidatos = ProcurarCandidatos(limites);

                EditorUtility.DisplayProgressBar("Rede de navegação", "A colocar os pontos...", 0.45f);
                ColocarPontosPoi(pontos);
                EscolherPontos(candidatos, pontos);
                foreach (Pt[] cadeia in cadeiasPassagem)
                    for (int k = 0; k + 1 < cadeia.Length; k++) Ligar(cadeia[k], cadeia[k + 1]);

                EditorUtility.DisplayProgressBar("Rede de navegação", "A ligar vizinhos...", 0.6f);
                LigarTodos(pontos);

                EditorUtility.DisplayProgressBar("Rede de navegação", "A passar portas e escadas...", 0.75f);
                int pontes = CriarPontes(pontos);
                int fundidos = Fundir(pontos);
                if (fundidos > 0) Debug.Log("[Navegação] " + fundidos + " pontos demasiado próximos foram juntados.");

                Podar(pontos);
                int componentes = ContarComponentes(pontos, null);

                EditorUtility.DisplayProgressBar("Rede de navegação", "A criar os objetos...", 0.9f);
                CriarObjetos(pontos);

                int ligacoes = 0;
                foreach (Pt p in pontos) ligacoes += p.viz.Count;
                Debug.Log("[Navegação] Rede gerada: " + pontos.Count + " pontos, " + (ligacoes / 2) + " ligações, " +
                          pontes + " pontos ponte, " + componentes + " grupo(s) ligado(s)" +
                          (componentes > 1 ? " (há zonas isoladas: corre Viana > Navegação > Validar)." : "."));
                RelatorioCobertura(candidatos, pontos);
            }
            finally
            {
                if (instancia.valid) NavMesh.RemoveNavMeshData(instancia);
                if (dados != null) Object.DestroyImmediate(dados);
                Physics.queriesHitBackfaces = backfacesAntes;
                EditorUtility.ClearProgressBar();
            }
        }

        // Guarda os colliders sólidos do modelo: são os únicos que contam como paredes e chão.
        static void PrepararColliders(GameObject modelo)
        {
            collidersModelo = new HashSet<Collider>();
            foreach (Collider c in modelo.GetComponentsInChildren<Collider>())
                if (c.enabled && !c.isTrigger) collidersModelo.Add(c);
        }

        // Caixa do edifício (sem o terreno) mais a margem do exterior.
        static Bounds LimitesEdificio()
        {
            Bounds b = new Bounds();
            bool primeiro = true;
            foreach (Collider c in collidersModelo)
            {
                if (c.name == "Terreno") continue;
                if (primeiro) { b = c.bounds; primeiro = false; } else b.Encapsulate(c.bounds);
            }
            b.Expand(new Vector3(MargemExterior * 2f, 0f, MargemExterior * 2f));
            return b;
        }

        // NavMesh temporária a partir dos colliders do modelo. Usa uma cópia das definições do
        // agente "Humanoid" com as medidas do Jogador (não altera as definições do projeto).
        static NavMeshData ConstruirNavMesh(GameObject modelo, Bounds limites)
        {
            List<NavMeshBuildSource> fontes = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(modelo.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                                          new List<NavMeshBuildMarkup>(), fontes);

            NavMeshBuildSettings s = NavMesh.GetSettingsByIndex(0);
            s.agentRadius = RaioAgente;
            s.agentHeight = AlturaAgente;
            s.agentClimb = DegrauMaximo;
            s.agentSlope = 45f;
            s.overrideVoxelSize = true;
            s.voxelSize = 0.08f;
            filtro = new NavMeshQueryFilter { agentTypeID = s.agentTypeID, areaMask = NavMesh.AllAreas };

            Bounds b = limites;
            b.Expand(new Vector3(2f, 6f, 2f));
            return NavMeshBuilder.BuildNavMeshData(s, fontes, b, Vector3.zero, Quaternion.identity);
        }

        // A origem é a posição do Jogador (ou do primeiro POI): os pontos têm de ser alcançáveis a pé a partir dela.
        static bool DefinirOrigem(GameObject modelo)
        {
            List<Vector3> tentativas = new List<Vector3>();
            GameObject jogador = GameObject.FindGameObjectWithTag("Player");
            if (jogador != null) tentativas.Add(jogador.transform.position);
            foreach (POITrigger poi in Object.FindObjectsByType<POITrigger>(FindObjectsSortMode.InstanceID))
                tentativas.Add(poi.transform.position);

            origensAlcance.Clear();
            foreach (Vector3 t in tentativas)
            {
                NavMeshHit h;
                if (NavMesh.SamplePosition(t, out h, 3f, filtro)) { origensAlcance.Add(h.position); return true; }
            }
            Debug.LogError("[Navegação] Não consegui pôr o Jogador nem nenhum POI sobre chão andável.");
            return false;
        }

        // Cria os pontos das passagens (ver "Passagens" lá em cima). A chegada de cada passagem passa a
        // contar como origem: o que se alcança a pé a partir dela também entra na rede (ex.: o piso 1).
        static List<Pt[]> ColocarPassagens(List<Pt> pontos)
        {
            List<Pt[]> cadeias = new List<Pt[]>();
            foreach (Vector3[] passagem in Passagens)
            {
                List<Pt> cadeia = new List<Pt>();
                foreach (Vector3 aprox in passagem)
                {
                    Vector3 chao;
                    if (!ChaoPorBaixo(aprox + Vector3.up * 0.4f, out chao, 1.4f))
                    {
                        Debug.LogWarning("[Navegação] Passagem: não há chão perto de " + aprox + ". Corrige a lista \"Passagens\" no RedeNavegacaoEditor.");
                        cadeia = null;
                        break;
                    }
                    NavMeshHit nh;
                    Vector3 nav = NavMesh.SamplePosition(chao, out nh, 0.6f, filtro) ? nh.position : chao;
                    cadeia.Add(new Pt { pos = chao, posNav = nav, folga = DistanciaParedePonte, passagem = true });
                }
                if (cadeia == null) continue;
                pontos.AddRange(cadeia);
                cadeias.Add(cadeia.ToArray());
                origensAlcance.Add(cadeia[cadeia.Count - 1].posNav);
            }
            return cadeias;
        }

        // ---------------- Candidatos ----------------

        static List<Candidato> ProcurarCandidatos(Bounds limites)
        {
            List<Candidato> lista = new List<Candidato>();
            float topo = limites.max.y + 2f;
            float comprimento = topo - limites.min.y + 4f;
            NavMeshPath caminho = new NavMeshPath();

            for (float x = limites.min.x; x <= limites.max.x; x += PassoGrelha)
                for (float z = limites.min.z; z <= limites.max.z; z += PassoGrelha)
                {
                    RaycastHit[] acertos = Physics.RaycastAll(new Vector3(x, topo, z), Vector3.down, comprimento, ~0, QueryTriggerInteraction.Ignore);
                    foreach (RaycastHit h in acertos)
                    {
                        if (!collidersModelo.Contains(h.collider) || h.normal.y < 0.7f) continue;  // só chão do modelo
                        if (ChaoExcluido(h.collider)) continue;
                        Candidato c;
                        if (!AvaliarPosicao(h.point, DistanciaParede, out c)) continue;
                        if (!Alcancavel(c.posNav, caminho)) continue;
                        lista.Add(c);
                    }
                }
            return lista;
        }

        // Verifica se uma posição serve para um ponto: sobre a NavMesh, com folga às paredes,
        // com chão real (collider) por baixo e sem nada a ocupar o espaço do corpo.
        static bool AvaliarPosicao(Vector3 alvo, float folgaMinima, out Candidato c)
        {
            c = new Candidato();
            NavMeshHit nh;
            if (!NavMesh.SamplePosition(alvo, out nh, 0.4f, filtro)) return false;
            if (Mathf.Abs(nh.position.y - alvo.y) > 0.35f) return false;

            NavMeshHit borda;
            if (!NavMesh.FindClosestEdge(nh.position, out borda, filtro)) return false;
            float folga = borda.distance + RaioAgente;  // a NavMesh já fica a RaioAgente das paredes
            if (folga < folgaMinima) return false;

            Vector3 chao;
            if (!ChaoPorBaixo(nh.position, out chao)) return false;
            if (DentroDeGeometria(chao)) return false;

            c.pos = chao;
            c.posNav = nh.position;
            c.folga = folga;
            return true;
        }

        static bool Alcancavel(Vector3 posNav, NavMeshPath caminho)
        {
            foreach (Vector3 o in origensAlcance)
                if (NavMesh.CalculatePath(o, posNav, filtro, caminho) && caminho.status == NavMeshPathStatus.PathComplete) return true;
            return false;
        }

        static bool ChaoExcluido(Collider c)
        {
            foreach (string nome in ChaosExcluidos)
                if (c.name.StartsWith(nome)) return true;
            return false;
        }

        // Diz na Consola se ficou chão andável longe de todos os pontos, agrupado por zonas de ~6 m.
        static void RelatorioCobertura(List<Candidato> candidatos, List<Pt> pontos)
        {
            Dictionary<Vector3Int, int> zonas = new Dictionary<Vector3Int, int>();
            foreach (Candidato c in candidatos)
                if (PontoPerto(pontos, c.pos, DistanciaSemCobertura) == null)
                {
                    Vector3Int z = new Vector3Int(Mathf.FloorToInt(c.pos.x / 6f), Mathf.RoundToInt(c.pos.y), Mathf.FloorToInt(c.pos.z / 6f));
                    zonas[z] = zonas.TryGetValue(z, out int n) ? n + 1 : 1;
                }
            if (zonas.Count == 0) { Debug.Log("[Navegação] Cobertura: todo o chão andável fica a menos de " + DistanciaSemCobertura + " m de um ponto."); return; }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (KeyValuePair<Vector3Int, int> z in zonas)
                if (z.Value >= 3)  // ignora cantinhos soltos
                    sb.Append("\n  perto de (" + (z.Key.x * 6 + 3) + ", " + z.Key.y + ", " + (z.Key.z * 6 + 3) + "): " + z.Value + " amostras");
            Debug.Log("[Navegação] Cobertura: zonas de chão andável a mais de " + DistanciaSemCobertura + " m de qualquer ponto (x, y, z):" +
                      (sb.Length > 0 ? sb.ToString() : " só cantos pequenos."));
        }

        // ---------------- Pontos ----------------

        // Um ponto junto a cada POI: dentro da zona de ativação (com margem), com vista para o marcador
        // e o mais afastado possível das paredes. Fica a ~1,5 m do POI, para o marcador se ver bem.
        static void ColocarPontosPoi(List<Pt> pontos)
        {
            NavMeshPath caminho = new NavMeshPath();
            foreach (POITrigger poi in Object.FindObjectsByType<POITrigger>(FindObjectsSortMode.InstanceID))
            {
                string id = poi.dados != null ? poi.dados.id : poi.name;
                float raio = poi.dados != null ? poi.dados.raioAtivacao : 3f;
                Vector3 marcador = poi.transform.childCount > 0 ? poi.transform.GetChild(0).position : poi.transform.position;

                Candidato melhor = new Candidato();
                float melhorNota = float.MinValue;
                float distMax = Mathf.Min(raio - 0.6f, 2.6f);
                for (float d = 0.8f; d <= distMax; d += 0.3f)
                    for (int a = 0; a < 24; a++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward;
                        Vector3 alvo = poi.transform.position + dir * d;
                        Candidato c;
                        // Procura o chão perto da altura do POI (raio para baixo desde 1,5 m acima).
                        Vector3 chao;
                        if (!ChaoPorBaixo(new Vector3(alvo.x, poi.transform.position.y + 0.5f, alvo.z), out chao, 2.5f)) continue;
                        if (!AvaliarPosicao(chao, DistanciaParede, out c)) continue;
                        if (!Alcancavel(c.posNav, caminho)) continue;
                        if (!LinhaLivre(c.pos + Vector3.up * 1.6f, marcador)) continue;  // tem de se ver o marcador
                        Vector3 h = c.pos - poi.transform.position; h.y = 0f;
                        if (h.magnitude > raio - 0.5f) continue;  // garante a regra da zona de ativação (RN01)

                        float nota = Mathf.Min(c.folga, 1.5f) - Mathf.Abs(h.magnitude - 1.5f) * 0.5f;
                        if (nota > melhorNota) { melhorNota = nota; melhor = c; }
                    }

                if (melhorNota == float.MinValue)
                {
                    Debug.LogWarning("[Navegação] Não encontrei um bom lugar para o ponto do POI " + id + ".", poi);
                    continue;
                }
                pontos.Add(new Pt { pos = melhor.pos, posNav = melhor.posNav, folga = melhor.folga, poiId = id, alvoPoi = marcador });
            }
        }

        // Escolhe os candidatos, os mais afastados das paredes primeiro (ficam ao centro das salas e
        // corredores), sem nenhum outro ponto a menos de "Espacamento" no mesmo piso.
        static void EscolherPontos(List<Candidato> candidatos, List<Pt> pontos)
        {
            candidatos.Sort((a, b) =>
            {
                int f = b.folga.CompareTo(a.folga);
                if (f != 0) return f;
                int x = a.pos.x.CompareTo(b.pos.x);
                return x != 0 ? x : a.pos.z.CompareTo(b.pos.z);
            });

            foreach (Candidato c in candidatos)
            {
                if (PontoPerto(pontos, c.pos, Espacamento) != null) continue;
                pontos.Add(new Pt { pos = c.pos, posNav = c.posNav, folga = c.folga });
            }
        }

        // Devolve um ponto a menos de "dist" na horizontal e no mesmo piso (ou null).
        static Pt PontoPerto(List<Pt> pontos, Vector3 pos, float dist)
        {
            foreach (Pt p in pontos)
            {
                if (Mathf.Abs(p.pos.y - pos.y) > MesmoPisoAltura) continue;
                if (DistHorizontal(p.pos, pos) < dist) return p;
            }
            return null;
        }

        // ---------------- Ligações ----------------

        static void LigarTodos(List<Pt> pontos)
        {
            NavMeshPath caminho = new NavMeshPath();
            for (int i = 0; i < pontos.Count; i++)
                for (int j = i + 1; j < pontos.Count; j++)
                {
                    Pt a = pontos[i], b = pontos[j];
                    if (a.viz.Contains(b)) continue;
                    if (DistHorizontal(a.pos, b.pos) > DistanciaMaxLigacao) continue;
                    if (PodeLigar(a, b, caminho, 1.15f)) Ligar(a, b);
                }
        }

        // Dois pontos ligam-se se: há linha de vista (sem paredes) e o caminho a pé entre eles
        // é quase uma linha reta (no máximo "tolerancia" vezes a distância direta).
        static bool PodeLigar(Pt a, Pt b, NavMeshPath caminho, float tolerancia)
        {
            float dh = DistHorizontal(a.pos, b.pos);
            float dy = Mathf.Abs(a.pos.y - b.pos.y);
            if (dy > dh + 0.3f) return false;  // mais inclinado do que 45°: não são escadas

            if (!VistaLivre(a.pos, b.pos)) return false;

            if (!NavMesh.CalculatePath(a.posNav, b.posNav, filtro, caminho) || caminho.status != NavMeshPathStatus.PathComplete) return false;
            return Comprimento(caminho) <= Vector3.Distance(a.posNav, b.posNav) * tolerancia + 0.3f;
        }

        // Linha de vista entre dois pontos do chão: raios a várias alturas.
        // Em escadas (desnível grande) só se testam as alturas de cima, senão o raio bate nos degraus.
        static bool VistaLivre(Vector3 a, Vector3 b)
        {
            bool desnivel = Mathf.Abs(a.y - b.y) > 0.4f;
            if (!desnivel && !LinhaLivre(a + Vector3.up * 0.5f, b + Vector3.up * 0.5f)) return false;
            if (!LinhaLivre(a + Vector3.up * 1.0f, b + Vector3.up * 1.0f)) return false;
            return LinhaLivre(a + Vector3.up * 1.6f, b + Vector3.up * 1.6f);
        }

        static void Ligar(Pt a, Pt b)
        {
            a.viz.Add(b);
            b.viz.Add(a);
        }

        // ---------------- Pontes (portas, vãos, escadas) ----------------

        // Procura pares de pontos perto a pé mas longe (ou sem ligação) na rede, e acrescenta
        // pontos ao longo do caminho a pé entre eles. Repete até não haver mais nada a fazer.
        static int CriarPontes(List<Pt> pontos)
        {
            int criados = 0;
            NavMeshPath caminho = new NavMeshPath();
            for (int volta = 0; volta < 6; volta++)
            {
                float[,] distRede = DistanciasRede(pontos);
                List<KeyValuePair<float, int[]>> pares = new List<KeyValuePair<float, int[]>>();

                for (int i = 0; i < pontos.Count; i++)
                    for (int j = i + 1; j < pontos.Count; j++)
                    {
                        Pt a = pontos[i], b = pontos[j];
                        // Pontos de grupos desligados (ex.: o terraço, só acessível por uma escada comprida)
                        // procuram-se mais longe do que os do mesmo grupo.
                        bool desligados = float.IsPositiveInfinity(distRede[i, j]);
                        if (a.viz.Contains(b) || DistHorizontal(a.pos, b.pos) > (desligados ? 20f : 12f)) continue;
                        if (!NavMesh.CalculatePath(a.posNav, b.posNav, filtro, caminho) || caminho.status != NavMeshPathStatus.PathComplete) continue;
                        float aPe = Comprimento(caminho);
                        if (aPe > (desligados ? 30f : 14f)) continue;
                        if (distRede[i, j] > aPe * 2.2f + 3f) pares.Add(new KeyValuePair<float, int[]>(aPe, new[] { i, j }));
                    }
                if (pares.Count == 0) break;

                // Os mais curtos primeiro; um par muito parecido com um já tratado nesta volta fica para a seguinte.
                pares.Sort((p, q) => p.Key.CompareTo(q.Key));
                List<Pt[]> tratados = new List<Pt[]>();
                int antes = criados;
                foreach (KeyValuePair<float, int[]> par in pares)
                {
                    Pt a = pontos[par.Value[0]], b = pontos[par.Value[1]];
                    bool parecido = false;
                    foreach (Pt[] t in tratados)
                        if ((DistHorizontal(t[0].pos, a.pos) < 5f && DistHorizontal(t[1].pos, b.pos) < 5f) ||
                            (DistHorizontal(t[0].pos, b.pos) < 5f && DistHorizontal(t[1].pos, a.pos) < 5f)) { parecido = true; break; }
                    if (parecido) continue;
                    tratados.Add(new[] { a, b });
                    criados += Ponte(pontos, a, b, caminho);
                }
                if (criados == antes) break;
            }
            return criados;
        }

        // Cria a ponte entre a e b: pontos a cada ~2,5 m ao longo do caminho a pé, afastados das paredes.
        static int Ponte(List<Pt> pontos, Pt a, Pt b, NavMeshPath caminho)
        {
            if (!NavMesh.CalculatePath(a.posNav, b.posNav, filtro, caminho)) return 0;
            List<Vector3> amostras = AmostrarCaminho(caminho.corners, 2.5f);

            // Cadeia de pontos: a, (novos ou já existentes), b.
            List<Pt> cadeia = new List<Pt> { a };
            List<Pt> novos = new List<Pt>();
            foreach (Vector3 s in amostras)
            {
                Pt existente = PontoPerto(pontos, s, 1.2f);
                if (existente == null) existente = PontoPerto(novos, s, 1.2f);
                if (existente != null) { if (cadeia[cadeia.Count - 1] != existente) cadeia.Add(existente); continue; }

                Candidato c;
                if (!MelhorPerto(s, out c)) return 0;  // não há sítio para um ponto aqui: desiste desta ponte
                Pt n = new Pt { pos = c.pos, posNav = c.posNav, folga = c.folga };
                novos.Add(n);
                cadeia.Add(n);
            }
            if (cadeia[cadeia.Count - 1] != b) cadeia.Add(b);

            // Todos os elos têm de ser válidos (com mais tolerância, porque seguem o caminho a pé).
            for (int k = 0; k + 1 < cadeia.Count; k++)
                if (!cadeia[k].viz.Contains(cadeia[k + 1]) && !PodeLigar(cadeia[k], cadeia[k + 1], caminho, 1.35f)) return 0;

            for (int k = 0; k + 1 < cadeia.Count; k++) Ligar(cadeia[k], cadeia[k + 1]);
            foreach (Pt n in novos)
            {
                pontos.Add(n);
                // Liga os pontos novos a outros vizinhos com linha de vista, como na rede normal.
                foreach (Pt o in pontos)
                    if (o != n && !n.viz.Contains(o) && DistHorizontal(o.pos, n.pos) <= DistanciaMaxLigacao && PodeLigar(n, o, caminho, 1.15f))
                        Ligar(n, o);
            }
            return novos.Count;
        }

        // Pontos a cada "passo" metros ao longo de uma linha quebrada (sem incluir as pontas).
        static List<Vector3> AmostrarCaminho(Vector3[] cantos, float passo)
        {
            List<Vector3> res = new List<Vector3>();
            float total = 0f;
            for (int i = 0; i + 1 < cantos.Length; i++) total += Vector3.Distance(cantos[i], cantos[i + 1]);
            int n = Mathf.Max(1, Mathf.RoundToInt(total / passo));
            float passoReal = total / n;

            float alvo = passoReal, andado = 0f;
            for (int i = 0; i + 1 < cantos.Length && res.Count < n - 1; i++)
            {
                float seg = Vector3.Distance(cantos[i], cantos[i + 1]);
                while (alvo <= andado + seg && res.Count < n - 1)
                {
                    res.Add(Vector3.Lerp(cantos[i], cantos[i + 1], (alvo - andado) / seg));
                    alvo += passoReal;
                }
                andado += seg;
            }
            return res;
        }

        // Procura, até 0,6 m à volta de "s", a posição válida mais afastada das paredes.
        static bool MelhorPerto(Vector3 s, out Candidato melhor)
        {
            melhor = new Candidato();
            bool achou = false;
            for (float r = 0f; r <= 0.61f; r += 0.3f)
                for (int a = 0; a < (r == 0f ? 1 : 8); a++)
                {
                    Vector3 p = s + Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * r;
                    Candidato c;
                    if (!AvaliarPosicao(p, DistanciaParedePonte, out c)) continue;
                    if (!achou || c.folga > melhor.folga) { melhor = c; achou = true; }
                }
            return achou;
        }

        // ---------------- Limpeza e grupos ----------------

        // As pontes podem deixar pontos muito juntos. Junta cada par a menos de "DistanciaFusao"
        // (no mesmo piso): fica o mais afastado das paredes, que herda os vizinhos do outro.
        // Só se junta se todas as ligações herdadas forem válidas; os pontos dos POIs e das passagens ficam.
        static int Fundir(List<Pt> pontos)
        {
            NavMeshPath caminho = new NavMeshPath();
            int juntados = 0;
            bool mudou = true;
            while (mudou)
            {
                mudou = false;
                for (int i = 0; i < pontos.Count && !mudou; i++)
                    for (int j = i + 1; j < pontos.Count && !mudou; j++)
                    {
                        Pt a = pontos[i], b = pontos[j];
                        if (a.poiId != null && b.poiId != null) continue;
                        if (a.passagem || b.passagem) continue;
                        if (Mathf.Abs(a.pos.y - b.pos.y) > 0.5f || DistHorizontal(a.pos, b.pos) >= DistanciaFusao) continue;

                        // Fica o do POI, se houver; senão o mais afastado das paredes.
                        Pt fica = a.poiId != null ? a : b.poiId != null ? b : (a.folga >= b.folga ? a : b);
                        Pt sai = fica == a ? b : a;

                        bool podeJuntar = true;
                        foreach (Pt v in sai.viz)
                            if (v != fica && !fica.viz.Contains(v) && !PodeLigar(fica, v, caminho, 1.35f)) { podeJuntar = false; break; }
                        if (!podeJuntar) continue;

                        foreach (Pt v in new List<Pt>(sai.viz))
                        {
                            v.viz.Remove(sai);
                            if (v != fica) Ligar(fica, v);
                        }
                        pontos.Remove(sai);
                        juntados++;
                        mudou = true;
                    }
            }
            return juntados;
        }

        // Tira a ligação a-b se houver um ponto c ligado aos dois, mais perto, e quase na mesma direção
        // (ângulo pequeno): quem está em a chega a b passando por c, e evita setas sobrepostas.
        // Começa pelas ligações mais compridas; nunca desliga a rede.
        static void Podar(List<Pt> pontos)
        {
            List<Pt[]> arestas = new List<Pt[]>();
            for (int i = 0; i < pontos.Count; i++)
                foreach (Pt v in pontos[i].viz)
                    if (pontos.IndexOf(v) > i) arestas.Add(new[] { pontos[i], v });
            arestas.Sort((p, q) => Vector3.Distance(q[0].pos, q[1].pos).CompareTo(Vector3.Distance(p[0].pos, p[1].pos)));

            foreach (Pt[] e in arestas)
            {
                Pt a = e[0], b = e[1];
                float l = Vector3.Distance(a.pos, b.pos);
                foreach (Pt c in a.viz)
                {
                    if (c == b || !c.viz.Contains(b)) continue;
                    if (Vector3.Distance(a.pos, c.pos) >= l || Vector3.Distance(c.pos, b.pos) >= l) continue;
                    if (AnguloHorizontal(b.pos - a.pos, c.pos - a.pos) < AnguloRedundante ||
                        AnguloHorizontal(a.pos - b.pos, c.pos - b.pos) < AnguloRedundante)
                    {
                        a.viz.Remove(b);
                        b.viz.Remove(a);
                        break;
                    }
                }
            }
        }

        // Distâncias mais curtas na rede entre todos os pares (algoritmo de Floyd-Warshall).
        static float[,] DistanciasRede(List<Pt> pontos)
        {
            int n = pontos.Count;
            Dictionary<Pt, int> indice = new Dictionary<Pt, int>();
            for (int i = 0; i < n; i++) indice[pontos[i]] = i;

            float[,] d = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++) d[i, j] = i == j ? 0f : float.PositiveInfinity;
            for (int i = 0; i < n; i++)
                foreach (Pt v in pontos[i].viz) d[i, indice[v]] = Vector3.Distance(pontos[i].pos, v.pos);

            for (int k = 0; k < n; k++)
                for (int i = 0; i < n; i++)
                {
                    float dik = d[i, k];
                    if (float.IsPositiveInfinity(dik)) continue;
                    for (int j = 0; j < n; j++)
                    {
                        float s = dik + d[k, j];
                        if (s < d[i, j]) d[i, j] = s;
                    }
                }
            return d;
        }

        // Conta os grupos de pontos ligados entre si (1 = a rede toda está ligada).
        // Se "grupo" não for null, fica com o número do grupo de cada ponto.
        static int ContarComponentes<T>(List<T> nos, Dictionary<T, int> grupo, System.Func<T, IEnumerable<T>> vizinhos)
        {
            Dictionary<T, int> g = grupo ?? new Dictionary<T, int>();
            int n = 0;
            foreach (T inicio in nos)
            {
                if (g.ContainsKey(inicio)) continue;
                Stack<T> pilha = new Stack<T>();
                pilha.Push(inicio);
                g[inicio] = n;
                while (pilha.Count > 0)
                {
                    T x = pilha.Pop();
                    foreach (T v in vizinhos(x))
                        if (v != null && !g.ContainsKey(v)) { g[v] = n; pilha.Push(v); }
                }
                n++;
            }
            return n;
        }

        static int ContarComponentes(List<Pt> pontos, Dictionary<Pt, int> grupo)
        {
            return ContarComponentes(pontos, grupo, p => p.viz);
        }

        // ---------------- Criar os objetos na cena ----------------

        static void CriarObjetos(List<Pt> pontos)
        {
            GameObject raiz = GameObject.Find(NomeRede);
            if (raiz == null)
            {
                raiz = new GameObject(NomeRede);
                Undo.RegisterCreatedObjectUndo(raiz, "Gerar rede de navegação");
            }
            if (raiz.GetComponent<RedeNavegacao>() == null) Undo.AddComponent<RedeNavegacao>(raiz);

            // Apaga os pontos antigos.
            for (int i = raiz.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);

            // Ordena os pontos de sul para norte e de poente para nascente, para os nomes seguirem uma ordem.
            pontos.Sort((a, b) =>
            {
                if (a.poiId != null || b.poiId != null)
                    return string.CompareOrdinal(a.poiId ?? "~", b.poiId ?? "~");  // os dos POIs primeiro
                int y = Mathf.RoundToInt(a.pos.y).CompareTo(Mathf.RoundToInt(b.pos.y));
                if (y != 0) return y;
                int z = Mathf.RoundToInt(a.pos.z).CompareTo(Mathf.RoundToInt(b.pos.z));
                return z != 0 ? z : a.pos.x.CompareTo(b.pos.x);
            });

            Dictionary<Pt, PontoNavegacao> objetos = new Dictionary<Pt, PontoNavegacao>();
            for (int i = 0; i < pontos.Count; i++)
            {
                Pt p = pontos[i];
                string id = "N" + i.ToString("000");
                GameObject go = new GameObject(p.poiId != null ? id + "_" + p.poiId : id);
                Undo.RegisterCreatedObjectUndo(go, "Gerar rede de navegação");
                go.transform.SetParent(raiz.transform, false);
                go.transform.position = p.pos;
                PontoNavegacao pn = go.AddComponent<PontoNavegacao>();
                pn.id = id;
                pn.poiId = p.poiId;
                objetos[p] = pn;
            }

            foreach (Pt p in pontos)
            {
                PontoNavegacao pn = objetos[p];
                pn.vizinhos = new List<PontoNavegacao>();
                List<Pt> viz = new List<Pt>(p.viz);
                viz.Sort((a, b) => pontos.IndexOf(a).CompareTo(pontos.IndexOf(b)));
                foreach (Pt v in viz) pn.vizinhos.Add(objetos[v]);
                pn.rotacaoInicial = RotacaoSugerida(p);
            }

            EditorSceneManager.MarkSceneDirty(raiz.scene);
            Selection.activeGameObject = raiz;
        }

        // Junto a um POI: olha para o marcador. Nos outros: olha na direção da ligação mais comprida
        // (normalmente ao longo do corredor ou da sala).
        static Vector2 RotacaoSugerida(Pt p)
        {
            Vector3 dir;
            if (p.poiId != null) dir = p.alvoPoi - (p.pos + Vector3.up * 1.6f);
            else
            {
                dir = Vector3.forward;
                float maior = 0f;
                foreach (Pt v in p.viz)
                {
                    float d = DistHorizontal(p.pos, v.pos);
                    if (d > maior) { maior = d; dir = v.pos - p.pos; }
                }
                dir.y = 0f;
            }
            if (dir.sqrMagnitude < 0.0001f) return Vector2.zero;
            Vector3 e = Quaternion.LookRotation(dir.normalized).eulerAngles;
            float inclinacao = e.x > 180f ? e.x - 360f : e.x;
            return new Vector2(Mathf.Round(inclinacao), Mathf.Round(e.y));
        }

        // =====================================================================
        // Validar
        // =====================================================================

        [MenuItem("Viana/Navegação/Validar")]
        public static void Validar()
        {
            GameObject modelo = GameObject.Find(NomeModelo);
            GameObject raiz = GameObject.Find(NomeRede);
            if (modelo == null || raiz == null) { Debug.LogError("[Navegação] Falta o \"" + NomeModelo + "\" ou o \"" + NomeRede + "\" na cena."); return; }

            PrepararColliders(modelo);
            bool backfacesAntes = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();

            int erros = 0, avisos = 0;
            List<PontoNavegacao> pontos = new List<PontoNavegacao>(raiz.GetComponentsInChildren<PontoNavegacao>());
            HashSet<string> ids = new HashSet<string>();
            HashSet<string> ligacoesTestadas = new HashSet<string>();

            try
            {
                foreach (PontoNavegacao p in pontos)
                {
                    Vector3 pos = p.transform.position;
                    string nome = "[Navegação] " + p.name + ": ";

                    if (string.IsNullOrEmpty(p.id) || !ids.Add(p.id)) { Debug.LogWarning(nome + "id vazio ou repetido.", p); avisos++; }

                    Vector3 chao;
                    if (!ChaoPorBaixo(pos, out chao) || Mathf.Abs(chao.y - pos.y) > 0.25f)
                    { Debug.LogError(nome + "não tem chão do modelo por baixo (ou está a flutuar).", p); erros++; }
                    if (DentroDeGeometria(pos)) { Debug.LogError(nome + "está dentro de geometria.", p); erros++; }
                    else if (DistanciaAParede(pos) < DistanciaParedePonte - 0.05f)
                    { Debug.LogWarning(nome + "está a menos de " + DistanciaParedePonte + " m de uma parede.", p); avisos++; }

                    int validos = 0;
                    foreach (PontoNavegacao v in p.vizinhos)
                    {
                        if (v == null) { Debug.LogWarning(nome + "tem um vizinho vazio na lista.", p); avisos++; continue; }
                        validos++;
                        if (v == p) { Debug.LogWarning(nome + "é vizinho de si próprio.", p); avisos++; continue; }
                        if (!v.vizinhos.Contains(p)) { Debug.LogWarning(nome + "liga a " + v.name + ", mas " + v.name + " não liga de volta.", p); avisos++; }

                        string chave = p.GetInstanceID() < v.GetInstanceID() ? p.GetInstanceID() + "-" + v.GetInstanceID() : v.GetInstanceID() + "-" + p.GetInstanceID();
                        if (!ligacoesTestadas.Add(chave)) continue;
                        if (!VistaLivre(pos, v.transform.position))
                        { Debug.LogError(nome + "a ligação a " + v.name + " atravessa uma parede.", p); erros++; }
                        if (DistHorizontal(pos, v.transform.position) > DistanciaMaxLigacao + 1f)
                        { Debug.LogWarning(nome + "a ligação a " + v.name + " é muito comprida.", p); avisos++; }
                    }
                    if (validos == 0) { Debug.LogError(nome + "não tem vizinhos.", p); erros++; }

                    if (p.TemPoi) erros += ValidarPoi(p);
                }

                // POIs sem ponto.
                foreach (POITrigger poi in Object.FindObjectsByType<POITrigger>(FindObjectsSortMode.InstanceID))
                {
                    string id = poi.dados != null ? poi.dados.id : poi.name;
                    if (!pontos.Exists(p => p.poiId == id)) { Debug.LogError("[Navegação] O POI " + id + " não tem nenhum ponto associado.", poi); erros++; }
                }

                // A rede está toda ligada?
                Dictionary<PontoNavegacao, int> grupo = new Dictionary<PontoNavegacao, int>();
                int grupos = ContarComponentes(pontos, grupo, p => p.vizinhos);
                if (grupos > 1)
                {
                    int[] tamanhos = new int[grupos];
                    foreach (int g in grupo.Values) tamanhos[g]++;
                    int maior = System.Array.IndexOf(tamanhos, Mathf.Max(tamanhos));
                    foreach (PontoNavegacao p in pontos)
                        if (grupo[p] != maior)
                        { Debug.LogWarning("[Navegação] " + p.name + " não está ligado ao resto da rede (grupo isolado de " + tamanhos[grupo[p]] + " pontos).", p); avisos++; }
                }

                Debug.Log("[Navegação] Validação: " + pontos.Count + " pontos, " + ligacoesTestadas.Count + " ligações, " +
                          grupos + " grupo(s) ligado(s), " + erros + " erro(s), " + avisos + " aviso(s).");
            }
            finally
            {
                Physics.queriesHitBackfaces = backfacesAntes;
            }
        }

        // O ponto de um POI tem de estar dentro da zona de ativação e ver o marcador.
        static int ValidarPoi(PontoNavegacao p)
        {
            foreach (POITrigger poi in Object.FindObjectsByType<POITrigger>(FindObjectsSortMode.InstanceID))
            {
                string id = poi.dados != null ? poi.dados.id : poi.name;
                if (id != p.poiId) continue;
                int erros = 0;
                float raio = poi.dados != null ? poi.dados.raioAtivacao : 3f;
                if (DistHorizontal(p.transform.position, poi.transform.position) > raio)
                { Debug.LogError("[Navegação] " + p.name + ": está fora da zona de ativação do POI " + id + " (" + raio + " m).", p); erros++; }
                Vector3 marcador = poi.transform.childCount > 0 ? poi.transform.GetChild(0).position : poi.transform.position;
                if (!LinhaLivre(p.transform.position + Vector3.up * 1.6f, marcador))
                { Debug.LogError("[Navegação] " + p.name + ": não se vê o marcador do POI " + id + ".", p); erros++; }
                return erros;
            }
            Debug.LogError("[Navegação] " + p.name + ": o POI " + p.poiId + " não existe na cena.", p);
            return 1;
        }

        // =====================================================================
        // Auxiliares de física (só contam os colliders do modelo)
        // =====================================================================

        // Nada do modelo entre a e b?
        static bool LinhaLivre(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float dist = d.magnitude;
            if (dist < 0.001f) return true;
            foreach (RaycastHit h in Physics.RaycastAll(a, d / dist, dist, ~0, QueryTriggerInteraction.Ignore))
                if (collidersModelo.Contains(h.collider)) return false;
            return true;
        }

        // Chão do modelo por baixo de "pos" (raio para baixo desde 0,5 m acima, até "alcance" metros).
        static bool ChaoPorBaixo(Vector3 pos, out Vector3 chao, float alcance = 1.2f)
        {
            chao = pos;
            float melhor = float.MaxValue;
            bool achou = false;
            Vector3 origem = pos + Vector3.up * 0.5f;
            foreach (RaycastHit h in Physics.RaycastAll(origem, Vector3.down, alcance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!collidersModelo.Contains(h.collider) || h.normal.y < 0.7f) continue;
                if (h.distance < melhor) { melhor = h.distance; chao = h.point; achou = true; }
            }
            return achou;
        }

        // O corpo de uma pessoa (cápsula de 0,6 m de diâmetro, dos 0,35 m aos 1,85 m) bate em algo do modelo?
        static bool DentroDeGeometria(Vector3 pe)
        {
            foreach (Collider c in Physics.OverlapCapsule(pe + Vector3.up * 0.65f, pe + Vector3.up * 1.55f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                if (collidersModelo.Contains(c)) return true;
            return false;
        }

        // Distância horizontal aproximada à parede mais próxima (raios em 16 direções, à altura da cintura).
        static float DistanciaAParede(Vector3 pe)
        {
            float menor = float.MaxValue;
            Vector3 origem = pe + Vector3.up * 1.0f;
            for (int a = 0; a < 16; a++)
            {
                Vector3 dir = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                foreach (RaycastHit h in Physics.RaycastAll(origem, dir, 2f, ~0, QueryTriggerInteraction.Ignore))
                    if (collidersModelo.Contains(h.collider) && h.distance < menor) menor = h.distance;
            }
            return menor;
        }

        static float DistHorizontal(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        static float AnguloHorizontal(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Angle(a, b);
        }

        static float Comprimento(NavMeshPath caminho)
        {
            float total = 0f;
            Vector3[] c = caminho.corners;
            for (int i = 0; i + 1 < c.Length; i++) total += Vector3.Distance(c[i], c[i + 1]);
            return total;
        }
    }
}
