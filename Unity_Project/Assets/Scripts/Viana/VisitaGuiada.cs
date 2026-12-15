// ============================================================================
// VisitaGuiada.cs
// O modo VISITA GUIADA: a câmara percorre sozinha uma lista de PARAGENS, por ordem.
//   - Entre paragens, o jogador desliza suavemente pelo caminho mais curto da rede de
//     PontosNavegacao (Dijkstra), passando pelos pontos intermédios sem paragens bruscas,
//     e vira-se para a direção do movimento.
//   - Em cada paragem, a câmara vira-se para o marcador do POI e o cartão do POI abre
//     sozinho (pelo POIManager, com as regras de sempre: conta como visitado ao fim de 3 s).
//   - A visita fica PARADA até se carregar em "Seguinte". Parado, pode-se olhar à volta
//     arrastando o rato (botão direito; o esquerdo também, sem cartão aberto) ou o dedo.
//   - No fim da última paragem aparece "Visita concluída" (Recomeçar / Exploração Livre).
//
// Como se liga ao Unity:
//   - Está no prefab Assets/Prefabs/ModoJogo.prefab, junto com o ModoJogoManager, que o
//     liga/desliga (começa desligado). Ligar = começar a visita do início.
//   - A barra de botões é o prefab VisitaGuiadaUI (ver VisitaGuiadaUI.cs).
//   - Como na Navegação por Setas, é o "Jogador" que se move: o POIManager (distância aos POIs)
//     e o Minimapa continuam a funcionar sem mudanças.
//
// Ordem das paragens: lista "paragens" no Inspector. Mais tarde pode vir do Supabase
// (tabelas visita / paragem_visita): basta chamar DefinirParagens(...) com a lista lida.
//
// Controlos: → Seguinte, ← Anterior, Espaço Pausar/Retomar. Esc / P abrem o menu de pausa (MenuPausa),
// onde se pode mudar de modo (com um cartão aberto, o primeiro Esc só fecha o cartão).
// ============================================================================

using System;
using System.Collections.Generic;  // List, Dictionary
using UnityEngine;
using UnityEngine.EventSystems;    // EventSystem: sabe se o ponteiro está por cima da interface
using UnityEngine.InputSystem;     // Keyboard, Mouse, Touchscreen (o projeto só usa o novo Input System)

namespace Viana
{
    // Uma paragem da visita. Ou é um POI (basta o poiId), ou é um ponto qualquer da rede (pontoId + nome + olhar).
    [Serializable]
    public class Paragem
    {
        [Tooltip("Id do POI (ex.: P04). A paragem fica no ponto da rede ligado a esse POI e abre o seu cartão.")]
        public string poiId;

        [Tooltip("Só para paragens SEM POI: id do ponto da rede (ex.: N042)")]
        public string pontoId;
        [Tooltip("Só para paragens SEM POI: chave do nome na tabela Textos (ex.: visita.entradasul)")]
        public string chaveNome;
        [Tooltip("Só para paragens SEM POI: para onde a câmara olha. X = inclinação (positivo = para baixo), Y = direção (graus)")]
        public Vector2 olhar;

        public Paragem() { }
        public Paragem(string poiId) { this.poiId = poiId; }
        public Paragem(string pontoId, string chaveNome, Vector2 olhar)
        {
            this.pontoId = pontoId;
            this.chaveNome = chaveNome;
            this.olhar = olhar;
        }

        public bool TemPoi { get { return !string.IsNullOrEmpty(poiId); } }
    }

    // Ordem -30 (como a NavegacaoSetas): corre depois do POIManager (-50).
    // Assim, se o Esc fechou o cartão neste frame, a visita já o sabe.
    [DefaultExecutionOrder(-30)]
    public class VisitaGuiada : MonoBehaviour
    {
        // ---------------- Campos do Inspector ----------------

        [Header("Paragens (por ordem)")]
        [Tooltip("A ordem da visita. Mais tarde pode vir do Supabase (tabelas visita / paragem_visita).")]
        public List<Paragem> paragens = new List<Paragem>
        {
            new Paragem("N042", "visita.entradasul", new Vector2(-8f, 0f)),  // exterior, em frente à entrada sul
            new Paragem("P04"),  // Receção
            new Paragem("P05"),  // Nave e área de exposição
            new Paragem("P01"),  // Fachada nascente (antiga entrada)
        };

