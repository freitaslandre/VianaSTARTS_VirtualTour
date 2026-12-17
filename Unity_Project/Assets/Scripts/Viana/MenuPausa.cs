// ============================================================================
// MenuPausa.cs
// O MENU DE PAUSA (E11) dentro do jogo: Continuar, os três modos de jogo,
// Definições e Menu inicial. Permite mudar de modo sem sair da cena.
//
// Como se liga ao Unity:
//   - Está no prefab Assets/Prefabs/MenuPausa.prefab (há UMA instância na SampleScene),
//     criado pelo menu Viana > Menu de Pausa > Criar prefab (ver Editor/MenuPausaCriador.cs).
//   - O prefab tem o seu próprio Canvas (ordem 20, por cima de tudo), o botão pequeno de
//     pausa no canto superior esquerdo, o fundo escuro com a janela central e uma cópia
//     do PainelDefinicoes da cena MenuInicial.
//
// Abrir e fechar:
//   - Esc ou P. Se o cartão de um POI ou a lista de POIs (L) estiverem abertos, o Esc fecha
//     primeiro essa janela (são esses scripts que o tratam); só depois abre a pausa.
//     Com as Definições abertas, o Esc fecha as Definições e volta à pausa.
//   - O botão de pausa no canto (necessário no telemóvel).
//   - No WebGL o browser gasta o primeiro Esc a libertar o rato. Por isso: se o cursor deixar
//     de estar preso sem ter sido o jogo a soltá-lo, a pausa abre sozinha.
//
// Com o menu aberto o jogo pára (Time.timeScale = 0) e os outros scripts não reagem
// (consultam MenuPausa.Bloqueia).
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;      // Keyboard (o projeto só usa o novo Input System)
using UnityEngine.SceneManagement;  // SceneManager: voltar ao menu inicial
using UnityEngine.UI;               // Button, Image

namespace Viana
{
    // Ordem -40: depois do POIManager (-50) e do ListaPOIs (-45), que tratam primeiro o seu Esc,
    // e antes da NavegacaoSetas (-30), do JogadorSimples e do PainelDefinicoes (0), que assim
    // já sabem, no mesmo frame, que a pausa abriu.
    [DefaultExecutionOrder(-40)]
    public class MenuPausa : MonoBehaviour
    {
        public static MenuPausa Instance { get; private set; }

        // Verdadeiro com o menu aberto e no frame em que fechou (a tecla ou o clique que o fechou
        // não deve servir para mais nada). Os outros scripts não fazem nada enquanto isto for verdade.
        public static bool Bloqueia
        {
            get { return Instance != null && (Instance.aberto || Instance.frameFecho == Time.frameCount); }
        }

        // ---------------- Campos do Inspector ----------------

        [Header("Ligacoes")]
        [Tooltip("Fundo escuro que tapa o ecrã (contém a janela e as definições)")]
        public GameObject fundo;
        [Tooltip("Janela central com os botões")]
        public GameObject janela;
        [Tooltip("Botão pequeno de pausa (canto superior esquerdo)")]
        public GameObject botaoPausa;
        public Button botaoLivre;
        public Button botaoSetas;
        public Button botaoGuiada;
        [Tooltip("Painel de definições (cópia do da cena MenuInicial)")]
        public PainelDefinicoes definicoes;

        [Header("Cena do menu inicial")]
        public string cenaMenu = "MenuInicial";

        [Header("Cores dos botoes de modo")]
        public Color corModoAtual = new Color(0.08f, 0.30f, 0.55f, 1f);  // azul escuro (diferente do azul do Continuar)
        public Color corModo = new Color(0.25f, 0.25f, 0.25f, 1f);

        // ---------------- Estado ----------------

        bool aberto;
        int frameFecho = -1;
        bool definicoesAbertas;   // as Definições estavam abertas no frame anterior
        bool estavaPreso;         // o cursor estava preso no frame anterior (deteção do Esc do browser)
        float ignorarPerdaAte;    // durante uns instantes depois de fechar, a perda do cursor não abre a pausa

        public bool Aberto { get { return aberto; } }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (fundo != null) fundo.SetActive(false);
            if (definicoes != null) definicoes.gameObject.SetActive(false);
        }

