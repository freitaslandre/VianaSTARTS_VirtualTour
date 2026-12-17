// ============================================================================
// POIManager.cs
// O "cérebro" dos POIs. Há UM por cena, ligado ao Canvas (a interface).
//
// Como funciona (desenho escolhido pela autora):
//   1. O jogador aponta para a ESFERA (marcador) de um POI e clica, estando dentro da zona de ativação (RN01).
//        - Cursor preso (modo normal): aponta-se com a MIRA, o pontinho no centro do ecrã.
//        - Cursor livre (depois de carregar no Esc) ou toque no Android: usa-se a posição do ponteiro.
//   2. Aparece um CARTÃO pequeno ao lado da esfera, com título, resumo e dois ícones: "Saber mais" e "X".
//   3. "Saber mais" abre o PAINEL GRANDE com o texto completo e as imagens.
//   4. Fecha-se com o X, com o Esc, ou clicando fora do cartão.
//   5. Com uma janela aberta o jogo pára (regra RN02).
//   6. O POI conta como visitado se uma janela esteve aberta 3 segundos ou mais (regra RN03).
//
// A rotação do rato NÃO é tratada aqui: continua no JogadorSimples, como antes.
// ============================================================================

using System.Collections.Generic;  // HashSet: conjunto sem repetidos (POIs visitados)
using TMPro;                       // TMP_Text: texto de qualidade (TextMeshPro)
using UnityEngine;
using UnityEngine.EventSystems;    // EventSystem: sabe se o rato está por cima da interface
using UnityEngine.InputSystem;     // Pointer, Keyboard: rato/toque e teclado (o projeto só usa o novo Input System)
using UnityEngine.UI;              // Image e Button

namespace Viana
{
    // Faz o Update deste script correr ANTES do JogadorSimples (que tem a ordem 0).
    // Assim, se um clique abre um POI, o JogadorSimples já sabe que há uma janela aberta e não mexe no cursor.
    [DefaultExecutionOrder(-50)]
    public class POIManager : MonoBehaviour
    {
        // Permite a qualquer script chamar POIManager.Instance (só pode haver um POIManager).
        public static POIManager Instance { get; private set; }

        // ----- Campos que se ligam no Inspector (arrastando objetos do Canvas) -----

        [Header("Cartao pequeno (aparece ao lado do marcador)")]
        public RectTransform cartaoRaiz;   // o cartão inteiro
        public TMP_Text cartaoTitulo;      // título no cartão
        public TMP_Text cartaoResumo;      // resumo no cartão
        public RectTransform cartaoBico;   // o "bico" que aponta para o marcador (opcional)
        [Tooltip("Distancia do cartao ao marcador, em unidades do Canvas (x positivo = para a direita)")]
        public Vector2 cartaoDeslocamento = new Vector2(40f, 0f);

        [Header("Mira (ponto no centro do ecra)")]
        public GameObject miraRaiz;        // só aparece com o cursor preso e sem janelas abertas

        [Header("Painel grande (botao Saber mais)")]
        public GameObject painelRaiz;
        public TMP_Text tituloTexto;
        public TMP_Text temaTexto;
        public TMP_Text corpoTexto;
        public Image imagemUI;
        public TMP_Text legendaTexto;
        public Button botaoImagemSeguinte;

        [Header("Progresso")]
        public TMP_Text progressoTexto;    // "POIs visitados: X / N"

        [Header("Regras")]
        [Tooltip("Segundos com uma janela aberta para o POI contar como visitado (RN03)")]
        public float segundosParaVisitado = 3f;
        [Tooltip("Distancia maxima, em metros, a que um clique apanha um marcador")]
        public float distanciaMaximaClique = 100f;

        // ----- Estado interno -----