        [Header("Ligacoes (vazio = procura na cena)")]
        public RedeNavegacao rede;
        public Transform jogador;
        public Transform camara;
        public VisitaGuiadaUI ui;

        [Header("Deslocacao")]
        [Tooltip("Velocidade máxima entre paragens (m/s)")]
        public float velocidade = 2.2f;
        [Tooltip("Metros no início e no fim do caminho em que se acelera / trava")]
        public float distanciaSuavizar = 1.5f;
        [Tooltip("Metros à frente no caminho para onde a câmara olha enquanto anda")]
        public float distanciaOlharFrente = 1.6f;
        [Tooltip("Tempo (s) que a câmara leva a acompanhar as curvas do caminho")]
        public float tempoCurva = 0.35f;

        [Header("Paragens")]
        [Tooltip("Tempo (s) que a câmara leva a virar-se para o POI ao chegar")]
        public float tempoVirarParaPoi = 0.45f;

        [Header("Olhar (parado numa paragem)")]
        public float limiteVertical = 85f;
        [Tooltip("Multiplica a sensibilidade das Definições quando se arrasta o dedo no ecrã")]
        public float fatorToque = 1.5f;

        // ---------------- Estado interno ----------------

        enum Estado { AMover, AVirar, NaParagem, Concluida }

        Estado estado;
        int indice = -1;            // a paragem atual (ou para onde se vai)
        bool pausado;
        bool entrou;                // verdadeiro depois de o OnEnable ter preparado tudo
        CharacterController controlador;
        float inclinacaoAoEntrar;   // para devolver à Exploração Livre a câmara como estava

        // Rotação: direção (graus à volta do Y, no jogador) e inclinação (graus, na câmara).
        float direcao, inclinacao;
        float velDirecao, velInclinacao;  // usadas pelo SmoothDamp
        float direcaoAlvo, inclinacaoAlvo;

        // O caminho atual: pontos muito próximos uns dos outros (curva suave) e a distância acumulada até cada um.
        readonly List<Vector3> trajeto = new List<Vector3>();
        readonly List<float> acumulado = new List<float>();
        float comprimento, percorrido;

        POITrigger poiDaParagem;    // o POI da paragem atual (ou null)
        readonly Dictionary<string, POITrigger> poisPorId = new Dictionary<string, POITrigger>();

        // Arrastar para olhar
        bool arrastoEsquerdo;       // o botão esquerdo foi carregado fora da interface
        bool aArrastar;
        Vector2 inicioToque;

        // O número da paragem atual (1, 2, ...) e o total. Útil para quem quiser mostrar o progresso.
        public int ParagemAtual { get { return indice + 1; } }
        public int TotalParagens { get { return paragens.Count; } }

        // ---------------- Ligar / desligar o modo ----------------

        // OnEnable: entra no modo e começa a visita do início.
        void OnEnable()
        {
            if (rede == null) rede = RedeNavegacao.Instance != null ? RedeNavegacao.Instance : FindFirstObjectByType<RedeNavegacao>();
            if (jogador == null)
            {
                GameObject obj = GameObject.FindGameObjectWithTag("Player");
                if (obj != null) jogador = obj.transform;
            }
            if (camara == null && Camera.main != null) camara = Camera.main.transform;
            if (ui == null) ui = FindFirstObjectByType<VisitaGuiadaUI>(FindObjectsInactive.Include);

            if (rede == null || jogador == null || camara == null || rede.Pontos.Count == 0 || paragens.Count == 0)
            {
                Debug.LogError("[Visita] Falta a rede de pontos (PontosNavegacao), o Jogador, a câmara ou a lista de paragens.", this);
                enabled = false;
                return;
            }
            if (ui == null) Debug.LogWarning("[Visita] Não há interface (prefab VisitaGuiadaUI) na cena: a visita funciona só pelo teclado.", this);

            // O CharacterController fica desligado: aqui é este script que põe o jogador no sítio.
            controlador = jogador.GetComponent<CharacterController>();
            if (controlador != null) controlador.enabled = false;

            // Lê a rotação atual (o eulerAngles vai de 0 a 360; a inclinação passa para -180..180).
            float x = camara.localEulerAngles.x;
            inclinacao = x > 180f ? x - 360f : x;
            inclinacaoAoEntrar = inclinacao;
            direcao = jogador.eulerAngles.y;

            // Os POIs da cena, pelo id (os dados podem chegar mais tarde do Supabase, mas o id já existe).
            poisPorId.Clear();
            foreach (POITrigger t in FindObjectsByType<POITrigger>(FindObjectsSortMode.None))
                if (t.dados != null && !poisPorId.ContainsKey(t.dados.id)) poisPorId.Add(t.dados.id, t);

            // Durante a visita o cursor fica livre, para se poder carregar nos botões da barra.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            entrou = true;
            if (ui != null) ui.Mostrar(true);
            Debug.Log("[Visita] Início (" + paragens.Count + " paragens).");
            IrPara(0);
        }

