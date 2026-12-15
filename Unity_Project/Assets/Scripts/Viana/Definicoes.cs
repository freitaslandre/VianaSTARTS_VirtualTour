// ============================================================================
// Definicoes.cs
// Guarda as DEFINIÇÕES do jogador no dispositivo (regra RN08): idioma, volume,
// qualidade gráfica, sensibilidade do rato/toque, contador de FPS e se já viu o tutorial.
//
// É uma classe "static": não está em nenhum objeto da cena, qualquer script
// pode usá-la escrevendo Definicoes.Idioma, Definicoes.Volume, etc.
// Os valores ficam gravados com PlayerPrefs, por isso sobrevivem a fechar o jogo.
// ============================================================================

using System;
using UnityEngine;

namespace Viana
{
    public static class Definicoes
    {
        // Os nomes com que cada valor é guardado no PlayerPrefs ("chaves").
        const string ChaveIdioma = "viana_idioma";
        const string ChaveVolume = "viana_volume";
        const string ChaveQualidade = "viana_qualidade";
        const string ChaveSensibilidade = "viana_sensibilidade";
        const string ChaveTutorialVisto = "viana_tutorial_visto";
        const string ChaveMostrarFPS = "viana_mostrar_fps";

        // Um "event" é um aviso: quem quiser saber quando algo muda inscreve-se com "+=".
        // Os textos usam isto para se traduzirem logo que o idioma muda.
        public static event Action AoMudar;

        // Verdadeiro se o jogador já escolheu um idioma (senão vale o do ConfigSupabase).
        public static bool TemIdiomaGuardado { get { return PlayerPrefs.HasKey(ChaveIdioma); } }

        // Idioma: "pt" (omissão) ou "en".
        public static string Idioma
        {
            get { return PlayerPrefs.GetString(ChaveIdioma, "pt"); }
            set
            {
                PlayerPrefs.SetString(ChaveIdioma, value == "en" ? "en" : "pt");
                PlayerPrefs.Save();
                Avisar();
            }
        }

        // Volume geral, de 0 (mudo) a 1 (máximo).
        public static float Volume
        {
            get { return PlayerPrefs.GetFloat(ChaveVolume, 1f); }
            set
            {
                PlayerPrefs.SetFloat(ChaveVolume, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                AudioListener.volume = Mathf.Clamp01(value);  // aplica logo
                Avisar();
            }
        }

        // Qualidade gráfica: número do nível em Edit > Project Settings > Quality (0 = Mobile, 1 = PC).
        public static int Qualidade
        {
            get
            {
                // Por omissão: Mobile no telemóvel, PC no computador.
                int omissao = Application.isMobilePlatform ? 0 : 1;
                int valor = PlayerPrefs.GetInt(ChaveQualidade, omissao);
                return Mathf.Clamp(valor, 0, QualitySettings.names.Length - 1);
            }
            set
            {
                int v = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                PlayerPrefs.SetInt(ChaveQualidade, v);
                PlayerPrefs.Save();
                QualitySettings.SetQualityLevel(v, true);  // aplica logo
                Avisar();
            }
        }

        // Sensibilidade da câmara (graus por píxel). Usada ao arrastar o dedo (JogadorSimples, Setas,
        // Visita Guiada) e ao olhar com o rato nas Setas e na Visita Guiada.
        public static float Sensibilidade
        {
            get { return PlayerPrefs.GetFloat(ChaveSensibilidade, 0.1f); }
            set
            {
                PlayerPrefs.SetFloat(ChaveSensibilidade, Mathf.Clamp(value, 0.02f, 0.4f));
                PlayerPrefs.Save();
                Avisar();
            }
        }

        // Mostrar o contador de FPS (média e mínimo)? Desligado por omissão. Serve para as medições do relatório.
        public static bool MostrarFPS
        {
            get { return PlayerPrefs.GetInt(ChaveMostrarFPS, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(ChaveMostrarFPS, value ? 1 : 0);
                PlayerPrefs.Save();
                Avisar();
            }
        }

        // Já viu o tutorial de controlos? (E02: só aparece na primeira utilização)
        public static bool TutorialVisto
        {
            get { return PlayerPrefs.GetInt(ChaveTutorialVisto, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(ChaveTutorialVisto, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // Aplica o volume e a qualidade guardados. Chama-se no arranque de cada cena.
        public static void AplicarGuardadas()
        {
            AudioListener.volume = Volume;
            QualitySettings.SetQualityLevel(Qualidade, true);
            // No Android/iOS o Unity limita a 30 FPS por omissão: pede 60 para a câmara rodar com suavidade.
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
        }

        // Avisa quem está inscrito em AoMudar (só chama se houver alguém inscrito).
        static void Avisar()
        {
            if (AoMudar != null) AoMudar();
        }
    }
}