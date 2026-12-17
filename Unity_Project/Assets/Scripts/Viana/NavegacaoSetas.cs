// ============================================================================
// NavegacaoSetas.cs
// O modo NAVEGAÇÃO POR SETAS (estilo Google Street View).
// O jogador não anda livremente: está sempre num ponto da rede (PontoNavegacao) e
// salta para os pontos vizinhos clicando nas setas que aparecem no chão.
//
// Como se liga ao Unity:
//   - Está no prefab Assets/Prefabs/ModoJogo.prefab, junto com o ModoJogoManager,
//     que o liga/desliga (começa desligado). Não precisa de mais nada na cena além
//     do objeto "PontosNavegacao" (a rede, ver RedeNavegacao) e do "Jogador".
//   - O "Jogador" continua a existir e é ele que se move de ponto em ponto: assim o
//     POIManager (distância aos POIs) e o Minimapa continuam a funcionar sem mudanças.
//
// Controlos:
//   - Olhar: rato com o cursor preso (como na Exploração Livre); no telemóvel, arrastar o dedo.
//     Usa a sensibilidade das Definições.
//   - Clicar numa seta (com a mira, ou com o ponteiro se o cursor estiver livre / toque): vai para lá.
//   - Teclado: setas esquerda/direita escolhem a seta (fica realçada); seta para cima avança.
//     Sem escolha, fica realçada a seta mais alinhada com a direção para onde se olha.
//   - Esc / P abrem o menu de pausa (MenuPausa); se o cursor ficar livre, um clique (fora das setas) volta a prendê-lo.
//   - Com o cartão ou o painel de um POI aberto, as setas desaparecem e não respondem.
// ============================================================================

using System.Collections.Generic;  // List: as setas visíveis
using UnityEngine;
using UnityEngine.EventSystems;    // EventSystem: sabe se o ponteiro está por cima da interface
using UnityEngine.InputSystem;     // Keyboard, Mouse, Pointer, Touchscreen (o projeto só usa o novo Input System)

namespace Viana
{
    // Ordem -30: corre depois do POIManager (-50) e da CasaGiratoria (-40).
    // Assim, se um clique abriu um POI, este script já o sabe e não usa o mesmo clique.
    [DefaultExecutionOrder(-30)]
    public class NavegacaoSetas : MonoBehaviour
    {
        // ---------------- Campos do Inspector ----------------

        [Header("Ligacoes (vazio = procura na cena)")]
        public RedeNavegacao rede;
        public Transform jogador;
        public Transform camara;
        [Tooltip("Material das setas (URP Unlit). A cor muda por seta.")]
        public Material materialSeta;

        [Header("Setas")]
        [Tooltip("Distância (m) da seta ao ponto onde se está, no chão")]
        public float distanciaSeta = 1.8f;
        [Tooltip("Tamanho da seta (1 = cerca de 0,8 m de largura)")]
        public float tamanhoSeta = 1f;
        public Color corSeta = new Color(1f, 1f, 1f, 1f);
        public Color corRealce = new Color(0.10f, 0.50f, 0.90f, 1f);  // o mesmo azul dos botões escolhidos
        public Color corContorno = new Color(0f, 0f, 0f, 1f);

        [Header("Deslize entre pontos")]
        [Tooltip("Duração mínima e máxima do deslize, em segundos (depende da distância)")]
        public float duracaoMinima = 0.5f;
        public float duracaoMaxima = 1.0f;
        [Tooltip("Metros por segundo usados para calcular a duração (fica entre o mínimo e o máximo)")]
        public float velocidadeDeslize = 6f;

        [Header("Olhar")]
        public float limiteVertical = 85f;
        [Tooltip("Multiplica a sensibilidade das Definições quando se arrasta o dedo no ecrã")]
        public float fatorToque = 1.5f;
        [Tooltip("Graus que é preciso rodar a vista para se esquecer a seta escolhida com o teclado")]
        public float anguloEsquecerEscolha = 40f;

        // ---------------- Estado interno ----------------

        // Uma seta visível no chão, a apontar para um vizinho.
        class Seta
        {
            public PontoNavegacao destino;
            public GameObject objeto;
            public Collider colisor;
            public Renderer desenho;
            public float direcao;  // ângulo (graus, à volta do eixo Y) para onde aponta
        }

        readonly List<Seta> setas = new List<Seta>();
        Transform raizSetas;        // pai de todas as setas (para as esconder de uma vez)
        Mesh malhaSeta;             // a forma da seta (criada por código)
        Mesh malhaContorno;         // a mesma forma, um pouco maior (contorno escuro)
        MaterialPropertyBlock blocoCor;
        CharacterController controlador;