        // OnDisable: sai do modo. O jogador fica onde está e volta a poder andar.
        void OnDisable()
        {
            if (!entrou) return;  // nunca chegou a entrar no modo (ex.: falta a rede)
            entrou = false;

            FecharJanelas();
            if (ui != null) ui.Mostrar(false);
            trajeto.Clear();
            acumulado.Clear();
            if (controlador != null) controlador.enabled = true;

            // O JogadorSimples guarda a sua própria inclinação: repõe-se a de quando se entrou,
            // para a câmara não dar um salto ao mexer o rato. A direção (corpo) fica a que está.
            if (camara != null) camara.localRotation = Quaternion.Euler(inclinacaoAoEntrar, 0f, 0f);
        }

        // ---------------- Lista de paragens ----------------

        // Troca a lista de paragens (ex.: lida do Supabase) e, se a visita estiver a decorrer, recomeça-a.
        public void DefinirParagens(List<Paragem> novas)
        {
            if (novas == null || novas.Count == 0) return;
            paragens = novas;
            if (entrou) Recomecar();
        }

        // ---------------- Ações (botões e teclado) ----------------

        // Seguinte: na paragem, avança para a próxima (ou termina, se for a última).
        // A meio do caminho, salta a paragem para onde se ia e segue para a seguinte.
        public void Seguinte()
        {
            if (!entrou || estado == Estado.Concluida) return;
            if (estado == Estado.AMover)
            {
                if (indice < paragens.Count - 1) IrPara(indice + 1);
                return;
            }
            FecharJanelas();
            if (indice >= paragens.Count - 1) Concluir();
            else IrPara(indice + 1);
        }

        // Anterior: volta à paragem anterior (a meio do caminho, volta àquela de onde se veio).
        public void Anterior()
        {
            if (!entrou || estado == Estado.Concluida || indice <= 0) return;
            FecharJanelas();
            IrPara(indice - 1);
        }

        // Pausar/Retomar: para (ou continua) a deslocação a meio do caminho.
        public void PausarRetomar()
        {
            if (!entrou || (estado != Estado.AMover && estado != Estado.AVirar)) return;
            pausado = !pausado;
            if (ui != null) ui.AtualizarPausa(pausado);
        }

        // Sair: termina a visita e passa para a Exploração Livre no sítio onde se está.
        public void Sair()
        {
            if (!entrou) return;
            Debug.Log("[Visita] Sair para a Exploração Livre.");
            if (ModoJogoManager.Instance != null) ModoJogoManager.Instance.MudarModo(ModoJogo.ExploracaoLivre);
            else enabled = false;
        }

        // Recomeçar: volta à primeira paragem.
        public void Recomecar()
        {
            if (!entrou) return;
            FecharJanelas();
            if (ui != null) ui.MostrarFim(false);
            IrPara(0);
        }

        // ---------------- Cada frame ----------------

        void Update()
        {
            // Com o menu de pausa aberto (ou no frame em que fechou), a visita não reage a nada.
            if (MenuPausa.Bloqueia) return;

            Teclado();
            if (!entrou) return;  // o teclado pode ter feito sair da visita

            if (estado == Estado.NaParagem || estado == Estado.Concluida || pausado) Olhar();

            // Com uma janela de POI aberta o jogo pára (Time.deltaTime = 0), e a deslocação também.
            if (pausado) return;
            if (estado == Estado.AMover) Mover();
            else if (estado == Estado.AVirar) Virar();
        }