        POITrigger selecionado;   // o POI cujo cartão está aberto (ou null)
        POIData abertoAgora;      // os dados desse POI
        int indiceImagem;         // índice da imagem que se vê no painel grande
        float tempoAberto;        // segundos com uma janela aberta
        int totalPois;            // quantos POIs existem na cena (o "N" do progresso)
        int frameFecho = -1;      // frame em que se fechou a última janela
        bool cursorEstavaPreso;   // o cursor estava preso quando abrimos o cartão? (para o repor ao fechar)
        Transform jogador;        // o jogador (para medir a distância ao POI)
        Camera camara;            // a câmara principal (para apontar o rato e posicionar o cartão)
        Canvas canvasRaiz;        // o Canvas, para saber a escala da interface
        readonly HashSet<string> visitados = new HashSet<string>();

        // Verdadeiro se o cartão pequeno está visível.
        public bool CartaoAberto { get { return cartaoRaiz != null && cartaoRaiz.gameObject.activeSelf; } }
        // Verdadeiro se o painel grande está visível.
        public bool PainelGrandeAberto { get { return painelRaiz != null && painelRaiz.activeSelf; } }
        // Verdadeiro se a lista de POIs (tecla M) está aberta. Quem o muda é o ListaPOIs.
        public bool ListaAberta { get; private set; }
        // Verdadeiro se há qualquer janela aberta (o JogadorSimples usa isto para não mexer no cursor).
        public bool JanelaAberta { get { return CartaoAberto || PainelGrandeAberto || ListaAberta; } }
        // Mantido com o nome antigo, por compatibilidade com outros scripts.
        public bool PainelAberto { get { return JanelaAberta; } }
        // Verdadeiro no frame em que acabou de se fechar uma janela.
        public bool FechouNesteFrame { get { return frameFecho == Time.frameCount; } }
        // Verdadeiro se o POI com este id já conta como visitado (o Minimapa usa isto para mudar a cor).
        public bool FoiVisitado(string id) { return id != null && visitados.Contains(id); }

        // Cursor preso ao centro do ecrã? (No telemóvel não há cursor, por isso conta sempre como "livre".)
        static bool CursorPreso()
        {
            return Cursor.lockState == CursorLockMode.Locked && !ModoToque.Ativo;
        }

        // Awake: garante que só existe um POIManager.
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // Start: prepara referências e esconde as janelas.
        void Start()
        {
            totalPois = FindObjectsByType<POITrigger>(FindObjectsSortMode.None).Length;
            camara = Camera.main;

            // Procura o jogador pela tag "Player".
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) jogador = obj.transform;

            if (cartaoRaiz != null)
            {
                Canvas c = cartaoRaiz.GetComponentInParent<Canvas>();
                if (c != null) canvasRaiz = c.rootCanvas;
                cartaoRaiz.gameObject.SetActive(false);
            }
            if (painelRaiz != null) painelRaiz.SetActive(false);
            AtualizarProgresso();

            // Os conteúdos podem chegar mais tarde, do Supabase (ver POIDataManager).
            // Inscreve-se no aviso; se os dados já tiverem chegado, atualiza logo.
            if (POIDataManager.Instance != null)
            {
                POIDataManager.Instance.DadosCarregados += AoCarregarDados;
                if (POIDataManager.Instance.Carregado) AoCarregarDados(POIDataManager.Instance.Estado);
            }
        }

        // Se este objeto for destruído, garante que o jogo não fica parado.
        void OnDestroy()
        {
            if (POIDataManager.Instance != null) POIDataManager.Instance.DadosCarregados -= AoCarregarDados;
            if (Instance == this) { Instance = null; Time.timeScale = 1f; }
        }

        // Chamado pelo POIDataManager quando os dados (Online, Cache ou Local) já estão nos POIs.
        // O cartão e o painel leem sempre "poi.dados" no momento em que abrem, por isso já
        // mostram os textos novos. Aqui só é preciso recontar o total de POIs.
        void AoCarregarDados(OrigemDados origem)
        {
            int n = 0;
            foreach (POITrigger t in FindObjectsByType<POITrigger>(FindObjectsSortMode.None))
                if (t.dados != null) n++;  // só contam os POIs que têm dados
            totalPois = n;
            AtualizarProgresso();
        }

