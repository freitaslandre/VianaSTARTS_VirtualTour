// ============================================================================
// MinimapaCriador.cs  (só Editor)
// Cria tudo o que o minimapa precisa, com um clique: menu Viana > Minimapa > Criar prefab.
//   1. A layer "Minimapa" (para os ícones dos POIs só aparecerem no minimapa).
//   2. Os recursos em Assets/Prefabs/MinimapaRecursos/: o material dos ícones e a imagem da seta.
//   3. O prefab Assets/Prefabs/Minimapa.prefab (script Minimapa + câmara + interface).
//   4. Uma instância do prefab na cena aberta, se ainda não houver nenhuma.
// Pode correr-se outra vez sem problema: refaz o prefab e não duplica a instância.
// ============================================================================

using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Viana;

public static class MinimapaCriador
{
    const string PastaPrefabs = "Assets/Prefabs";
    const string PastaRecursos = "Assets/Prefabs/MinimapaRecursos";
    const string CaminhoPrefab = PastaPrefabs + "/Minimapa.prefab";
    const string CaminhoMaterial = PastaRecursos + "/MinimapaIcone.mat";
    const string CaminhoSeta = PastaRecursos + "/MinimapaSeta.png";
    const string NomeLayer = "Minimapa";

    [MenuItem("Viana/Minimapa/Criar prefab")]
    public static void Criar()
    {
        if (!AssetDatabase.IsValidFolder(PastaPrefabs)) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PastaRecursos)) AssetDatabase.CreateFolder(PastaPrefabs, "MinimapaRecursos");

        int layer = GarantirLayer(NomeLayer);
        Material material = CriarMaterial();
        Sprite spriteSeta = CriarSeta();

        GameObject prefab = CriarPrefab(material, spriteSeta);
        ColocarNaCena(prefab);

        Debug.Log("[Minimapa] Prefab criado em " + CaminhoPrefab + " (layer \"" + NomeLayer + "\" = " + layer + ").");
    }

    // Procura a layer; se não existir, escreve-a no primeiro lugar livre (a partir da 6).
    static int GarantirLayer(string nome)
    {
        int existente = LayerMask.NameToLayer(nome);
        if (existente >= 0) return existente;

        SerializedObject tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tags.FindProperty("layers");
        for (int i = 6; i < layers.arraySize; i++)
        {
            SerializedProperty l = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(l.stringValue))
            {
                l.stringValue = nome;
                tags.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                return i;
            }
        }
        Debug.LogError("[Minimapa] Não há layers livres para \"" + nome + "\".");
        return -1;
    }

    // Material URP Unlit (sem luz nem sombras): a cor de cada ícone é posta pelo script.
    static Material CriarMaterial()
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(CaminhoMaterial);
        if (m != null) return m;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        m = new Material(shader);
        m.SetColor("_BaseColor", Color.white);
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, CaminhoMaterial);
        return m;
    }

    // Desenha uma seta (triângulo com um entalhe atrás) numa imagem 64x64 e grava-a como Sprite.
    static Sprite CriarSeta()
    {
        if (!File.Exists(CaminhoSeta))
        {
            const int n = 64;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Vector2 ponta = new Vector2(32f, 60f), esq = new Vector2(8f, 6f), dir = new Vector2(56f, 6f), entalhe = new Vector2(32f, 20f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool dentro = DentroTriangulo(p, ponta, esq, entalhe) || DentroTriangulo(p, ponta, entalhe, dir);
                    // Contorno escuro de ~2 px, para se ver por cima de chãos claros.
                    bool contorno = !dentro && Vizinho(p, ponta, esq, dir, entalhe, 2f);
                    tex.SetPixel(x, y, dentro ? Color.white : contorno ? new Color(0f, 0f, 0f, 0.85f) : Color.clear);
                }
            File.WriteAllBytes(CaminhoSeta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CaminhoSeta);

            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(CaminhoSeta);
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(CaminhoSeta);
    }

    static bool DentroTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    static bool Vizinho(Vector2 p, Vector2 ponta, Vector2 esq, Vector2 dir, Vector2 entalhe, float r)
    {
        for (float dx = -r; dx <= r; dx += 1f)
            for (float dy = -r; dy <= r; dy += 1f)
            {
                Vector2 q = p + new Vector2(dx, dy);
                if (DentroTriangulo(q, ponta, esq, entalhe) || DentroTriangulo(q, ponta, entalhe, dir)) return true;
            }
        return false;
    }

    // Monta a hierarquia e grava-a como prefab.
    static GameObject CriarPrefab(Material material, Sprite spriteSeta)
    {
        GameObject raiz = new GameObject("Minimapa");
        Minimapa script = raiz.AddComponent<Minimapa>();

        // --- Câmara ortográfica a olhar para baixo ---
        GameObject objCamara = new GameObject("CamaraMinimapa");
        objCamara.transform.SetParent(raiz.transform, false);
        objCamara.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Camera cam = objCamara.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 15f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.enabled = false;
        UniversalAdditionalCameraData urp = objCamara.AddComponent<UniversalAdditionalCameraData>();
        urp.renderShadows = false;
        urp.renderPostProcessing = false;
        urp.antialiasing = AntialiasingMode.None;

        // --- Canvas próprio, por baixo das janelas dos POIs (ordem -10) ---
        GameObject objCanvas = new GameObject("CanvasMinimapa", typeof(RectTransform));
        objCanvas.transform.SetParent(raiz.transform, false);
        objCanvas.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = objCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;
        CanvasScaler escala = objCanvas.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        // Sem GraphicRaycaster: o minimapa não recebe cliques.

        // Moldura (fundo escuro), no canto superior direito.
        GameObject painel = CriarUI("Painel", objCanvas.transform);
        RectTransform rtPainel = painel.GetComponent<RectTransform>();
        rtPainel.anchorMin = rtPainel.anchorMax = rtPainel.pivot = new Vector2(1f, 1f);
        rtPainel.anchoredPosition = new Vector2(-24f, -24f);
        rtPainel.sizeDelta = new Vector2(272f, 272f);
        painel.AddComponent<AreaSegura>();  // fora do recorte da câmara do telemóvel
        Image moldura = painel.AddComponent<Image>();
        moldura.color = new Color(0.05f, 0.06f, 0.08f, 0.9f);
        moldura.raycastTarget = false;

        // Mapa (RawImage com a RenderTexture), com 6 px de margem dentro da moldura.
        GameObject mapa = CriarUI("Mapa", painel.transform);
        RectTransform rtMapa = mapa.GetComponent<RectTransform>();
        rtMapa.anchorMin = Vector2.zero; rtMapa.anchorMax = Vector2.one;
        rtMapa.offsetMin = new Vector2(6f, 6f); rtMapa.offsetMax = new Vector2(-6f, -6f);
        RawImage raw = mapa.AddComponent<RawImage>();
        raw.raycastTarget = false;

        // Seta no centro do mapa.
        GameObject objSeta = CriarUI("Seta", mapa.transform);
        RectTransform rtSeta = objSeta.GetComponent<RectTransform>();
        rtSeta.anchorMin = rtSeta.anchorMax = rtSeta.pivot = new Vector2(0.5f, 0.5f);
        rtSeta.sizeDelta = new Vector2(26f, 26f);
        Image imgSeta = objSeta.AddComponent<Image>();
        imgSeta.sprite = spriteSeta;
        imgSeta.color = new Color(0.3f, 0.75f, 1f);  // azul claro
        imgSeta.raycastTarget = false;

        // Letra "N" no topo (o norte está sempre para cima).
        GameObject objNorte = CriarUI("Norte", painel.transform);
        RectTransform rtNorte = objNorte.GetComponent<RectTransform>();
        rtNorte.anchorMin = rtNorte.anchorMax = rtNorte.pivot = new Vector2(0.5f, 1f);
        rtNorte.anchoredPosition = new Vector2(0f, -8f);
        rtNorte.sizeDelta = new Vector2(30f, 24f);
        TextMeshProUGUI norte = objNorte.AddComponent<TextMeshProUGUI>();
        norte.text = "N";
        norte.fontSize = 20f;
        norte.fontStyle = FontStyles.Bold;
        norte.alignment = TextAlignmentOptions.Center;
        norte.color = Color.white;
        norte.outlineWidth = 0.25f;
        norte.outlineColor = Color.black;
        norte.raycastTarget = false;

        // Ligações do script.
        script.camaraMinimapa = cam;
        script.painelRaiz = painel;
        script.imagemMapa = raw;
        script.seta = rtSeta;
        script.materialIcone = material;

        GameObject guardado = PrefabUtility.SaveAsPrefabAsset(raiz, CaminhoPrefab);
        Object.DestroyImmediate(raiz);
        return guardado;
    }

    static GameObject CriarUI(string nome, Transform pai)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(pai, false);
        return obj;
    }

    // Põe uma instância na cena aberta, se ainda não houver, e grava a cena.
    static void ColocarNaCena(GameObject prefab)
    {
        if (Object.FindFirstObjectByType<Minimapa>(FindObjectsInactive.Include) != null) return;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(inst, "Colocar Minimapa");
        EditorSceneManager.MarkSceneDirty(inst.scene);
        EditorSceneManager.SaveScene(inst.scene);
    }
}
