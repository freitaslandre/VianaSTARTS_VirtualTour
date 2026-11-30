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