        void Teclado()
        {
            Keyboard teclado = Keyboard.current;
            if (teclado == null) return;

            // O Esc já não sai da visita: abre o menu de pausa (MenuPausa), que tem o botão Exploração Livre.
            // Com um cartão aberto, o Esc fecha o cartão (POIManager); neste frame não se faz mais nada.
            if (teclado.escapeKey.wasPressedThisFrame) return;
            if (teclado.rightArrowKey.wasPressedThisFrame) Seguinte();
            if (teclado.leftArrowKey.wasPressedThisFrame) Anterior();
            if (teclado.spaceKey.wasPressedThisFrame) PausarRetomar();
        }

        // ---------------- Deslocação entre paragens ----------------

        // Começa o caminho até à paragem "i".
        void IrPara(int i)
        {
            indice = Mathf.Clamp(i, 0, paragens.Count - 1);
            pausado = false;
            Paragem p = paragens[indice];
            poiDaParagem = p.TemPoi && poisPorId.ContainsKey(p.poiId) ? poisPorId[p.poiId] : null;

            if (ui != null)
            {
                ui.AtualizarProgresso(indice + 1, paragens.Count, NomeDa(p));
                ui.AtualizarPausa(false);
                ui.PausaDisponivel(true);
            }

            PontoNavegacao destino = PontoDa(p);
            if (destino == null)
            {
                Debug.LogError("[Visita] A paragem " + (indice + 1) + " (" + (p.TemPoi ? p.poiId : p.pontoId) + ") não tem ponto na rede. Corre Viana > Navegação > Gerar rede.", this);
                trajeto.Clear();
                acumulado.Clear();
                comprimento = percorrido = 0f;
                ChegarAParagem();
                return;
            }

            CalcularTrajeto(destino);
            estado = Estado.AMover;
            if (comprimento < 0.05f) ChegarAParagem();  // já se está lá
        }

        void Mover()
        {
            float dt = Time.deltaTime;

            // Acelera no início e trava no fim (nunca abaixo de 25 % da velocidade, para não "encravar").
            float fator = Mathf.Clamp01(Mathf.Min(percorrido + 0.4f, comprimento - percorrido) / Mathf.Max(0.1f, distanciaSuavizar));
            fator = Mathf.Max(0.25f, fator * fator * (3f - 2f * fator));
            percorrido = Mathf.MoveTowards(percorrido, comprimento, velocidade * fator * dt);

            Vector3 pos = PontoNoTrajeto(percorrido);
            jogador.position = pos;

            // Olha para um ponto um pouco mais à frente no caminho: as curvas ficam suaves.
            Vector3 frente = PontoNoTrajeto(Mathf.Min(percorrido + distanciaOlharFrente, comprimento)) - pos;
            frente.y = 0f;
            if (frente.sqrMagnitude > 0.04f) direcaoAlvo = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
            direcao = Mathf.SmoothDampAngle(direcao, direcaoAlvo, ref velDirecao, tempoCurva, Mathf.Infinity, dt);
            inclinacao = Mathf.SmoothDamp(inclinacao, 0f, ref velInclinacao, tempoCurva, Mathf.Infinity, dt);
            AplicarRotacao();

            if (percorrido >= comprimento - 0.001f) ChegarAParagem();
        }

