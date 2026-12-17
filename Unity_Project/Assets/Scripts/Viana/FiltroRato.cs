// ============================================================================
// FiltroRato.cs
// Lê o movimento do rato (em píxeis por frame) já "limpo" de picos.
//
// Porquê: no WebGL, com o ponteiro bloqueado (Pointer Lock), o Chrome e o Edge
// enviam às vezes um movimento absurdo num só frame (centenas ou milhares de
// píxeis), sobretudo logo a seguir a bloquear o cursor. A câmara dava um salto.
//
// O que faz:
//   1. Ignora os primeiros frames depois de o cursor ser bloqueado (ao entrar no
//      jogo, ao sair da pausa, ao fechar o cartão de um POI) ou depois de o filtro
//      ter estado parado (não foi lido no frame anterior).
//   2. Ignora um frame com um movimento absurdo (acima de um limite fixo) e limita
//      um movimento muito maior do que a média dos últimos frames.
//
// O movimento NÃO é multiplicado por Time.deltaTime: o rato já dá a distância
// percorrida neste frame, por isso rodar "graus por píxel" é igual a qualquer FPS.
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;

namespace Viana
{
    public static class FiltroRato
    {
        // Um movimento maior do que isto num só frame (a 60 FPS) é um pico: ignora-se (píxeis).
        const float LimiteAbsoluto = 500f;
        // Abaixo disto aceita-se sempre (movimentos normais, mesmo rápidos).
        const float LimiteSempreAceite = 120f;
        // Acima de FatorPico x a média recente, o movimento é limitado a esse valor.
        const float FatorPico = 8f;
        // Quantos frames se ignoram depois de bloquear o cursor.
        const int FramesIgnorarAoBloquear = 2;

        static int ultimoFrameLido = -10;   // último frame em que se leu o rato
        static int ignorarAteFrame = -1;    // ignora o movimento até este frame (inclusive)
        static float media = 20f;           // média móvel do tamanho do movimento (píxeis/frame)
        static Vector2 deltaDoFrame;        // resultado do frame atual (vários scripts podem ler)
        static int frameDoDelta = -1;

        // Chama-se quando o cursor é bloqueado: os próximos frames não contam.
        public static void IgnorarProximosFrames()
        {
            ignorarAteFrame = Time.frameCount + FramesIgnorarAoBloquear;
        }

        // Movimento do rato neste frame, em píxeis, sem picos. Zero se for para ignorar.
        public static Vector2 Delta(Mouse rato)
        {
            if (rato == null) return Vector2.zero;
            int frame = Time.frameCount;
            if (frame == frameDoDelta) return deltaDoFrame;  // já calculado neste frame

            Vector2 d = rato.delta.ReadValue();

            // Não se leu no frame anterior (cursor livre, pausa, POI aberto): recomeça a contar.
            if (frame - ultimoFrameLido > 1) ignorarAteFrame = Mathf.Max(ignorarAteFrame, frame + FramesIgnorarAoBloquear - 1);
            ultimoFrameLido = frame;

            // Um frame lento (ex.: 20 FPS) junta mais movimento: o limite absoluto cresce com a duração do frame.
            float escalaFrame = Mathf.Max(1f, Time.unscaledDeltaTime * 60f);
            float tamanho = d.magnitude;

            if (frame <= ignorarAteFrame || tamanho > LimiteAbsoluto * escalaFrame)
            {
                d = Vector2.zero;  // pico absurdo (ou logo a seguir a bloquear): ignora o frame
            }
            else
            {
                // Muito maior do que o habitual: limita em vez de ignorar, para um gesto rápido
                // e contínuo continuar a rodar (a média sobe e o limite acompanha).
                float limite = Mathf.Max(LimiteSempreAceite * escalaFrame, media * FatorPico);
                if (tamanho > limite) { d *= limite / tamanho; tamanho = limite; }
                media = Mathf.Lerp(media, Mathf.Max(tamanho, 5f), 0.1f);
            }

            deltaDoFrame = d;
            frameDoDelta = frame;
            return d;
        }
    }
}