        // Chamado pelo ListaPOIs quando a lista abre ou fecha.
        public void DefinirListaAberta(bool aberta)
        {
            ListaAberta = aberta;
            if (!aberta) frameFecho = Time.frameCount;  // o clique ou tecla que fechou não conta para mais nada
        }

        void Update()
        {
            // Com o jogo parado (timeScale = 0) usamos o tempo "sem escala" para contar os segundos.
            if (CartaoAberto || PainelGrandeAberto) tempoAberto += Time.unscaledDeltaTime;

            // A mira (pontinho no centro) só aparece com o cursor preso e sem janelas abertas.
            if (miraRaiz != null) miraRaiz.SetActive(CursorPreso() && !JanelaAberta);

            // Com a lista aberta, quem trata das teclas e dos cliques é o ListaPOIs.
            if (ListaAberta) return;
            // Com o menu de pausa aberto (ou no frame em que fechou), os cliques são da pausa.
            if (MenuPausa.Bloqueia) return;

            // Esc fecha tudo.
            Keyboard teclado = Keyboard.current;
            if (JanelaAberta && teclado != null && teclado.escapeKey.wasPressedThisFrame) { Fechar(); return; }

            // "Pointer" junta o rato e o toque no ecrã. Só interessa o frame em que se carrega.
            Pointer ponteiro = Pointer.current;
            if (ponteiro == null || !ponteiro.press.wasPressedThisFrame) return;

            // Com o painel grande aberto, os cliques são todos da interface.
            if (PainelGrandeAberto) return;

            // Cursor preso: a "mira" é o centro do ecrã. Cursor livre ou toque: usa-se a posição do ponteiro.
            bool usarCentro = CursorPreso();

            // Com o cursor livre, um clique em cima da interface (botão, cartão...) não é um clique no cenário.
            if (!usarCentro && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector2 posicao = usarCentro ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) : ponteiro.position.ReadValue();
            POITrigger clicado = ProcurarMarcador(posicao);

            // Se havia um cartão aberto, um clique fora dele fecha-o.
            if (CartaoAberto)
            {
                POITrigger anterior = selecionado;
                Fechar();
                if (clicado == null || clicado == anterior) return;  // clicou no vazio ou no mesmo marcador: fica fechado
            }

            if (clicado != null) AbrirCartao(clicado);
        }

        // O cartão acompanha o marcador no ecrã. LateUpdate corre depois de tudo se ter movido.
        void LateUpdate()
        {
            if (CartaoAberto) PosicionarCartao();
        }

        // ---------- Clique no marcador ----------