        // Chegou à paragem: calcula para onde olhar (o marcador do POI) e começa a virar-se.
        void ChegarAParagem()
        {
            estado = Estado.AVirar;
            velDirecao = velInclinacao = 0f;
            Paragem p = paragens[indice];

            if (poiDaParagem != null)
            {
                // O marcador é o primeiro filho do POI (a esfera). Se não houver, usa o próprio POI.
                Transform marcador = poiDaParagem.transform.childCount > 0 ? poiDaParagem.transform.GetChild(0) : poiDaParagem.transform;
                Vector3 d = marcador.position - camara.position;
                float horizontal = new Vector2(d.x, d.z).magnitude;
                direcaoAlvo = horizontal > 0.01f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : direcao;
                inclinacaoAlvo = Mathf.Clamp(-Mathf.Atan2(d.y, Mathf.Max(0.01f, horizontal)) * Mathf.Rad2Deg, -limiteVertical, limiteVertical);
            }
            else
            {
                // Sem POI: usa a direção da paragem (ou a sugerida pelo próprio ponto da rede).
                PontoNavegacao ponto = PontoDa(p);
                Vector2 olhar = p.olhar != Vector2.zero || ponto == null ? p.olhar : ponto.rotacaoInicial;
                direcaoAlvo = olhar.y;
                inclinacaoAlvo = Mathf.Clamp(olhar.x, -limiteVertical, limiteVertical);
            }
        }

        void Virar()
        {
            float dt = Time.deltaTime;
            direcao = Mathf.SmoothDampAngle(direcao, direcaoAlvo, ref velDirecao, tempoVirarParaPoi, Mathf.Infinity, dt);
            inclinacao = Mathf.SmoothDamp(inclinacao, inclinacaoAlvo, ref velInclinacao, tempoVirarParaPoi, Mathf.Infinity, dt);
            AplicarRotacao();

            if (Mathf.Abs(Mathf.DeltaAngle(direcao, direcaoAlvo)) > 0.5f || Mathf.Abs(inclinacao - inclinacaoAlvo) > 0.5f) return;

            // Já está virado para o POI: fica parado e abre o cartão.
            direcao = direcaoAlvo;
            inclinacao = inclinacaoAlvo;
            AplicarRotacao();
            estado = Estado.NaParagem;
            pausado = false;
            if (ui != null) { ui.AtualizarPausa(false); ui.PausaDisponivel(false); }

            if (poiDaParagem != null && POIManager.Instance != null && !POIManager.Instance.AbrirCartaoDe(poiDaParagem))
                Debug.LogWarning("[Visita] Não foi possível abrir o cartão de " + poiDaParagem.name + " (fora da zona de ativação?).", this);
        }

        void Concluir()
        {
            estado = Estado.Concluida;
            pausado = false;
            if (ui != null) ui.MostrarFim(true);
            Debug.Log("[Visita] Visita concluída.");
        }

        // ---------------- Olhar à volta (parado) ----------------

        void Olhar()
        {
            POIManager pois = POIManager.Instance;
            bool janela = pois != null && pois.JanelaAberta;
            if (pois != null && pois.PainelGrandeAberto) { aArrastar = false; return; }  // o painel grande tapa o ecrã

            float sens = Definicoes.Sensibilidade;
            Vector2 delta = Vector2.zero;
            Mouse rato = Mouse.current;

            if (Toque())
            {
                // Arrastar o dedo "agarra" a vista (como na Navegação por Setas).
                var toque = Touchscreen.current.primaryTouch;
                if (toque.press.wasPressedThisFrame)
                {
                    inicioToque = toque.position.ReadValue();
                    aArrastar = false;
                    arrastoEsquerdo = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(toque.touchId.ReadValue());
                }
                if (toque.press.isPressed && arrastoEsquerdo)
                {
                    if ((toque.position.ReadValue() - inicioToque).magnitude > 15f) aArrastar = true;
                    if (aArrastar) delta = -toque.delta.ReadValue() * sens * fatorToque;
                }
            }
            else if (rato != null)
            {
                // Botão esquerdo: só conta se carregou fora da interface e sem cartão aberto
                // (com o cartão aberto, um clique no cenário serve para o fechar).
                if (rato.leftButton.wasPressedThisFrame)
                    arrastoEsquerdo = !janela && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
                bool esquerdo = rato.leftButton.isPressed && arrastoEsquerdo;
                if (rato.rightButton.isPressed || esquerdo) delta = rato.delta.ReadValue() * sens;
            }

            if (delta == Vector2.zero) return;
            direcao += delta.x;
            inclinacao = Mathf.Clamp(inclinacao - delta.y, -limiteVertical, limiteVertical);
            AplicarRotacao();
        }

        void AplicarRotacao()
        {
            jogador.rotation = Quaternion.Euler(0f, direcao, 0f);           // roda o corpo para os lados
            camara.localRotation = Quaternion.Euler(inclinacao, 0f, 0f);   // inclina só a câmara
        }