        bool entrou;                // verdadeiro depois de o OnEnable ter preparado tudo
        PontoNavegacao atual;       // o ponto onde se está (ou para onde se vai)
        float inclinacao;           // rotação vertical da câmara (positivo = olhar para baixo)
        float inclinacaoAoEntrar;   // para devolver à Exploração Livre a câmara como estava

        // Deslize
        bool aDeslizar;
        Vector3 deslizeInicio, deslizeFim;
        float deslizeTempo, deslizeDuracao;

        // Escolha com o teclado (-1 = nenhuma) e a direção da vista quando se escolheu.
        int escolhaTeclado = -1;
        float direcaoAoEscolher;
        Seta realcada;              // a seta realçada neste frame

        // Toque / arrasto (telemóvel)
        bool aArrastar;
        Vector2 inicioToque;

        // Verdadeiro enquanto a câmara desliza entre pontos.
        public bool ADeslizar { get { return aDeslizar; } }
        // O ponto onde o jogador está.
        public PontoNavegacao PontoAtual { get { return atual; } }

        // ---------------- Ligar / desligar o modo ----------------

        void Awake()
        {
            blocoCor = new MaterialPropertyBlock();
            malhaSeta = CriarMalhaSeta(0f);
            malhaContorno = CriarMalhaSeta(0.045f);
        }

        // OnEnable: entra no modo. O jogador desliza até ao ponto da rede mais próximo.
        void OnEnable()
        {
            if (rede == null) rede = RedeNavegacao.Instance != null ? RedeNavegacao.Instance : FindFirstObjectByType<RedeNavegacao>();
            if (jogador == null)
            {
                GameObject obj = GameObject.FindGameObjectWithTag("Player");
                if (obj != null) jogador = obj.transform;
            }
            if (camara == null && Camera.main != null) camara = Camera.main.transform;

            if (rede == null || jogador == null || camara == null || rede.Pontos.Count == 0)
            {
                Debug.LogError("[Setas] Falta a rede de pontos (PontosNavegacao), o Jogador ou a câmara. Corre Viana > Navegação > Gerar rede.", this);
                enabled = false;
                return;
            }

            // O CharacterController fica desligado: aqui é este script que põe o jogador no sítio.
            controlador = jogador.GetComponent<CharacterController>();
            if (controlador != null) controlador.enabled = false;

            // Lê a inclinação atual da câmara (o eulerAngles vai de 0 a 360; passa para -180..180).
            float x = camara.localEulerAngles.x;
            inclinacao = x > 180f ? x - 360f : x;
            inclinacaoAoEntrar = inclinacao;

            if (raizSetas == null)
            {
                raizSetas = new GameObject("SetasNavegacao").transform;
                raizSetas.SetParent(transform, false);
            }

            entrou = true;
            IrPara(rede.MaisProximo(jogador.position));
            PrenderCursor(!ModoToque.Ativo);
        }

        // OnDisable: sai do modo (F2). O jogador fica no ponto onde estava e volta a poder andar.
        void OnDisable()
        {
            if (!entrou || jogador == null) return;  // nunca chegou a entrar no modo (ex.: falta a rede)
            entrou = false;

            if (aDeslizar) { jogador.position = deslizeFim; aDeslizar = false; }  // acaba o deslize de uma vez
            LimparSetas();
            if (controlador != null) controlador.enabled = true;

            // O JogadorSimples guarda a sua própria inclinação: repõe-se a de quando se entrou,
            // para a câmara não dar um salto ao mexer o rato.
            if (camara != null) camara.localRotation = Quaternion.Euler(inclinacaoAoEntrar, 0f, 0f);
            PrenderCursor(false);
        }

        void OnDestroy()
        {
            if (malhaSeta != null) Destroy(malhaSeta);
            if (malhaContorno != null) Destroy(malhaContorno);
        }

        // ---------------- Cada frame ----------------