        // Dispara um raio desde a câmara, na direção apontada, e devolve o POI cujo marcador foi apanhado.
        POITrigger ProcurarMarcador(Vector2 posicaoEcra)
        {
            if (camara == null) return null;
            Ray raio = camara.ScreenPointToRay(posicaoEcra);

            // RaycastAll devolve tudo o que o raio atravessa; "Collide" inclui os Triggers (o marcador é um Trigger).
            RaycastHit[] acertos = Physics.RaycastAll(raio, distanciaMaximaClique, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(acertos, (a, b) => a.distance.CompareTo(b.distance));  // do mais perto ao mais longe

            foreach (RaycastHit h in acertos)
            {
                if (h.collider.CompareTag("Player")) continue;  // ignora o próprio jogador

                POITrigger poi = h.collider.GetComponentInParent<POITrigger>();
                if (h.collider.isTrigger)
                {
                    // Trigger do marcador = filho do POI. Trigger da zona = o próprio objeto do POI (ignora).
                    if (poi != null && h.collider.gameObject != poi.gameObject) return poi;
                    continue;
                }
                return null;  // um sólido (parede, pilar...) está à frente: o marcador não se vê
            }
            return null;
        }

        // O jogador está dentro da zona de ativação do POI? (distância na horizontal, regra RN01)
        bool DentroDaZona(POITrigger poi)
        {
            if (jogador == null || poi.dados == null) return false;
            Vector3 d = jogador.position - poi.transform.position;
            d.y = 0f;  // ignora a diferença de altura
            return d.magnitude <= poi.dados.raioAtivacao;
        }

        // ---------- Cartão pequeno ----------

        void AbrirCartao(POITrigger poi)
        {
            if (poi.dados == null || cartaoRaiz == null) return;
            if (!DentroDaZona(poi))
            {
                Debug.Log("[POI] " + poi.dados.titulo + ": estás fora da zona de ativação (" + poi.dados.raioAtivacao + " m). Aproxima-te.");
                return;
            }

            selecionado = poi;
            abertoAgora = poi.dados;
            indiceImagem = 0;
            tempoAberto = 0f;

            if (cartaoTitulo != null) cartaoTitulo.text = abertoAgora.titulo;
            if (cartaoResumo != null) cartaoResumo.text = abertoAgora.resumo;

            cartaoRaiz.gameObject.SetActive(true);
            PosicionarCartao();

            Time.timeScale = 0f;                       // RN02: o jogo pára
            cursorEstavaPreso = CursorPreso();         // lembra o estado para o repor ao fechar
            Cursor.lockState = CursorLockMode.None;    // liberta o cursor para se poder clicar no cartão
            Cursor.visible = true;
        }

        // Põe o cartão ao lado do marcador, no ecrã. Passa para a esquerda se faltar espaço à direita.
        void PosicionarCartao()
        {
            if (selecionado == null || camara == null || cartaoRaiz == null) return;

            // O marcador é o primeiro filho do POI (a esfera). Se não houver, usa o próprio POI.
            Transform marcador = selecionado.transform.childCount > 0 ? selecionado.transform.GetChild(0) : selecionado.transform;
            Vector3 ecra = camara.WorldToScreenPoint(marcador.position);
            if (ecra.z <= 0f) return;  // marcador atrás da câmara: não mexe

            float escala = canvasRaiz != null ? canvasRaiz.scaleFactor : 1f;  // unidades do Canvas -> píxeis
            float largura = cartaoRaiz.rect.width * escala;
            float altura = cartaoRaiz.rect.height * escala;
            Vector2 desloc = cartaoDeslocamento * escala;

            bool paraEsquerda = ecra.x + desloc.x + largura > Screen.width;  // não cabe à direita?
            cartaoRaiz.pivot = new Vector2(paraEsquerda ? 1f : 0f, 0.5f);

            // O bico fica no lado do cartão que está virado para o marcador.
            if (cartaoBico != null)
            {
                cartaoBico.anchorMin = cartaoBico.anchorMax = new Vector2(paraEsquerda ? 1f : 0f, 0.5f);
                cartaoBico.anchoredPosition = Vector2.zero;
            }

            float x = ecra.x + (paraEsquerda ? -desloc.x : desloc.x);
            float y = Mathf.Clamp(ecra.y + desloc.y, altura * 0.5f, Screen.height - altura * 0.5f);  // não sai do ecrã
            cartaoRaiz.position = new Vector3(x, y, 0f);  // num Canvas Overlay, a posição é em píxeis do ecrã
        }

        // ---------- Ligar ao OnClick dos botões da interface ----------

        // Ícone "Saber mais" do cartão: abre o painel grande com o texto completo.
        public void SaberMais()
        {
            if (abertoAgora == null || painelRaiz == null) return;

            if (tituloTexto != null) tituloTexto.text = abertoAgora.titulo;
            if (temaTexto != null) temaTexto.text = abertoAgora.tema;
            if (corpoTexto != null) corpoTexto.text = abertoAgora.texto;
            MostrarImagem();

            if (cartaoRaiz != null) cartaoRaiz.gameObject.SetActive(false);  // o cartão dá lugar ao painel grande
            painelRaiz.SetActive(true);
        }

        // Ícone "X" do cartão.
        public void FecharCartao()
        {
            Fechar();
        }

        // Fecha tudo (botão Fechar do painel grande, X do cartão, Esc ou clique fora).
        public void Fechar()
        {
            // RN03: só conta como visitado se esteve aberto tempo suficiente.
            if (abertoAgora != null && tempoAberto >= segundosParaVisitado) visitados.Add(abertoAgora.id);

            abertoAgora = null;
            selecionado = null;
            if (painelRaiz != null) painelRaiz.SetActive(false);
            if (cartaoRaiz != null) cartaoRaiz.gameObject.SetActive(false);

            frameFecho = Time.frameCount;  // regista o frame em que fechou
            Time.timeScale = 1f;           // o jogo volta a andar

            // Se o cursor estava preso antes de abrir, volta a prendê-lo para se poder olhar logo com o rato.
            if (cursorEstavaPreso && !ModoToque.Ativo)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                FiltroRato.IgnorarProximosFrames();  // o 1.º movimento depois de prender pode ser um pico
            }
            cursorEstavaPreso = false;

            AtualizarProgresso();
        }

