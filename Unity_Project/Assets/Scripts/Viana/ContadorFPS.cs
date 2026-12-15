// ============================================================================
// ContadorFPS.cs
// Pequeno CONTADOR DE FPS para as medições do relatório. Mostra a média e o
// mínimo dos últimos segundos, por baixo do minimapa (canto superior direito).
//
// Como se liga ao Unity: não precisa de nada na cena. Cria-se sozinho no arranque
// (RuntimeInitializeOnLoadMethod) e passa de cena em cena (DontDestroyOnLoad).
// Liga-se e desliga-se nas Definições (Definicoes.MostrarFPS, desligado por omissão).
// Funciona em todas as plataformas (PC, Web e Android).
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Viana
{
    public class ContadorFPS : MonoBehaviour
    {
        [Tooltip("Segundos usados para calcular a média e o mínimo")]
        public float janela = 3f;
        [Tooltip("Quantas vezes por segundo o texto é atualizado")]
        public float atualizacoesPorSegundo = 4f;

        // Duração de cada frame recente (segundos), do mais antigo ao mais recente.
        readonly Queue<float> duracoes = new Queue<float>();
        float soma;
        float proximaAtualizacao;

        GameObject raiz;
        TextMeshProUGUI texto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            GameObject obj = new GameObject("ContadorFPS");
            DontDestroyOnLoad(obj);
            obj.AddComponent<ContadorFPS>();
        }

        void Awake()
        {
            Construir();
            Definicoes.AoMudar += AoMudarDefinicoes;
            AoMudarDefinicoes();
        }

        void OnDestroy()
        {
            Definicoes.AoMudar -= AoMudarDefinicoes;
        }

        void AoMudarDefinicoes()
        {
            bool mostrar = Definicoes.MostrarFPS;
            if (raiz.activeSelf == mostrar) return;
            raiz.SetActive(mostrar);
            duracoes.Clear();  // recomeça a contagem ao ligar
            soma = 0f;
        }

        void Update()
        {
            if (!raiz.activeSelf) return;

            // unscaledDeltaTime: conta o tempo real, mesmo com o jogo em pausa (timeScale = 0).
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            duracoes.Enqueue(dt);
            soma += dt;
            while (soma > janela && duracoes.Count > 1) soma -= duracoes.Dequeue();

            if (Time.unscaledTime < proximaAtualizacao) return;
            proximaAtualizacao = Time.unscaledTime + 1f / atualizacoesPorSegundo;

            // Média = frames / tempo. Mínimo = o frame mais lento da janela.
            float maior = 0f;
            foreach (float d in duracoes) if (d > maior) maior = d;
            int media = Mathf.RoundToInt(duracoes.Count / soma);
            int minimo = Mathf.RoundToInt(1f / maior);
            texto.text = string.Format(Textos.Obter("fps.texto"), media, minimo);
        }

        // Canvas próprio, com ordem -5: abaixo do Canvas principal (0), por isso o cartão do POI
        // fica sempre por cima. Fica por baixo do minimapa (272 px + margem de 24 px).
        void Construir()
        {
            raiz = new GameObject("CanvasFPS", typeof(RectTransform));
            raiz.SetActive(false);
            raiz.transform.SetParent(transform, false);
            Canvas canvas = raiz.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5;
            CanvasScaler escala = raiz.AddComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.matchWidthOrHeight = 0.5f;

            GameObject caixa = new GameObject("Caixa", typeof(RectTransform));
            caixa.transform.SetParent(raiz.transform, false);
            RectTransform rc = (RectTransform)caixa.transform;
            rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(1f, 1f);
            rc.anchoredPosition = new Vector2(-24f, -24f - 272f - 10f);
            rc.sizeDelta = new Vector2(272f, 40f);
            Image fundo = caixa.AddComponent<Image>();
            fundo.color = new Color(0f, 0f, 0f, 0.5f);
            fundo.raycastTarget = false;  // não bloqueia toques
            caixa.AddComponent<AreaSegura>();

            GameObject objTexto = new GameObject("Texto", typeof(RectTransform));
            objTexto.transform.SetParent(caixa.transform, false);
            RectTransform rt = (RectTransform)objTexto.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 0f);
            rt.offsetMax = new Vector2(-10f, 0f);
            texto = objTexto.AddComponent<TextMeshProUGUI>();
            texto.fontSize = 24f;
            texto.alignment = TextAlignmentOptions.Center;
            texto.color = Color.white;
            texto.raycastTarget = false;
            texto.text = "FPS --";
        }
    }
}