        // ---------------- Caminho na rede ----------------

        // Calcula o caminho mais curto na rede até "destino" e transforma-o numa curva suave.
        void CalcularTrajeto(PontoNavegacao destino)
        {
            Vector3 inicio = jogador.position;
            PontoNavegacao origem = rede.MaisProximo(inicio);
            List<PontoNavegacao> nos = CaminhoMaisCurto(origem, destino);
            if (nos == null)
            {
                Debug.LogWarning("[Visita] Não há caminho na rede de " + origem.id + " até " + destino.id + ": vai em linha reta.", this);
                nos = new List<PontoNavegacao> { destino };
            }

            // Pontos de controlo: onde se está + os pontos da rede.
            List<Vector3> controlo = new List<Vector3> { inicio };
            for (int i = 0; i < nos.Count; i++)
            {
                Vector3 p = nos[i].transform.position;
                // O primeiro ponto da rede pode ficar "para trás" (ex.: Seguinte a meio de um troço): salta-se.
                if (i == 0 && nos.Count > 1)
                {
                    Vector3 proximo = nos[1].transform.position;
                    if (Vector3.Distance(inicio, proximo) <= Vector3.Distance(p, proximo)) continue;
                }
                if (Vector3.Distance(controlo[controlo.Count - 1], p) > 0.05f) controlo.Add(p);
            }

            // Curva Catmull-Rom (centrípeta): passa por todos os pontos, sem cantos e sem dar "laçadas".
            trajeto.Clear();
            acumulado.Clear();
            trajeto.Add(controlo[0]);
            for (int i = 0; i < controlo.Count - 1; i++)
            {
                Vector3 p0 = controlo[Mathf.Max(i - 1, 0)];
                Vector3 p1 = controlo[i];
                Vector3 p2 = controlo[i + 1];
                Vector3 p3 = controlo[Mathf.Min(i + 2, controlo.Count - 1)];
                int passos = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.2f));
                for (int k = 1; k <= passos; k++) trajeto.Add(CatmullRom(p0, p1, p2, p3, k / (float)passos));
            }

