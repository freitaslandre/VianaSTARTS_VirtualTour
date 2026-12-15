// ============================================================================
// ControlosToque.cs
// Os CONTROLOS DE TOQUE da Exploração Livre no telemóvel (RF2):
//   - Joystick virtual no canto inferior esquerdo (andar).
//   - Botões "Saltar" e "Usar" no canto inferior direito.
//   - Olhar à volta arrastando o dedo na metade direita do ecrã (tratado no JogadorSimples).
//
// Como se liga ao Unity:
//   - Está num objeto "ControlosToque" na SampleScene. A interface é criada por código
//     no Awake (não há prefab): um Canvas próprio, com ordem -5, ABAIXO do Canvas
//     principal (0). Assim nunca fica por cima do cartão do POI, da lista nem do botão
//     do elevador; o minimapa e a pausa estão noutros cantos do ecrã.
//   - O joystick é um OnScreenStick do Input System, ligado a <Gamepad>/leftStick:
//     cria um "comando virtual" e o JogadorSimples lê o stick esquerdo junto com W A S D.
//
// Quando aparecem: só com ModoToque.Ativo (no PC e na Web com rato nada muda), na
// Exploração Livre, sem a pausa aberta (MenuPausa.Bloqueia) e sem cartão/painel/lista
// de POIs abertos. Nas Setas e na Visita Guiada escondem-se (esses modos já usam toque).
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;          // EventSystem, PointerEventData, RaycastResult
using UnityEngine.InputSystem.OnScreen;  // OnScreenStick
using UnityEngine.UI;                    // Canvas, CanvasScaler, Image

namespace Viana
{
    // Ordem -35: depois da pausa (-40), que já sabe se está aberta, e antes do JogadorSimples (0).
    [DefaultExecutionOrder(-35)]
    public class ControlosToque : MonoBehaviour
    {
        public static ControlosToque Instance { get; private set; }

        [Header("Tamanhos (unidades do Canvas, referência 1920 x 1080)")]
        public float tamanhoJoystick = 280f;
        public float tamanhoBotaoSaltar = 170f;
        public float tamanhoBotaoUsar = 140f;
        [Tooltip("Distância aos cantos do ecrã (dentro da safe area)")]
        public float margem = 60f;

        [Header("Canvas")]
        [Tooltip("Ordem do Canvas: abaixo do Canvas principal (0) para não tapar o cartão do POI")]
        public int ordemCanvas = -5;

        [Header("Cores")]
        public Color corFundo = new Color(1f, 1f, 1f, 0.18f);
        public Color corManipulo = new Color(1f, 1f, 1f, 0.55f);
        public Color corBotao = new Color(0.08f, 0.30f, 0.55f, 0.75f);
        public Color corTexto = Color.white;

        // Os controlos estão a ser mostrados neste momento?
        public bool Visiveis { get; private set; }

        GameObject raiz;            // tudo o que se vê (liga e desliga)
        OnScreenStick stick;
        CanvasGroup grupoUsar;      // o botão Usar fica esbatido quando não há nada para usar
        bool saltoPedido;           // o botão Saltar foi tocado (o JogadorSimples consome)

        static Sprite circulo;      // sprite de um círculo, gerado uma vez
        static readonly List<RaycastResult> resultados = new List<RaycastResult>();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Construir();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            bool mostrar = DevemAparecer();
            if (mostrar != Visiveis) Mostrar(mostrar);
            if (!mostrar) return;

            // O botão Usar só fica "aceso" quando há alguma coisa para usar (hoje: o elevador, como a tecla E).
            if (grupoUsar != null) grupoUsar.alpha = Elevador.Disponivel != null ? 1f : 0.35f;
        }

        // ---------------- Para o JogadorSimples ----------------

        // Devolve verdadeiro UMA vez por cada toque no botão Saltar.
        public static bool ConsumirSalto()
        {
            if (Instance == null || !Instance.saltoPedido) return false;
            Instance.saltoPedido = false;
            return true;
        }

