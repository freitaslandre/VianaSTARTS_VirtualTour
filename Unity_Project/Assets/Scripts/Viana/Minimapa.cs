// ============================================================================
// Minimapa.cs
// Minimapa no canto superior direito do ecrã: o edifício visto de cima, com o
// norte sempre para cima, uma seta no centro (onde está e para onde olha o jogador)
// e um ponto colorido por cada POI (muda de cor quando o POI fica visitado).
//
// Como se liga ao Unity:
//   - Está tudo no prefab Assets/Prefabs/Minimapa.prefab (há UMA instância na SampleScene).
//   - O prefab tem: este script, uma câmara ortográfica a apontar para baixo ("CamaraMinimapa")
//     e um Canvas com a moldura, a imagem do mapa (RawImage) e a seta.
//   - O prefab é criado pelo menu Viana > Minimapa > Criar prefab (ver Editor/MinimapaCriador.cs).
//
// Ideia geral:
//   1. A câmara do minimapa desenha para uma RenderTexture pequena (ex.: 256x256),
//      que aparece na RawImage. Só desenha a cada "framesEntreRenders" frames (poupa o Android).
//   2. Segue a câmara ATIVA (Camera.main), e não o teclado/rato: assim funciona com o
//      JogadorSimples e com modos futuros em que a câmara anda sozinha entre pontos.
//   3. Os ícones dos POIs são esferas achatadas numa layer própria ("Minimapa"), que a
//      câmara principal não vê: só aparecem no minimapa.
//   4. Tecla M mostra/esconde. Não mexe no cursor nem nas janelas dos POIs.
// ============================================================================

using System.Collections.Generic;          // List: lista dos ícones dos POIs
using UnityEngine;
using UnityEngine.InputSystem;             // Keyboard (o projeto só usa o novo Input System)
using UnityEngine.Rendering;               // ShadowCastingMode
using UnityEngine.Rendering.Universal;     // UniversalAdditionalCameraData: desligar sombras e pós-processamento
using UnityEngine.UI;                      // RawImage, Image

namespace Viana
{
    public class Minimapa : MonoBehaviour
    {
        // ----- Campos que se ligam no Inspector (o prefab já vem ligado) -----

        [Header("Ligacoes (dentro do prefab)")]
        [Tooltip("Câmara ortográfica do minimapa (filha deste objeto)")]
        public Camera camaraMinimapa;
        [Tooltip("Objeto com a moldura e o mapa; é este que a tecla M mostra/esconde")]
        public GameObject painelRaiz;
        [Tooltip("Imagem onde aparece a RenderTexture")]
        public RawImage imagemMapa;
        [Tooltip("Seta no centro do mapa (roda com a direção do jogador)")]
        public RectTransform seta;
        [Tooltip("Material dos ícones dos POIs (URP Unlit). A cor muda por ícone.")]
        public Material materialIcone;

        [Header("Alvo")]
        [Tooltip("O que o minimapa segue. Vazio = a câmara ativa (Camera.main) em cada momento.")]
        public Transform alvo;

        [Header("Vista")]
        [Tooltip("Metade da largura da zona vista, em metros (tamanho da câmara ortográfica)")]
        [Min(2f)] public float metadeVista = 15f;
        [Tooltip("Resolução da RenderTexture, em píxeis (quadrada)")]
        [Min(64)] public int resolucao = 256;
        [Tooltip("Metros acima do alvo a que fica a câmara do minimapa")]
        [Min(5f)] public float alturaCamara = 40f;
        [Tooltip("Corta o que está mais de X metros acima do alvo (tetos e telhados), para se ver o piso onde se está. " +
                 "O alvo por omissão é a câmara (olhos a 1,6 m), por isso 0,8 corta a 2,4 m do chão. 0 = não corta.")]
        [Min(0f)] public float corteAcimaDoAlvo = 0.8f;
        public Color corFundo = new Color(0.12f, 0.14f, 0.16f, 1f);

        [Header("Desempenho (Android)")]
        [Tooltip("A câmara do minimapa só desenha 1 vez a cada N frames (1 = todos os frames)")]
        [Range(1, 30)] public int framesEntreRenders = 4;

        [Header("Icones dos POIs")]
        public string nomeLayer = "Minimapa";
        [Tooltip("Diâmetro do ponto de cada POI, em metros")]
        [Min(0.2f)] public float tamanhoIcone = 1.4f;
        public Color corPorVisitar = new Color(1f, 0.75f, 0.1f);  // amarelo
        public Color corVisitado = new Color(0.25f, 0.85f, 0.35f); // verde

        [Header("Tecla")]
        public Key teclaMostrar = Key.M;

        // ----- Estado interno -----

        RenderTexture textura;   // onde a câmara do minimapa desenha
        int layerIcones = -1;    // número da layer "Minimapa" (-1 se não existir)
        Transform raizIcones;    // pai de todos os ícones (para não encher a hierarquia)
        bool visivel = true;     // o minimapa está a ser mostrado?
        MaterialPropertyBlock blocoCor;  // muda a cor de cada ícone sem criar materiais novos