        void Update()
        {
            // Com uma janela de POI aberta (ou no frame em que fechou), as setas não existem para o jogador.
            POIManager pois = POIManager.Instance;
            bool janela = pois != null && (pois.JanelaAberta || pois.FechouNesteFrame);
            if (raizSetas != null) raizSetas.gameObject.SetActive(!janela && !aDeslizar);
            if (janela) { aArrastar = false; return; }
            // Com o menu de pausa aberto (ou no frame em que fechou), não se olha nem se clica nas setas.
            if (MenuPausa.Bloqueia) { aArrastar = false; return; }

            Keyboard teclado = Keyboard.current;
            Mouse rato = Mouse.current;

            Olhar(rato);

            if (aDeslizar) { Deslizar(); return; }

            // --- Seta apontada pelo rato/mira e realce ---
            Seta apontada = SetaApontada();
            Teclado(teclado);
            AtualizarRealce(apontada);

            // --- Cliques / toques ---
            Pointer ponteiro = Pointer.current;
            if (ponteiro == null) return;
            bool cursorPreso = CursorPreso();

            if (cursorPreso || !Toque())
            {
                // Rato: conta o carregar (como nos marcadores dos POIs).
                if (!ponteiro.press.wasPressedThisFrame) return;
                if (!cursorPreso && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

                if (apontada != null) Avancar(apontada);
                else if (!cursorPreso && !ModoToque.Ativo) PrenderCursor(true);  // clique no vazio prende o cursor
            }
            else
            {
                // Toque: conta o levantar do dedo, se não se arrastou (arrastar é para olhar).
                if (ponteiro.press.wasReleasedThisFrame && !aArrastar && apontada != null) Avancar(apontada);
            }
        }

        // ---------------- Olhar ----------------

        void Olhar(Mouse rato)
        {
            float sens = Definicoes.Sensibilidade;
            Vector2 delta = Vector2.zero;

            if (CursorPreso() && rato != null)
            {
                delta = FiltroRato.Delta(rato) * sens;  // sem picos do browser (ver FiltroRato)
            }
            else if (Toque())
            {
                // Arrastar o dedo "agarra" a vista: arrastar para a direita roda para a esquerda.
                Touchscreen ecra = Touchscreen.current;
                var toque = ecra.primaryTouch;
                if (toque.press.wasPressedThisFrame) { aArrastar = false; inicioToque = toque.position.ReadValue(); }
                if (toque.press.isPressed)
                {
                    if ((toque.position.ReadValue() - inicioToque).magnitude > 15f) aArrastar = true;  // mexeu o dedo: é arrasto
                    if (aArrastar) delta = -toque.delta.ReadValue() * sens * fatorToque;
                }
            }

            if (delta == Vector2.zero) return;
            jogador.Rotate(0f, delta.x, 0f);  // roda o corpo para os lados
            inclinacao = Mathf.Clamp(inclinacao - delta.y, -limiteVertical, limiteVertical);
            camara.localRotation = Quaternion.Euler(inclinacao, 0f, 0f);  // inclina só a câmara
        }

        // ---------------- Teclado e realce ----------------

        void Teclado(Keyboard teclado)
        {
            if (teclado == null || setas.Count == 0) return;

            // Esquerda/direita: escolhe a seta seguinte, pela ordem dos ângulos à volta do jogador.
            int passo = 0;
            if (teclado.rightArrowKey.wasPressedThisFrame) passo = 1;
            if (teclado.leftArrowKey.wasPressedThisFrame) passo = -1;
            if (passo != 0)
            {
                List<int> ordem = OrdemPorAngulo();
                int atualIdx = realcada != null ? setas.IndexOf(realcada) : -1;
                int pos = ordem.IndexOf(atualIdx);
                pos = pos < 0 ? (passo > 0 ? 0 : ordem.Count - 1) : (pos + passo + ordem.Count) % ordem.Count;
                escolhaTeclado = ordem[pos];
                direcaoAoEscolher = jogador.eulerAngles.y;
            }

            // Para cima: avança para a seta realçada.
            if (teclado.upArrowKey.wasPressedThisFrame && realcada != null) Avancar(realcada);
        }

        // Índices das setas ordenados pelo ângulo em relação à vista (da esquerda para a direita).
        List<int> OrdemPorAngulo()
        {
            List<int> ordem = new List<int>();
            for (int i = 0; i < setas.Count; i++) ordem.Add(i);
            float vista = jogador.eulerAngles.y;
            ordem.Sort((a, b) => Mathf.DeltaAngle(vista, setas[a].direcao).CompareTo(Mathf.DeltaAngle(vista, setas[b].direcao)));
            return ordem;
        }

        // Escolhe a seta realçada: a apontada pelo rato/mira; senão a escolhida com o teclado;
        // senão a mais alinhada com a direção para onde se olha.
        void AtualizarRealce(Seta apontada)
        {
            // Se a vista rodou muito desde a escolha com o teclado, esquece-a.
            if (escolhaTeclado >= 0 && Mathf.Abs(Mathf.DeltaAngle(direcaoAoEscolher, jogador.eulerAngles.y)) > anguloEsquecerEscolha)
                escolhaTeclado = -1;

            Seta nova = apontada;
            if (nova == null && escolhaTeclado >= 0 && escolhaTeclado < setas.Count) nova = setas[escolhaTeclado];
            if (nova == null) nova = MaisAlinhada();

            if (nova == realcada) return;
            realcada = nova;
            foreach (Seta s in setas) PintarSeta(s, s == realcada);
        }

        Seta MaisAlinhada()
        {
            Seta melhor = null;
            float melhorAngulo = float.MaxValue;
            float vista = jogador.eulerAngles.y;
            foreach (Seta s in setas)
            {
                float a = Mathf.Abs(Mathf.DeltaAngle(vista, s.direcao));
                if (a < melhorAngulo) { melhorAngulo = a; melhor = s; }
            }
            return melhor;
        }

        // Lança um raio desde a câmara (mira ou ponteiro) e devolve a seta atingida, se nenhuma parede estiver à frente.
        Seta SetaApontada()
        {
            if (setas.Count == 0 || Camera.main == null) return null;
            Pointer ponteiro = Pointer.current;
            bool centro = CursorPreso();
            if (!centro && ponteiro == null) return null;
            if (!centro && Toque() && !ponteiro.press.isPressed && !ponteiro.press.wasReleasedThisFrame) return null;

            Vector2 posicao = centro ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) : ponteiro.position.ReadValue();
            Ray raio = Camera.main.ScreenPointToRay(posicao);
            RaycastHit[] acertos = Physics.RaycastAll(raio, 30f, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(acertos, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit h in acertos)
            {
                foreach (Seta s in setas)
                    if (h.collider == s.colisor) return s;
                if (h.collider.isTrigger || h.collider.CompareTag("Player")) continue;  // zonas invisíveis e o jogador não tapam
                return null;  // uma parede (ou o chão) está à frente
            }
            return null;
        }

        // ---------------- Mover entre pontos ----------------

        void Avancar(Seta seta)
        {
            if (seta != null && seta.destino != null) IrPara(seta.destino);
        }

        // Começa o deslize suave até ao ponto "destino".
        void IrPara(PontoNavegacao destino)
        {
            if (destino == null) return;
            atual = destino;
            escolhaTeclado = -1;
            LimparSetas();

            deslizeInicio = jogador.position;
            deslizeFim = destino.transform.position;
            float dist = Vector3.Distance(deslizeInicio, deslizeFim);
            deslizeDuracao = Mathf.Clamp(dist / Mathf.Max(0.1f, velocidadeDeslize), duracaoMinima, duracaoMaxima);
            deslizeTempo = 0f;
            aDeslizar = dist > 0.01f;
            if (!aDeslizar) CriarSetas();
        }

        void Deslizar()
        {
            // Time.deltaTime pára com o jogo parado (POI aberto), por isso o deslize também pára.
            deslizeTempo += Time.deltaTime;
            float t = Mathf.Clamp01(deslizeTempo / deslizeDuracao);
            float suave = t * t * (3f - 2f * t);  // "ease in-out": começa e acaba devagar
            jogador.position = Vector3.Lerp(deslizeInicio, deslizeFim, suave);

            if (t >= 1f)
            {
                aDeslizar = false;
                CriarSetas();
            }
        }

        // ---------------- Setas no chão ----------------

        void CriarSetas()
        {
            LimparSetas();
            if (atual == null) return;
            Vector3 origem = atual.transform.position;

            foreach (PontoNavegacao v in atual.vizinhos)
            {
                if (v == null || v == atual) continue;
                Vector3 dir = v.transform.position - origem;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                dir.Normalize();

                // A seta fica no chão a "distanciaSeta" metros, na direção do vizinho.
                // Procura o chão nesse sítio (nas escadas os degraus estão mais acima ou abaixo).
                float d = Mathf.Min(distanciaSeta, Vector3.Distance(origem, v.transform.position) * 0.6f);
                Vector3 pos = origem + dir * d;
                pos.y = AlturaDoChao(pos, origem.y) + 0.03f;

                GameObject obj = new GameObject("Seta_" + v.name);
                obj.transform.SetParent(raizSetas, false);
                obj.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir, Vector3.up));
                obj.transform.localScale = Vector3.one * tamanhoSeta;

                // Contorno escuro por baixo (a seta lê-se melhor em chãos claros).
                GameObject contorno = new GameObject("Contorno");
                contorno.transform.SetParent(obj.transform, false);
                contorno.transform.localPosition = new Vector3(0f, -0.01f, 0f);
                Renderer rc = AdicionarDesenho(contorno, malhaContorno);
                rc.GetPropertyBlock(blocoCor);
                blocoCor.SetColor("_BaseColor", corContorno);
                rc.SetPropertyBlock(blocoCor);

                Seta s = new Seta
                {
                    destino = v,
                    objeto = obj,
                    desenho = AdicionarDesenho(obj, malhaSeta),
                    direcao = Quaternion.LookRotation(dir).eulerAngles.y,
                };

                // Collider (Trigger) para os cliques. É mais alto do que a seta, para ser fácil acertar.
                BoxCollider caixa = obj.AddComponent<BoxCollider>();
                caixa.isTrigger = true;
                caixa.center = new Vector3(0f, 0.1f, 0f);
                caixa.size = new Vector3(1.0f, 0.25f, 1.0f);
                s.colisor = caixa;

                setas.Add(s);
                PintarSeta(s, false);
            }
            realcada = null;
            AtualizarRealce(null);
        }