        // Há algum elemento da interface (botão, joystick, minimapa...) nesta posição do ecrã?
        // Serve para um toque num botão não rodar a câmara.
        public static bool SobreUI(Vector2 posicaoEcra)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            PointerEventData dados = new PointerEventData(es) { position = posicaoEcra };
            resultados.Clear();
            es.RaycastAll(dados, resultados);
            return resultados.Count > 0;
        }

        // ---------------- Visibilidade ----------------

        bool DevemAparecer()
        {
            if (!ModoToque.Ativo) return false;
            if (MenuPausa.Bloqueia) return false;
            POIManager pois = POIManager.Instance;
            if (pois != null && (pois.JanelaAberta || pois.FechouNesteFrame)) return false;
            ModoJogoManager modos = ModoJogoManager.Instance;
            if (modos != null && modos.ModoAtual != ModoJogo.ExploracaoLivre) return false;
            return true;
        }

        void Mostrar(bool mostrar)
        {
            // Antes de esconder, larga o joystick: senão o jogador continuava a andar
            // com o último valor e o manípulo ficava fora do sítio.
            if (!mostrar && stick != null && stick.isActiveAndEnabled && EventSystem.current != null)
                stick.OnPointerUp(new PointerEventData(EventSystem.current));

            Visiveis = mostrar;
            saltoPedido = false;
            if (raiz != null) raiz.SetActive(mostrar);
        }

        // ---------------- Construção da interface ----------------

        void Construir()
        {
            // O Canvas é filho deste objeto; começa desligado e só se liga quando for preciso.
            raiz = new GameObject("CanvasToque", typeof(RectTransform));
            raiz.SetActive(false);
            raiz.transform.SetParent(transform, false);

            Canvas canvas = raiz.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ordemCanvas;
            CanvasScaler escala = raiz.AddComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.matchWidthOrHeight = 0.5f;  // igual aos outros Canvas do jogo
            raiz.AddComponent<GraphicRaycaster>();

            // Tudo fica dentro da safe area (fora do recorte da câmara).
            RectTransform area = CriarRect("AreaSegura", raiz.transform);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            area.gameObject.AddComponent<AreaSegura>();

            ConstruirJoystick(area);

            float rSaltar = tamanhoBotaoSaltar * 0.5f;
            Vector2 posSaltar = new Vector2(-(margem + rSaltar), margem + rSaltar);
            CriarBotao("BotaoSaltar", area, tamanhoBotaoSaltar, posSaltar, "toque.saltar", PedirSalto);

            // O Usar fica em diagonal, acima e à esquerda do Saltar (alcance do polegar direito).
            float rUsar = tamanhoBotaoUsar * 0.5f;
            Vector2 posUsar = new Vector2(posSaltar.x - rSaltar - 30f - rUsar, posSaltar.y + rSaltar * 0.6f + rUsar * 0.4f);
            GameObject usar = CriarBotao("BotaoUsar", area, tamanhoBotaoUsar, posUsar, "toque.usar", Usar);
            grupoUsar = usar.AddComponent<CanvasGroup>();
        }

        void ConstruirJoystick(RectTransform area)
        {
            float r = tamanhoJoystick * 0.5f;

            // Fundo: círculo fixo no canto inferior esquerdo.
            RectTransform fundo = CriarRect("Joystick", area);
            fundo.anchorMin = fundo.anchorMax = Vector2.zero;
            fundo.pivot = new Vector2(0.5f, 0.5f);
            fundo.sizeDelta = new Vector2(tamanhoJoystick, tamanhoJoystick);
            fundo.anchoredPosition = new Vector2(margem + r, margem + r);
            Image imgFundo = fundo.gameObject.AddComponent<Image>();
            imgFundo.sprite = Circulo();
            imgFundo.color = corFundo;
            imgFundo.raycastTarget = false;  // quem recebe o toque é o manípulo (e a sua zona invisível)

            // Manípulo: o círculo pequeno que segue o dedo. Tem o OnScreenStick.
            RectTransform manipulo = CriarRect("Manipulo", fundo);
            manipulo.anchorMin = manipulo.anchorMax = manipulo.pivot = new Vector2(0.5f, 0.5f);
            manipulo.sizeDelta = Vector2.one * tamanhoJoystick * 0.45f;
            manipulo.anchoredPosition = Vector2.zero;
            Image imgManipulo = manipulo.gameObject.AddComponent<Image>();
            imgManipulo.sprite = Circulo();
            imgManipulo.color = corManipulo;

            // Zona invisível do tamanho do fundo, filha do manípulo: tocar em qualquer
            // parte do círculo grande também agarra o joystick.
            RectTransform zona = CriarRect("ZonaToque", manipulo);
            zona.anchorMin = zona.anchorMax = zona.pivot = new Vector2(0.5f, 0.5f);
            zona.sizeDelta = Vector2.one * tamanhoJoystick;
            Image imgZona = zona.gameObject.AddComponent<Image>();
            imgZona.sprite = Circulo();
            imgZona.color = new Color(1f, 1f, 1f, 0f);  // transparente, mas recebe toques

            stick = manipulo.gameObject.AddComponent<OnScreenStick>();
            stick.behaviour = OnScreenStick.Behaviour.RelativePositionWithStaticOrigin;
            stick.movementRange = r * 0.75f;
            stick.controlPath = "<Gamepad>/leftStick";  // o mesmo valor que o JogadorSimples lê
        }

        GameObject CriarBotao(string nome, RectTransform pai, float tamanho, Vector2 posicao, string chaveTexto, System.Action acao)
        {
            RectTransform rt = CriarRect(nome, pai);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);  // canto inferior direito
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(tamanho, tamanho);
            rt.anchoredPosition = posicao;
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = Circulo();
            img.color = corBotao;
            rt.gameObject.AddComponent<BotaoToque>().aoCarregar = acao;

            RectTransform rtTexto = CriarRect("Texto", rt);
            rtTexto.anchorMin = Vector2.zero;
            rtTexto.anchorMax = Vector2.one;
            rtTexto.offsetMin = rtTexto.offsetMax = Vector2.zero;
            TextMeshProUGUI texto = rtTexto.gameObject.AddComponent<TextMeshProUGUI>();
            texto.alignment = TextAlignmentOptions.Center;
            texto.fontSize = tamanho * 0.2f;
            texto.fontStyle = FontStyles.Bold;
            texto.color = corTexto;
            texto.raycastTarget = false;
            rtTexto.gameObject.AddComponent<TextoLocalizado>().chave = chaveTexto;
            return rt.gameObject;
        }

        // ---------------- Ações dos botões ----------------

        void PedirSalto()
        {
            saltoPedido = true;
        }

        // O mesmo que a tecla E: usar o elevador (subir, descer ou chamar).
        void Usar()
        {
            if (Elevador.Disponivel != null) Elevador.Disponivel.Usar();
        }

        // ---------------- Auxiliares ----------------

        static RectTransform CriarRect(string nome, Transform pai)
        {
            GameObject obj = new GameObject(nome, typeof(RectTransform));
            obj.layer = LayerMask.NameToLayer("UI");
            obj.transform.SetParent(pai, false);
            return (RectTransform)obj.transform;
        }

        // Um círculo branco com a borda suavizada, desenhado por código (não precisa de imagem no projeto).
        static Sprite Circulo()
        {
            if (circulo != null) return circulo;
            const int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    byte a = (byte)(Mathf.Clamp01(c - d) * 255f);  // 1 píxel de transição na borda
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            circulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            circulo.name = "Circulo";
            return circulo;
        }
    }
}