        // Um ícone por POI: o POI, a esfera que o representa e se já estava visitado (para só mudar a cor quando muda).
        class Icone
        {
            public POITrigger poi;
            public Transform objeto;
            public Renderer desenho;
            public bool visitado;
        }
        readonly List<Icone> icones = new List<Icone>();

        // Awake: prepara a RenderTexture e a câmara.
        void Awake()
        {
            layerIcones = LayerMask.NameToLayer(nomeLayer);
            if (layerIcones < 0)
                Debug.LogWarning("[Minimapa] Não existe a layer \"" + nomeLayer + "\". Os ícones dos POIs também vão aparecer na câmara principal. Corre o menu Viana > Minimapa > Criar prefab.");

            // RenderTexture pequena, com profundidade (para as paredes se taparem bem) e sem mipmaps.
            textura = new RenderTexture(resolucao, resolucao, 16, RenderTextureFormat.Default);
            textura.name = "MinimapaRT";
            textura.antiAliasing = 1;
            textura.useMipMap = false;
            textura.Create();

            if (imagemMapa != null)
            {
                imagemMapa.texture = textura;
                imagemMapa.raycastTarget = false;  // o mapa não "come" cliques (o POIManager usa-os)
            }

            ConfigurarCamara();
        }

        // Start: cria os ícones dos POIs (depois de os POIs existirem na cena).
        void Start()
        {
            CriarIcones();
            AtualizarCamaraPrincipal();
            Atualizar();
            Mostrar(visivel);
        }

        void OnDestroy()
        {
            if (camaraMinimapa != null) camaraMinimapa.targetTexture = null;
            if (textura != null) { textura.Release(); Destroy(textura); }
            if (raizIcones != null) Destroy(raizIcones.gameObject);
        }

        void Update()
        {
            // Tecla M: mostra/esconde. Não toca no cursor nem nas janelas dos POIs.
            Keyboard teclado = Keyboard.current;
            if (teclado != null && teclado[teclaMostrar].wasPressedThisFrame) Mostrar(!visivel);
        }

        // LateUpdate corre depois de tudo se ter movido (jogador, câmara automática...).
        void LateUpdate()
        {
            if (!visivel || camaraMinimapa == null) return;

            // A seta roda todos os frames (é só interface, é barato), para não parecer "aos saltos".
            AtualizarSeta();

            // A câmara só fica ligada nos frames em que deve desenhar. Uma câmara ligada é desenhada
            // pelo Unity no fim do frame; desligada, não custa nada.
            bool desenhar = Time.frameCount % Mathf.Max(1, framesEntreRenders) == 0;
            if (desenhar) Atualizar();
            camaraMinimapa.enabled = desenhar;
        }

        // ---------- Público ----------

        // Mostra ou esconde o minimapa (também pode ser chamado por um botão, ex.: no Android).
        public void Mostrar(bool mostrar)
        {
            visivel = mostrar;
            if (painelRaiz != null) painelRaiz.SetActive(mostrar);
            if (camaraMinimapa != null && !mostrar) camaraMinimapa.enabled = false;
            if (raizIcones != null) raizIcones.gameObject.SetActive(mostrar);
        }

        // Liga/desliga (para um botão "Minimapa" na interface).
        public void Alternar() { Mostrar(!visivel); }

        // ---------- Câmara ----------

        // Câmara ortográfica a olhar para baixo, sem sombras nem pós-processamento.
        void ConfigurarCamara()
        {
            if (camaraMinimapa == null) { Debug.LogWarning("[Minimapa] Falta ligar a câmara do minimapa."); return; }

            camaraMinimapa.orthographic = true;
            camaraMinimapa.orthographicSize = metadeVista;
            camaraMinimapa.targetTexture = textura;
            camaraMinimapa.clearFlags = CameraClearFlags.SolidColor;
            camaraMinimapa.backgroundColor = corFundo;
            camaraMinimapa.allowHDR = false;
            camaraMinimapa.allowMSAA = false;
            camaraMinimapa.useOcclusionCulling = false;
            camaraMinimapa.depth = -10;            // desenha antes da câmara principal (não interessa a ordem, mas fica claro)
            camaraMinimapa.enabled = false;        // só liga nos frames em que desenha (ver LateUpdate)
            camaraMinimapa.transform.rotation = Quaternion.Euler(90f, 0f, 0f);  // a olhar para baixo, norte (+Z) para cima

            // Vê tudo menos a interface.
            int mascara = ~0;
            int layerUI = LayerMask.NameToLayer("UI");
            if (layerUI >= 0) mascara &= ~(1 << layerUI);
            camaraMinimapa.cullingMask = mascara;

            // Opções do URP: sem sombras, sem pós-processamento, sem texturas extra.
            UniversalAdditionalCameraData dadosURP = camaraMinimapa.GetUniversalAdditionalCameraData();
            if (dadosURP != null)
            {
                dadosURP.renderShadows = false;
                dadosURP.renderPostProcessing = false;
                dadosURP.antialiasing = AntialiasingMode.None;
                dadosURP.requiresDepthTexture = false;
                dadosURP.requiresColorTexture = false;
            }
        }

