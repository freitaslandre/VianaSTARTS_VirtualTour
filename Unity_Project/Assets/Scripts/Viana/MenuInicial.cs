// ============================================================================
// MenuInicial.cs
// O script do ecrã do menu inicial (E01). Põe-se num objeto vazio da cena MenuInicial.
// Os botões chamam as funções públicas daqui (ver OnClick de cada botão no Inspector).
// ============================================================================

using UnityEngine;
using UnityEngine.SceneManagement;  // SceneManager: serve para trocar de cena

namespace Viana
{
    public class MenuInicial : MonoBehaviour
    {
        [Tooltip("Nome da cena do jogo (tem de estar no Build Settings)")]
        public string cenaDoJogo = "SampleScene";

        // Start corre uma vez, quando a cena arranca.
        void Start()
        {
            Time.timeScale = 1f;                     // garante que o tempo corre (por exemplo, ao voltar da pausa)
            Cursor.lockState = CursorLockMode.None;  // cursor livre, para se poder clicar nos botões
            Cursor.visible = true;
            Definicoes.AplicarGuardadas();           // aplica o volume e a qualidade guardados
        }

        // Botão "Exploração Livre": carrega a cena do jogo.
        public void IniciarExploracaoLivre()
        {
            CarregarJogo(ModoJogo.ExploracaoLivre);
        }

        // Botão "Navegação por Setas": carrega a cena do jogo no modo de setas (ver NavegacaoSetas).
        public void IniciarNavegacaoSetas()
        {
            CarregarJogo(ModoJogo.NavegacaoSetas);
        }

        // Botão "Visita Guiada": carrega a cena do jogo no modo de visita guiada (ver VisitaGuiada).
        public void IniciarVisitaGuiada()
        {
            CarregarJogo(ModoJogo.VisitaGuiada);
        }

        // Guarda o modo escolhido e carrega a cena do jogo.
        // Se a cena não estiver na lista de cenas da build, avisa na Consola em vez de falhar em silêncio.
        void CarregarJogo(ModoJogo modo)
        {
            if (!Application.CanStreamedLevelBeLoaded(cenaDoJogo))
            {
                Debug.LogError("[Menu] A cena \"" + cenaDoJogo + "\" não está na lista de cenas da build " +
                               "(File > Build Profiles > Scene List). Junta-a, a seguir à MenuInicial.", this);
                return;
            }
            ModoJogoManager.ModoEscolhido = modo;
            SceneManager.LoadScene(cenaDoJogo);
        }

        // Botão "Sair".
        public void Sair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;  // no Editor, pára o Play
#else
            Application.Quit();                               // numa build, fecha a aplicação
#endif
        }
    }
}