            // Distâncias acumuladas (para andar a velocidade constante ao longo da curva).
            comprimento = 0f;
            acumulado.Add(0f);
            for (int i = 1; i < trajeto.Count; i++)
            {
                comprimento += Vector3.Distance(trajeto[i - 1], trajeto[i]);
                acumulado.Add(comprimento);
            }
            percorrido = 0f;
        }

        // A posição a "s" metros do início do caminho.
        Vector3 PontoNoTrajeto(float s)
        {
            if (trajeto.Count == 0) return jogador.position;
            if (s <= 0f) return trajeto[0];
            if (s >= comprimento) return trajeto[trajeto.Count - 1];

            // Pesquisa binária: o troço onde fica a distância "s".
            int a = 0, b = acumulado.Count - 1;
            while (b - a > 1)
            {
                int m = (a + b) / 2;
                if (acumulado[m] < s) a = m; else b = m;
            }
            float troco = acumulado[b] - acumulado[a];
            float t = troco > 0.0001f ? (s - acumulado[a]) / troco : 0f;
            return Vector3.Lerp(trajeto[a], trajeto[b], t);
        }

        // Dijkstra: o caminho mais curto (em metros) de "origem" a "destino" no grafo da rede.
        // Devolve a lista de pontos, da origem ao destino (inclusive), ou null se não houver ligação.
        List<PontoNavegacao> CaminhoMaisCurto(PontoNavegacao origem, PontoNavegacao destino)
        {
            if (origem == null || destino == null) return null;
            if (origem == destino) return new List<PontoNavegacao> { destino };

            Dictionary<PontoNavegacao, float> distancia = new Dictionary<PontoNavegacao, float>();
            Dictionary<PontoNavegacao, PontoNavegacao> anterior = new Dictionary<PontoNavegacao, PontoNavegacao>();
            HashSet<PontoNavegacao> fechados = new HashSet<PontoNavegacao>();
            List<PontoNavegacao> abertos = new List<PontoNavegacao> { origem };  // a rede é pequena: uma lista chega
            distancia[origem] = 0f;

            while (abertos.Count > 0)
            {
                // O ponto aberto mais próximo da origem.
                int melhor = 0;
                for (int i = 1; i < abertos.Count; i++)
                    if (distancia[abertos[i]] < distancia[abertos[melhor]]) melhor = i;
                PontoNavegacao atual = abertos[melhor];
                abertos.RemoveAt(melhor);
                if (atual == destino) break;
                fechados.Add(atual);

                foreach (PontoNavegacao v in atual.vizinhos)
                {
                    if (v == null || fechados.Contains(v)) continue;
                    float nova = distancia[atual] + Vector3.Distance(atual.transform.position, v.transform.position);
                    float antiga;
                    if (distancia.TryGetValue(v, out antiga) && antiga <= nova) continue;
                    if (!distancia.ContainsKey(v)) abertos.Add(v);
                    distancia[v] = nova;
                    anterior[v] = atual;
                }
            }

            if (!anterior.ContainsKey(destino)) return null;

            // Reconstrói o caminho do fim para o início e vira-o ao contrário.
            List<PontoNavegacao> caminho = new List<PontoNavegacao>();
            for (PontoNavegacao p = destino; p != null; p = anterior.ContainsKey(p) ? anterior[p] : null) caminho.Add(p);
            caminho.Reverse();
            return caminho;
        }

        // Ponto da curva Catmull-Rom centrípeta entre p1 e p2 (t de 0 a 1).
        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            // "Nós" da curva: a raiz da distância entre pontos (é isto que a torna centrípeta).
            float t0 = 0f;
            float t1 = t0 + Mathf.Max(0.01f, Mathf.Sqrt(Vector3.Distance(p0, p1)));
            float t2 = t1 + Mathf.Max(0.01f, Mathf.Sqrt(Vector3.Distance(p1, p2)));
            float t3 = t2 + Mathf.Max(0.01f, Mathf.Sqrt(Vector3.Distance(p2, p3)));
            float u = Mathf.Lerp(t1, t2, t);

            Vector3 a1 = (t1 - u) / (t1 - t0) * p0 + (u - t0) / (t1 - t0) * p1;
            Vector3 a2 = (t2 - u) / (t2 - t1) * p1 + (u - t1) / (t2 - t1) * p2;
            Vector3 a3 = (t3 - u) / (t3 - t2) * p2 + (u - t2) / (t3 - t2) * p3;
            Vector3 b1 = (t2 - u) / (t2 - t0) * a1 + (u - t0) / (t2 - t0) * a2;
            Vector3 b2 = (t3 - u) / (t3 - t1) * a2 + (u - t1) / (t3 - t1) * a3;
            return (t2 - u) / (t2 - t1) * b1 + (u - t1) / (t2 - t1) * b2;
        }

        // ---------------- Auxiliares ----------------

        // O ponto da rede de uma paragem: o ligado ao POI, ou o ponto com o id indicado.
        PontoNavegacao PontoDa(Paragem p)
        {
            if (p.TemPoi) return rede.PontoDoPoi(p.poiId);
            foreach (PontoNavegacao ponto in rede.Pontos)
                if (ponto.id == p.pontoId) return ponto;
            return null;
        }

        // O nome a mostrar na barra: o título do POI, ou o texto da chave (no idioma atual).
        string NomeDa(Paragem p)
        {
            if (p.TemPoi)
            {
                POITrigger poi;
                if (poisPorId.TryGetValue(p.poiId, out poi) && poi.dados != null) return poi.dados.titulo;
                return p.poiId;
            }
            return string.IsNullOrEmpty(p.chaveNome) ? p.pontoId : Textos.Obter(p.chaveNome);
        }

        // Fecha o cartão / painel do POI, se estiver aberto (conta como visitado pela regra RN03).
        static void FecharJanelas()
        {
            if (POIManager.Instance != null && POIManager.Instance.JanelaAberta) POIManager.Instance.Fechar();
        }

        // Há um ecrã tátil a ser usado (telemóvel)?
        static bool Toque()
        {
            return Touchscreen.current != null && (Application.isMobilePlatform || Mouse.current == null);
        }
    }
}
