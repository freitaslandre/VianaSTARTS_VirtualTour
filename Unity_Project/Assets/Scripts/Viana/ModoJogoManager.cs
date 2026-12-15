// ============================================================================
// ModoJogoManager.cs
// Decide em que MODO DE JOGO se está na cena do jogo:
//   - Exploração Livre : andar à vontade com W A S D (JogadorSimples). É o modo de sempre.
//   - Navegação por Setas : saltar entre pontos com setas no chão (NavegacaoSetas).
//   - Visita Guiada : a câmara anda sozinha entre paragens nos POIs (VisitaGuiada).
//
// Como se liga ao Unity:
//   - Está no prefab Assets/Prefabs/ModoJogo.prefab (há UMA instância na SampleScene),
//     junto com os scripts NavegacaoSetas e VisitaGuiada (que começam desligados).
//   - O menu inicial escolhe o modo (ModoJogoManager.ModoEscolhido) antes de carregar a cena.
//     Se se der Play diretamente na SampleScene, usa-se o "modo por omissão" do Inspector.
//   - Tecla F2: alterna entre Exploração Livre e Navegação por Setas (para testar).
//   - Tecla F3: inicia (ou recomeça) a Visita Guiada (para testar).
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.InputSystem;  // Keyboard, Key (o projeto só usa o novo Input System)

namespace Viana
{
    // Os modos de jogo possíveis.
    public enum ModoJogo
    {
        ExploracaoLivre,
        NavegacaoSetas,
        VisitaGuiada,
    }

    // Ordem -60: corre antes do POIManager (-50), para o modo já estar certo quando os outros leem.
    [DefaultExecutionOrder(-60)]
    public class ModoJogoManager : MonoBehaviour
    {
        // Permite a qualquer script chamar ModoJogoManager.Instance (só há um por cena).
        public static ModoJogoManager Instance { get; private set; }

        // ---------------- Escolha feita no menu (passa de uma cena para a outra) ----------------

        const string ChaveModo = "viana_modo";  // último modo escolhido, guardado no PlayerPrefs

        // Variáveis "static" não se perdem ao trocar de cena: o menu escreve aqui e a SampleScene lê.
        static bool escolhidoNoMenu;
        static ModoJogo modoEscolhido;

        // O modo escolhido no menu. Ao escrever, também fica guardado no dispositivo (último modo usado).
        public static ModoJogo ModoEscolhido
        {
            get { return escolhidoNoMenu ? modoEscolhido : UltimoModo; }
            set
            {
                modoEscolhido = value;
                escolhidoNoMenu = true;
                PlayerPrefs.SetInt(ChaveModo, (int)value);
                PlayerPrefs.Save();
            }
        }

        // O último modo escolhido no menu (mesmo noutra sessão). Pode servir para o menu o realçar.
        public static ModoJogo UltimoModo { get { return (ModoJogo)PlayerPrefs.GetInt(ChaveModo, 0); } }

        // No Editor, as variáveis static podem sobreviver de um Play para o outro.
        // Isto limpa a escolha no início de cada Play (assim, dar Play na SampleScene usa sempre o modo por omissão).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void LimparEscolha()
        {
            escolhidoNoMenu = false;
        }

        // ---------------- Campos do Inspector ----------------

        [Tooltip("Modo usado quando se dá Play diretamente nesta cena (sem passar pelo menu)")]
        public ModoJogo modoPorOmissao = ModoJogo.ExploracaoLivre;

        [Tooltip("Tecla que alterna entre Exploração Livre e Navegação por Setas")]
        public Key teclaAlternar = Key.F2;

        [Tooltip("Tecla que inicia (ou recomeça) a Visita Guiada")]
        public Key teclaVisita = Key.F3;

        [Header("Ligacoes (vazio = procura na cena)")]
        public JogadorSimples jogador;
        public NavegacaoSetas navegacaoSetas;
        public VisitaGuiada visitaGuiada;

        // ---------------- Estado ----------------

        // O modo em que se está agora.
        public ModoJogo ModoAtual { get; private set; }

        // Aviso para quem quiser saber quando o modo muda (ex.: interface, Visita Guiada).
        public event Action<ModoJogo> AoMudarModo;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (jogador == null) jogador = FindFirstObjectByType<JogadorSimples>();
            if (navegacaoSetas == null) navegacaoSetas = GetComponent<NavegacaoSetas>();
            if (navegacaoSetas != null) navegacaoSetas.enabled = false;  // só se liga no modo de setas
            if (visitaGuiada == null) visitaGuiada = GetComponent<VisitaGuiada>();
            if (visitaGuiada != null) visitaGuiada.enabled = false;      // só se liga na Visita Guiada
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Start: aplica o modo escolhido no menu (ou o de omissão).
        void Start()
        {
            MudarModo(escolhidoNoMenu ? modoEscolhido : modoPorOmissao);
        }

        void Update()
        {
            Keyboard teclado = Keyboard.current;
            if (teclado == null) return;
            bool alternar = teclado[teclaAlternar].wasPressedThisFrame;
            bool visita = teclado[teclaVisita].wasPressedThisFrame;
            if (!alternar && !visita) return;

            // Com um cartão ou painel de POI aberto, ou com o menu de pausa, não se muda de modo pelas teclas.
            if (POIManager.Instance != null && POIManager.Instance.JanelaAberta) return;
            if (MenuPausa.Bloqueia) return;

            if (visita) MudarModo(ModoJogo.VisitaGuiada);
            else MudarModo(ModoAtual == ModoJogo.NavegacaoSetas ? ModoJogo.ExploracaoLivre : ModoJogo.NavegacaoSetas);
        }

        // Muda de modo: liga o script de controlo certo e desliga os outros.
        // Pedir a Visita Guiada estando já nela recomeça-a do início.
        public void MudarModo(ModoJogo modo)
        {
            if (modo == ModoJogo.VisitaGuiada && visitaGuiada == null)
            {
                Debug.LogWarning("[Modo] Falta o script VisitaGuiada no ModoJogo: fica a Exploração Livre.");
                modo = ModoJogo.ExploracaoLivre;
            }

            ModoAtual = modo;
            bool setas = modo == ModoJogo.NavegacaoSetas && navegacaoSetas != null;
            bool guiada = modo == ModoJogo.VisitaGuiada;

            // A ordem importa: primeiro desliga-se o modo que sai (devolve o cursor, a câmara...),
            // depois liga-se o que entra (prende ou liberta o cursor, conforme o modo).
            if (jogador != null && (setas || guiada)) jogador.enabled = false;
            if (navegacaoSetas != null && !setas) navegacaoSetas.enabled = false;
            if (visitaGuiada != null && (!guiada || visitaGuiada.enabled)) visitaGuiada.enabled = false;  // desligar e voltar a ligar = recomeçar

            if (setas) navegacaoSetas.enabled = true;
            else if (guiada) visitaGuiada.enabled = true;
            else if (jogador != null) jogador.enabled = true;

            Debug.Log("[Modo] " + modo);
            if (AoMudarModo != null) AoMudarModo(modo);
        }
    }
}