        Renderer AdicionarDesenho(GameObject obj, Mesh malha)
        {
            obj.AddComponent<MeshFilter>().sharedMesh = malha;
            MeshRenderer r = obj.AddComponent<MeshRenderer>();
            r.sharedMaterial = materialSeta;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void PintarSeta(Seta s, bool realce)
        {
            if (s.desenho == null) return;
            s.desenho.GetPropertyBlock(blocoCor);
            blocoCor.SetColor("_BaseColor", realce ? corRealce : corSeta);
            s.desenho.SetPropertyBlock(blocoCor);
            // A seta realçada fica um pouco maior.
            s.objeto.transform.localScale = Vector3.one * tamanhoSeta * (realce ? 1.15f : 1f);
        }

        void LimparSetas()
        {
            foreach (Seta s in setas)
                if (s.objeto != null) Destroy(s.objeto);
            setas.Clear();
            realcada = null;
        }

        // Altura do chão do modelo numa posição (raio para baixo). Se não encontrar, devolve "omissao".
        static float AlturaDoChao(Vector3 pos, float omissao)
        {
            float melhor = omissao;
            float menorDif = float.MaxValue;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(pos.x, omissao + 1.2f, pos.z), Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.CompareTag("Player") || h.normal.y < 0.7f) continue;
                float dif = Mathf.Abs(h.point.y - omissao);
                if (dif < menorDif) { menorDif = dif; melhor = h.point.y; }
            }
            return melhor;
        }

        // A forma da seta: uma "asa" em V (chevron) deitada no chão, a apontar para +Z.
        // "margem" alarga a forma para todos os lados por igual (serve para o contorno).
        // Tem as duas faces, para se ver de qualquer lado.
        static Mesh CriarMalhaSeta(float margem)
        {
            // Os lados inclinados fazem 45°: ao afastá-los "margem" metros, os cantos andam margem × √2.
            float mg = margem, r2 = 1.41421f * margem;
            Vector3[] v =
            {
                new Vector3(0f, 0f, 0.32f + r2),                    // 0 ponta
                new Vector3(0.42f + mg, 0f, -0.10f - mg + r2),        // 1 direita, fora
                new Vector3(0.42f + mg, 0f, -0.36f - mg - r2),        // 2 direita, dentro
                new Vector3(0f, 0f, 0.06f - r2),                    // 3 ponta, dentro
                new Vector3(-0.42f - mg, 0f, -0.36f - mg - r2),       // 4 esquerda, dentro
                new Vector3(-0.42f - mg, 0f, -0.10f - mg + r2),       // 5 esquerda, fora
            };
            int[] frente = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
            int[] tri = new int[frente.Length * 2];
            for (int i = 0; i < frente.Length; i += 3)
            {
                tri[i] = frente[i]; tri[i + 1] = frente[i + 1]; tri[i + 2] = frente[i + 2];
                int j = frente.Length + i;  // a mesma face, ao contrário (lado de baixo)
                tri[j] = frente[i]; tri[j + 1] = frente[i + 2]; tri[j + 2] = frente[i + 1];
            }
            Mesh m = new Mesh { name = "SetaNavegacao" };
            m.vertices = v;
            m.triangles = tri;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------------- Auxiliares ----------------

        // Cursor preso ao centro do ecrã? (No telemóvel não há cursor.)
        static bool CursorPreso()
        {
            return Cursor.lockState == CursorLockMode.Locked && !ModoToque.Ativo;
        }

        // Há um ecrã tátil a ser usado (telemóvel)?
        static bool Toque()
        {
            return Touchscreen.current != null && ModoToque.Ativo;
        }

        static void PrenderCursor(bool prender)
        {
            Cursor.lockState = prender ? CursorLockMode.Locked : CursorLockMode.None;
            if (prender) FiltroRato.IgnorarProximosFrames();  // o 1.º movimento depois de prender pode ser um pico
            Cursor.visible = !prender;
        }
    }
}
