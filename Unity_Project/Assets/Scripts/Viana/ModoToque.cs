// ============================================================================
// ModoToque.cs
// Diz se o jogo está a ser usado com o DEDO (telemóvel/tablet) ou com rato.
// Os controlos de toque (joystick, arrastar para olhar, botões Saltar/Usar)
// só existem quando ModoToque.Ativo é verdadeiro. No PC e na Web com rato, nada muda.
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;  // Touchscreen, Mouse

namespace Viana
{
    public static class ModoToque
    {
        // Para testes no Editor: obriga a usar os controlos de toque (não fica gravado).
        public static bool Forcar;

        // Verdadeiro em telemóveis/tablets (também no Device Simulator do Editor)
        // e em ecrãs táteis sem rato ligado.
        public static bool Ativo
        {
            get
            {
                if (Forcar) return true;
                // UnityEngine.Device.Application é igual a Application numa build,
                // mas no Device Simulator devolve os valores do telemóvel simulado.
                if (UnityEngine.Device.Application.isMobilePlatform) return true;
                return Touchscreen.current != null && Mouse.current == null;
            }
        }

        // No Editor as variáveis static podem passar de um Play para o outro: limpa no início.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpar()
        {
            Forcar = false;
        }
    }
}