        // Se este objeto desaparecer com o menu aberto (ex.: troca de cena), o jogo não fica parado.
        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            if (aberto) Time.timeScale = 1f;
        }

        void Update()
        {
            Keyboard teclado = Keyboard.current;
            bool tecla = teclado != null && (teclado.escapeKey.wasPressedThisFrame || teclado.pKey.wasPressedThisFrame);
            bool janelaDoJogo = JanelaDoJogoAberta();

            if (botaoPausa != null) botaoPausa.SetActive(!aberto && !janelaDoJogo);

            if (aberto)
            {
                // As Definições tratam o seu próprio Esc (o PainelDefinicoes corre depois deste script).
                bool defs = definicoes != null && definicoes.gameObject.activeSelf;
                if (defs) { definicoesAbertas = true; return; }
                if (definicoesAbertas)
                {
                    // As Definições acabaram de fechar: volta a mostrar a janela da pausa.
                    definicoesAbertas = false;
                    if (janela != null) janela.SetActive(true);
                    return;
                }
                if (tecla) Continuar();
                return;
            }

            bool preso = Cursor.lockState == CursorLockMode.Locked;

            // Cartão de POI ou lista abertos (ou fechados neste frame): o Esc é deles.
            if (janelaDoJogo) { estavaPreso = preso; return; }

            if (tecla) { Abrir(); return; }

            // O cursor deixou de estar preso sem nenhuma janela do jogo o ter pedido (ex.: Esc no browser).
            // Trocas de modo soltam e voltam a prender o cursor no mesmo frame, por isso não contam.
            if (estavaPreso && !preso && ModoUsaCursor() && !ModoToque.Ativo && Time.unscaledTime >= ignorarPerdaAte)
            {
                Debug.Log("[Pausa] O cursor foi libertado fora do jogo: abre a pausa.");
                Abrir();
                return;
            }
            estavaPreso = preso;
        }

        // ---------------- Abrir e fechar ----------------

        public void Abrir()
        {
            if (aberto || fundo == null) return;
            aberto = true;
            definicoesAbertas = false;

            fundo.SetActive(true);
            if (botaoPausa != null) botaoPausa.SetActive(false);
            if (janela != null) janela.SetActive(true);
            if (definicoes != null) definicoes.gameObject.SetActive(false);
            AtualizarBotoesModo();

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            estavaPreso = false;
        }

        // Fecha o menu e repõe o tempo. "prenderCursor": volta a prender o cursor se o modo o usar.
        void Fechar(bool prenderCursor)
        {
            if (!aberto) return;
            aberto = false;
            definicoesAbertas = false;
            frameFecho = Time.frameCount;

            if (definicoes != null) definicoes.gameObject.SetActive(false);
            if (fundo != null) fundo.SetActive(false);
            Time.timeScale = 1f;

            bool prender = prenderCursor && ModoUsaCursor() && !ModoToque.Ativo;
            Cursor.lockState = prender ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !prender;
            if (prender) FiltroRato.IgnorarProximosFrames();  // o 1.º movimento depois de prender pode ser um pico
            estavaPreso = prender;
            ignorarPerdaAte = Time.unscaledTime + 0.5f;
        }

        // ---------------- Ligar ao OnClick dos botões ----------------

        // Botão "Continuar" (e Esc / P com o menu aberto).
        public void Continuar()
        {
            // No WebGL, o browser só prende o rato a seguir a um clique: se se fechou com o teclado,
            // o cursor fica livre e o próximo clique no cenário prende-o (como sempre).
            bool teclado = Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame);
            bool webgl = Application.platform == RuntimePlatform.WebGLPlayer;
            Fechar(!(webgl && teclado));
        }

        public void IrExploracaoLivre() { TrocarModo(ModoJogo.ExploracaoLivre); }
        public void IrNavegacaoSetas() { TrocarModo(ModoJogo.NavegacaoSetas); }
        public void IrVisitaGuiada() { TrocarModo(ModoJogo.VisitaGuiada); }

        // Botão "Definições": esconde a janela da pausa e mostra o painel. Ao fechar o painel, a janela volta.
        public void AbrirDefinicoes()
        {
            if (definicoes == null) return;
            if (janela != null) janela.SetActive(false);
            definicoes.gameObject.SetActive(true);
            definicoesAbertas = true;
        }

        // Botão "Menu inicial".
        public void MenuInicial()
        {
            Time.timeScale = 1f;  // antes de mudar de cena, para o jogo não ficar parado
            aberto = false;
            if (!Application.CanStreamedLevelBeLoaded(cenaMenu))
            {
                Debug.LogError("[Pausa] A cena \"" + cenaMenu + "\" não está na lista de cenas da build.", this);
                return;
            }
            SceneManager.LoadScene(cenaMenu);
        }

        // ---------------- Auxiliares ----------------

        // Troca de modo sem recarregar a cena (o ModoJogoManager liga e desliga os scripts certos:
        // ao sair da Visita Guiada termina-a e esconde a barra; ao entrar nas Setas, o jogador vai
        // para o ponto de navegação mais próximo). Depois fecha o menu e repõe o tempo.
        void TrocarModo(ModoJogo modo)
        {
            ModoJogoManager modos = ModoJogoManager.Instance;
            if (modos == null) { Debug.LogWarning("[Pausa] Não há ModoJogoManager na cena."); return; }
            if (modos.ModoAtual != modo) modos.MudarModo(modo);
            Fechar(true);
        }

        // O modo atual prende o cursor? (Exploração Livre e Setas sim; Visita Guiada não.)
        static bool ModoUsaCursor()
        {
            ModoJogoManager modos = ModoJogoManager.Instance;
            return modos == null || modos.ModoAtual != ModoJogo.VisitaGuiada;
        }

        // Há um cartão/painel de POI ou a lista de POIs abertos (ou fechados neste frame)?
        static bool JanelaDoJogoAberta()
        {
            POIManager pois = POIManager.Instance;
            return pois != null && (pois.JanelaAberta || pois.FechouNesteFrame);
        }

        // O botão do modo atual fica azul e desligado; os outros cinzentos.
        void AtualizarBotoesModo()
        {
            ModoJogo atual = ModoJogoManager.Instance != null ? ModoJogoManager.Instance.ModoAtual : ModoJogo.ExploracaoLivre;
            Pintar(botaoLivre, atual == ModoJogo.ExploracaoLivre);
            Pintar(botaoSetas, atual == ModoJogo.NavegacaoSetas);
            Pintar(botaoGuiada, atual == ModoJogo.VisitaGuiada);
        }

        void Pintar(Button botao, bool atual)
        {
            if (botao == null) return;
            botao.interactable = !atual;
            Image img = botao.GetComponent<Image>();
            if (img != null) img.color = atual ? corModoAtual : corModo;
        }
    }
}
