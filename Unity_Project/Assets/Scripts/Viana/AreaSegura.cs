// ============================================================================
// AreaSegura.cs
// Mantém um elemento da interface dentro da "safe area" do ecrã: a parte que
// não fica tapada pelo recorte da câmara nem pelos cantos arredondados do telemóvel.
//
// Como se usa: põe-se num elemento cujo pai é o Canvas (que ocupa o ecrã todo).
// O script "encolhe" as âncoras do elemento para dentro da safe area. Exemplos:
//   - Âncora no canto superior esquerdo -> passa para o canto superior esquerdo da safe area.
//   - Elemento esticado no ecrã todo     -> passa a ocupar só a safe area.
// No PC a safe area é o ecrã inteiro, por isso nada muda.
// ============================================================================

using UnityEngine;

namespace Viana
{
    [RequireComponent(typeof(RectTransform))]
    public class AreaSegura : MonoBehaviour
    {
        RectTransform rt;
        Vector2 ancoraMinOriginal;
        Vector2 ancoraMaxOriginal;
        Rect ultimaArea;
        Vector2Int ultimoEcra;

        void Awake()
        {
            rt = (RectTransform)transform;
            ancoraMinOriginal = rt.anchorMin;
            ancoraMaxOriginal = rt.anchorMax;
        }

        void OnEnable()
        {
            Aplicar();
        }

        // A safe area muda quando o telemóvel roda (ex.: horizontal para a esquerda ou para a direita).
        void Update()
        {
            if (UnityEngine.Device.Screen.safeArea != ultimaArea ||
                UnityEngine.Device.Screen.width != ultimoEcra.x || UnityEngine.Device.Screen.height != ultimoEcra.y)
                Aplicar();
        }

        void Aplicar()
        {
            // UnityEngine.Device.Screen é igual a Screen numa build; no Device Simulator usa o telemóvel simulado.
            Rect area = UnityEngine.Device.Screen.safeArea;
            int largura = UnityEngine.Device.Screen.width;
            int altura = UnityEngine.Device.Screen.height;
            ultimaArea = area;
            ultimoEcra = new Vector2Int(largura, altura);
            if (largura <= 0 || altura <= 0 || area.width <= 0f || area.height <= 0f) return;

            // Cantos da safe area em frações do ecrã (0 a 1).
            Vector2 min = new Vector2(area.xMin / largura, area.yMin / altura);
            Vector2 max = new Vector2(area.xMax / largura, area.yMax / altura);

            // Cada âncora original (0 a 1 no ecrã) passa a ser o mesmo ponto, mas dentro da safe area.
            rt.anchorMin = new Vector2(Mathf.Lerp(min.x, max.x, ancoraMinOriginal.x), Mathf.Lerp(min.y, max.y, ancoraMinOriginal.y));
            rt.anchorMax = new Vector2(Mathf.Lerp(min.x, max.x, ancoraMaxOriginal.x), Mathf.Lerp(min.y, max.y, ancoraMaxOriginal.y));
        }
    }
}