        // Mostra a imagem seguinte do POI (botão "Imagem seguinte" do painel grande).
        public void ImagemSeguinte()
        {
            if (abertoAgora == null || abertoAgora.imagens == null || abertoAgora.imagens.Length == 0) return;
            indiceImagem = (indiceImagem + 1) % abertoAgora.imagens.Length;  // % volta ao início depois da última
            MostrarImagem();
        }

        // ---------- Abrir por código (Visita Guiada) ----------

        // Abre o cartão de um POI sem ser preciso clicar no marcador (a Visita Guiada usa isto ao chegar
        // a uma paragem). Segue as mesmas regras de um clique: tem de se estar na zona de ativação (RN01),
        // o jogo pára (RN02) e conta como visitado ao fechar, se esteve aberto tempo suficiente (RN03).
        // Devolve verdadeiro se o cartão ficou aberto.
        public bool AbrirCartaoDe(POITrigger poi)
        {
            if (poi == null) return false;
            if (JanelaAberta) Fechar();  // fecha o que estiver aberto (e conta-o, se for o caso)
            AbrirCartao(poi);
            return CartaoAberto;
        }

        // ---------- Mantidos por compatibilidade com o POITrigger ----------
        // Já não são precisos: a distância ao POI é medida no momento do clique.
        public void PoiAoAlcance(POITrigger poi) { }
        public void PoiForaDoAlcance(POITrigger poi) { }

        // ---------- Auxiliares ----------

        // Atualiza a imagem e a legenda do painel grande. Esconde-as se o POI não tiver imagens.
        void MostrarImagem()
        {
            bool temImagens = abertoAgora != null && abertoAgora.imagens != null && abertoAgora.imagens.Length > 0;
            if (imagemUI != null)
            {
                imagemUI.gameObject.SetActive(temImagens);
                if (temImagens) imagemUI.sprite = abertoAgora.imagens[indiceImagem];
            }
            if (legendaTexto != null)
            {
                bool temLegenda = temImagens && abertoAgora.legendas != null && indiceImagem < abertoAgora.legendas.Length;
                legendaTexto.text = temLegenda ? abertoAgora.legendas[indiceImagem] : "";
            }
            if (botaoImagemSeguinte != null)
                botaoImagemSeguinte.gameObject.SetActive(temImagens && abertoAgora.imagens.Length > 1);
        }

        // Atualiza o texto "POIs visitados: X / N".
        void AtualizarProgresso()
        {
            if (progressoTexto != null) progressoTexto.text = string.Format(Textos.Obter("poi.progresso"), visitados.Count, totalPois);
        }
    }
}
