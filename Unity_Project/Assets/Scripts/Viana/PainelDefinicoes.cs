// ============================================================================
// PainelDefinicoes.cs
// O painel de DEFINIÇÕES (E10): idioma, qualidade gráfica, volume, sensibilidade da câmara
// e contador de FPS.
// Põe-se no objeto raiz do painel. Este script faz a ponte entre os botões/sliders
// do painel e a classe Definicoes (que guarda os valores no dispositivo).
//
// Os botões e os sliders chamam as funções públicas daqui (ver OnClick / On Value Changed
// de cada um no Inspector). O painel é reutilizado no menu de pausa (E11).
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;  // Keyboard: para fechar o painel com o Esc
using UnityEngine.UI;           // Button, Slider, Image

namespace Viana
{
    public class PainelDefinicoes : MonoBehaviour
    {
        [Header("Idioma")]
        public Button botaoPortugues;
        public Button botaoIngles;

        [Header("Qualidade grafica (um botao por nivel, pela ordem: 0 = Mobile, 1 = PC)")]
        public Button[] botoesQualidade;

        [Header("Volume e sensibilidade")]
        public Slider sliderVolume;
        public Slider sliderSensibilidade;

        [Header("Contador de FPS")]
        public Button botaoFPSLigado;
        public Button botaoFPSDesligado;

        [Header("Cores dos botoes de escolha")]
        public Color corAtiva = new Color(0.10f, 0.50f, 0.90f, 1f);    // o botão escolhido
        public Color corInativa = new Color(0.25f, 0.25f, 0.25f, 1f);  // os restantes

        // OnEnable corre sempre que o painel aparece: lê os valores guardados e atualiza os controlos.
        void OnEnable()
        {
            // SetValueWithoutNotify muda o slider SEM chamar o evento "ao mudar"
            // (senão guardava logo um valor que o jogador ainda não escolheu).
            if (sliderVolume != null) sliderVolume.SetValueWithoutNotify(Definicoes.Volume);
            if (sliderSensibilidade != null) sliderSensibilidade.SetValueWithoutNotify(Definicoes.Sensibilidade);
            Destacar();
            Definicoes.AoMudar += Destacar;  // volta a destacar sempre que uma definição muda
        }

        void OnDisable()
        {
            Definicoes.AoMudar -= Destacar;
        }

        // O Esc fecha o painel.
        void Update()
        {
            Keyboard teclado = Keyboard.current;
            if (teclado != null && teclado.escapeKey.wasPressedThisFrame) Fechar();
        }

        // ---------- Ligar ao OnClick / On Value Changed dos controlos ----------

        // Botões PT e EN: "pt" ou "en".
        public void EscolherIdioma(string codigo)
        {
            Definicoes.Idioma = codigo;
        }

        // Botões de qualidade: o número do nível (0 = Mobile, 1 = PC).
        public void EscolherQualidade(int nivel)
        {
            Definicoes.Qualidade = nivel;
        }

        // Slider do volume (0 a 1).
        public void AoMudarVolume(float valor)
        {
            Definicoes.Volume = valor;
        }

        // Slider da sensibilidade do rato.
        public void AoMudarSensibilidade(float valor)
        {
            Definicoes.Sensibilidade = valor;
        }

        // Botões Ligado / Desligado do contador de FPS.
        public void EscolherFPS(bool ligado)
        {
            Definicoes.MostrarFPS = ligado;
        }

        // Botão "Fechar".
        public void Fechar()
        {
            gameObject.SetActive(false);
        }

        // ---------- Auxiliares ----------

        // Pinta de azul o idioma e a qualidade escolhidos, e de cinzento os outros.
        void Destacar()
        {
            bool ingles = Definicoes.Idioma == "en";
            Pintar(botaoPortugues, !ingles);
            Pintar(botaoIngles, ingles);

            bool fps = Definicoes.MostrarFPS;
            Pintar(botaoFPSLigado, fps);
            Pintar(botaoFPSDesligado, !fps);

            if (botoesQualidade != null)
                for (int i = 0; i < botoesQualidade.Length; i++)
                    Pintar(botoesQualidade[i], i == Definicoes.Qualidade);
        }

        static void Pintar(Button botao, bool ativo)
        {
            if (botao == null) return;
            Image imagem = botao.GetComponent<Image>();
            // Usa as cores do próprio painel, definidas aqui em cima.
            PainelDefinicoes painel = botao.GetComponentInParent<PainelDefinicoes>();
            if (imagem != null && painel != null) imagem.color = ativo ? painel.corAtiva : painel.corInativa;
        }
    }
}