        // Garante que a câmara principal NÃO vê os ícones do minimapa.
        // Faz-se em cada atualização porque a câmara ativa pode mudar (modos de câmara futuros).
        void AtualizarCamaraPrincipal()
        {
            if (layerIcones < 0) return;
            Camera principal = Camera.main;
            if (principal != null && principal != camaraMinimapa)
                principal.cullingMask &= ~(1 << layerIcones);
        }

        // O que o minimapa segue: o alvo do Inspector ou, se estiver vazio, a câmara ativa.
        Transform AlvoAtual()
        {
            if (alvo != null) return alvo;
            Camera principal = Camera.main;
            return principal != null ? principal.transform : null;
        }

        // Põe a câmara do minimapa por cima do alvo e os ícones à altura certa.
        void Atualizar()
        {
            Transform a = AlvoAtual();
            if (a == null || camaraMinimapa == null) return;

            AtualizarCamaraPrincipal();

            Vector3 p = a.position;
            camaraMinimapa.transform.SetPositionAndRotation(new Vector3(p.x, p.y + alturaCamara, p.z), Quaternion.Euler(90f, 0f, 0f));
            camaraMinimapa.orthographicSize = metadeVista;

            // O plano "near" corta o que está acima do alvo (tetos, telhados, piso de cima).
            // O "far" vai até bem abaixo do alvo, para se ver o chão.
            camaraMinimapa.nearClipPlane = corteAcimaDoAlvo > 0f ? Mathf.Max(0.3f, alturaCamara - corteAcimaDoAlvo) : 0.3f;
            camaraMinimapa.farClipPlane = alturaCamara + 50f;

            AtualizarIcones(p.y);
        }

        // A seta roda conforme a direção para onde o alvo olha (só a rotação à volta do eixo vertical).
        void AtualizarSeta()
        {
            Transform a = AlvoAtual();
            if (seta == null || a == null) return;

            Vector3 frente = a.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.0001f) frente = a.up;  // a olhar a direito para baixo/cima: usa o "cima" da câmara
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.0001f) return;

            // Ângulo em relação ao norte (+Z), no sentido dos ponteiros do relógio. Na interface, o Z roda ao contrário.
            float angulo = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
            seta.localRotation = Quaternion.Euler(0f, 0f, -angulo);
        }

        // ---------- Ícones dos POIs ----------

        // Cria uma esfera achatada (um "ponto") por cada POI da cena, na layer do minimapa.
        void CriarIcones()
        {
            blocoCor = new MaterialPropertyBlock();
            raizIcones = new GameObject("MinimapaIcones").transform;  // fica na raiz da cena, para não se mexer com o prefab

            foreach (POITrigger poi in FindObjectsByType<POITrigger>(FindObjectsSortMode.None))
            {
                GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                obj.name = "Icone_" + (poi.dados != null ? poi.dados.id : poi.name);
                Destroy(obj.GetComponent<Collider>());  // sem colisão: não pode apanhar os cliques nos marcadores
                if (layerIcones >= 0) obj.layer = layerIcones;
                obj.transform.SetParent(raizIcones, false);
                obj.transform.localScale = new Vector3(tamanhoIcone, 0.05f, tamanhoIcone);

                Renderer r = obj.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (materialIcone != null) r.sharedMaterial = materialIcone;

                Icone icone = new Icone { poi = poi, objeto = obj.transform, desenho = r };
                PintarIcone(icone, false);
                icones.Add(icone);
            }
        }

        // Põe os ícones por cima de cada POI, logo abaixo do corte, e muda a cor dos visitados.
        void AtualizarIcones(float alturaAlvo)
        {
            // Os ícones ficam um pouco abaixo do plano de corte, para estarem por cima de tudo o que se vê.
            float y = alturaAlvo + (corteAcimaDoAlvo > 0f ? corteAcimaDoAlvo - 0.2f : alturaCamara - 1f);
            POIManager gestor = POIManager.Instance;

            for (int i = icones.Count - 1; i >= 0; i--)
            {
                Icone icone = icones[i];
                if (icone.poi == null) { if (icone.objeto != null) Destroy(icone.objeto.gameObject); icones.RemoveAt(i); continue; }

                Vector3 pos = icone.poi.transform.position;
                icone.objeto.position = new Vector3(pos.x, y, pos.z);

                bool visitado = gestor != null && icone.poi.dados != null && gestor.FoiVisitado(icone.poi.dados.id);
                if (visitado != icone.visitado) PintarIcone(icone, visitado);
            }
        }

        // Muda a cor de um ícone (MaterialPropertyBlock: não cria uma cópia do material).
        void PintarIcone(Icone icone, bool visitado)
        {
            icone.visitado = visitado;
            Color cor = visitado ? corVisitado : corPorVisitar;
            icone.desenho.GetPropertyBlock(blocoCor);
            blocoCor.SetColor("_BaseColor", cor);  // URP (Unlit e Lit)
            blocoCor.SetColor("_Color", cor);      // shaders antigos
            icone.desenho.SetPropertyBlock(blocoCor);
        }
    }
}
