// ============================================================================
// MenuPausaCriador.cs  (só Editor)
// Prepara o menu de pausa com um clique: menu Viana > Menu de Pausa > Criar prefab.
//   1. Cria o prefab Assets/Prefabs/MenuPausa.prefab: um Canvas próprio (ordem 20) com o botão
//      pequeno de pausa no canto superior esquerdo, o fundo escuro semitransparente, a janela
//      central (Continuar, 3 modos, Definições, Menu inicial) e uma cópia do PainelDefinicoes
//      da cena MenuInicial, já ligados ao script MenuPausa.
//   2. Põe uma instância na cena do jogo aberta (a que tem o ModoJogoManager), se ainda não houver,
//      afasta o botão "Lista (L)" para não ficar por baixo do botão de pausa e grava a cena.
// Pode correr-se outra vez sem problema: refaz o prefab e não duplica nada.
// ============================================================================

using TMPro;
using UnityEditor;
using UnityEditor.Events;           // UnityEventTools: liga o OnClick dos botões e fica gravado
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Viana;

public static class MenuPausaCriador
{
    const string CaminhoPrefab = "Assets/Prefabs/MenuPausa.prefab";
    const string CaminhoMenuInicial = "Assets/Scenes/MenuInicial.unity";

    // As cores de sempre (iguais às da Visita Guiada).
    static readonly Color corFundoJanela = new Color(0.133f, 0.133f, 0.133f, 0.96f);
    static readonly Color corEscurecer = new Color(0f, 0f, 0f, 0.6f);
    static readonly Color corAzul = new Color(0.10f, 0.50f, 0.90f, 1f);
    static readonly Color corCinzento = new Color(0.25f, 0.25f, 0.25f, 1f);
    static readonly Color corVermelho = new Color(0.70f, 0.20f, 0.20f, 1f);

    // O botão de pausa e o botão "Lista (L)" ficam lado a lado no canto superior esquerdo.
    const float Margem = 30f;
    const float TamanhoBotaoPausa = 70f;
    const float Espaco = 16f;

    [MenuItem("Viana/Menu de Pausa/Criar prefab")]
    public static void Criar()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (EditorApplication.isPlaying) { Debug.LogWarning("[Pausa] Sai do Play antes de criar o prefab."); return; }

        GameObject prefab = CriarPrefab();
        if (prefab == null) return;
        ColocarNaCena(prefab);
        Debug.Log("[Pausa] Prefab criado em " + CaminhoPrefab + ".");
    }

    // ---------------- Prefab ----------------

    static GameObject CriarPrefab()
    {
        GameObject raiz = new GameObject("MenuPausa", typeof(RectTransform));
        raiz.layer = LayerMask.NameToLayer("UI");

        // Canvas próprio, por cima de tudo (o Canvas principal é 0 e a Visita Guiada 10).
        Canvas canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler escala = raiz.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();
        MenuPausa menu = raiz.AddComponent<MenuPausa>();

        // --- Botão pequeno de pausa (canto superior esquerdo; o minimapa está no direito) ---
        GameObject botaoPausa = CriarUI("BotaoPausa", raiz.transform);
        RectTransform rbp = (RectTransform)botaoPausa.transform;
        rbp.anchorMin = rbp.anchorMax = rbp.pivot = new Vector2(0f, 1f);
        rbp.anchoredPosition = new Vector2(Margem, -Margem);
        rbp.sizeDelta = new Vector2(TamanhoBotaoPausa, TamanhoBotaoPausa);
        botaoPausa.AddComponent<AreaSegura>();  // fora do recorte da câmara do telemóvel
        Image imgPausa = botaoPausa.AddComponent<Image>();
        imgPausa.sprite = SpriteBotao();
        imgPausa.type = Image.Type.Sliced;
        imgPausa.color = corFundoJanela;
        Button bp = botaoPausa.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(bp.onClick, menu.Abrir);
        // O ícone: duas barras verticais.
        CriarBarra(botaoPausa.transform, -9f);
        CriarBarra(botaoPausa.transform, 9f);

        // --- Fundo escuro (tapa o ecrã e apanha os cliques) ---
        GameObject fundo = CriarUI("Fundo", raiz.transform);
        RectTransform rf = (RectTransform)fundo.transform;
        rf.anchorMin = Vector2.zero;
        rf.anchorMax = Vector2.one;
        rf.offsetMin = rf.offsetMax = Vector2.zero;
        fundo.AddComponent<Image>().color = corEscurecer;

        // --- Janela central ---
        GameObject janela = CriarUI("Janela", fundo.transform);
        RectTransform rj = (RectTransform)janela.transform;
        rj.anchorMin = rj.anchorMax = rj.pivot = new Vector2(0.5f, 0.5f);
        rj.sizeDelta = new Vector2(600f, 740f);
        Image imgJanela = janela.AddComponent<Image>();
        imgJanela.sprite = SpriteBotao();
        imgJanela.type = Image.Type.Sliced;
        imgJanela.color = corFundoJanela;
        VerticalLayoutGroup coluna = janela.AddComponent<VerticalLayoutGroup>();
        coluna.padding = new RectOffset(56, 56, 40, 48);
        coluna.spacing = 16f;
        coluna.childAlignment = TextAnchor.UpperCenter;
        coluna.childControlWidth = coluna.childControlHeight = true;
        coluna.childForceExpandWidth = true;
        coluna.childForceExpandHeight = false;

        TMP_Text titulo = CriarTexto("Titulo", janela.transform, 56f, FontStyles.Bold);
        titulo.gameObject.AddComponent<TextoLocalizado>().chave = "pausa.titulo";
        titulo.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;

        CriarBotao("BotaoContinuar", janela.transform, "pausa.continuar", corAzul, menu.Continuar);
        Button livre = CriarBotao("BotaoExploracaoLivre", janela.transform, "menu.livre", corCinzento, menu.IrExploracaoLivre);
        Button setas = CriarBotao("BotaoNavegacaoSetas", janela.transform, "menu.setas", corCinzento, menu.IrNavegacaoSetas);
        Button guiada = CriarBotao("BotaoVisitaGuiada", janela.transform, "menu.guiada", corCinzento, menu.IrVisitaGuiada);
        CriarBotao("BotaoDefinicoes", janela.transform, "pausa.definicoes", corCinzento, menu.AbrirDefinicoes);
        CriarBotao("BotaoMenuInicial", janela.transform, "pausa.menu", corVermelho, menu.MenuInicial);

        TMP_Text ajuda = CriarTexto("Ajuda", janela.transform, 24f, FontStyles.Normal);
        ajuda.color = new Color(0.78f, 0.78f, 0.78f, 1f);
        ajuda.gameObject.AddComponent<TextoLocalizado>().chave = "pausa.ajuda";
        ajuda.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

        // --- Definições: cópia do painel da cena MenuInicial ---
        PainelDefinicoes definicoes = CopiarDefinicoes(fundo.transform);
        if (definicoes == null) { Object.DestroyImmediate(raiz); return null; }

        // --- Ligações do script ---
        menu.fundo = fundo;
        menu.janela = janela;
        menu.botaoPausa = botaoPausa;
        menu.botaoLivre = livre;
        menu.botaoSetas = setas;
        menu.botaoGuiada = guiada;
        menu.definicoes = definicoes;

        fundo.SetActive(false);  // o script também o esconde no Awake, mas assim o prefab já fica arrumado

        GameObject guardado = PrefabUtility.SaveAsPrefabAsset(raiz, CaminhoPrefab);
        Object.DestroyImmediate(raiz);
        return guardado;
    }

    // Abre a cena MenuInicial por cima da atual, copia o PainelDefinicoes para "pai" e fecha-a.
    static PainelDefinicoes CopiarDefinicoes(Transform pai)
    {
        Scene ativa = SceneManager.GetActiveScene();
        Scene menu = SceneManager.GetSceneByPath(CaminhoMenuInicial);
        bool abriu = !menu.isLoaded;
        if (abriu) menu = EditorSceneManager.OpenScene(CaminhoMenuInicial, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(ativa);

        PainelDefinicoes original = null;
        foreach (GameObject g in menu.GetRootGameObjects())
        {
            original = g.GetComponentInChildren<PainelDefinicoes>(true);
            if (original != null) break;
        }

        PainelDefinicoes copia = null;
        if (original == null) Debug.LogError("[Pausa] Não encontrei o PainelDefinicoes na cena " + CaminhoMenuInicial + ".");
        else
        {
            // Instantiate copia o objeto com os filhos; as ligações internas (botões, sliders, OnClick)
            // passam a apontar para a cópia.
            GameObject obj = Object.Instantiate(original.gameObject, pai, false);
            obj.name = "PainelDefinicoes";
            obj.SetActive(false);
            copia = obj.GetComponent<PainelDefinicoes>();
        }

        if (abriu) EditorSceneManager.CloseScene(menu, true);
        return copia;
    }

    static void CriarBarra(Transform pai, float x)
    {
        GameObject barra = CriarUI("Barra", pai);
        RectTransform rt = (RectTransform)barra.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(10f, 30f);
        Image img = barra.AddComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = false;
    }

    static Button CriarBotao(string nome, Transform pai, string chave, Color cor, UnityAction aoClicar)
    {
        GameObject obj = CriarUI(nome, pai);
        Image img = obj.AddComponent<Image>();
        img.sprite = SpriteBotao();
        img.type = Image.Type.Sliced;
        img.color = cor;
        obj.AddComponent<LayoutElement>().preferredHeight = 72f;
        Button botao = obj.AddComponent<Button>();
        ColorBlock cores = botao.colors;
        cores.disabledColor = Color.white;  // o botão do modo atual fica desligado, mas com a sua cor (azul)
        botao.colors = cores;
        UnityEventTools.AddPersistentListener(botao.onClick, aoClicar);

        TMP_Text texto = CriarTexto("Texto", obj.transform, 32f, FontStyles.Normal);
        RectTransform rt = texto.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(12f, 4f);
        rt.offsetMax = new Vector2(-12f, -4f);
        texto.gameObject.AddComponent<TextoLocalizado>().chave = chave;
        return botao;
    }

    static TMP_Text CriarTexto(string nome, Transform pai, float tamanho, FontStyles estilo)
    {
        GameObject obj = CriarUI(nome, pai);
        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        t.fontSize = tamanho;
        t.color = Color.white;
        t.fontStyle = estilo;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static Sprite SpriteBotao()
    {
        return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }

    static GameObject CriarUI(string nome, Transform pai)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(pai, false);
        return obj;
    }

    // ---------------- Cena ----------------

    static void ColocarNaCena(GameObject prefab)
    {
        if (Object.FindFirstObjectByType<ModoJogoManager>(FindObjectsInactive.Include) == null) return;  // só na cena do jogo
        Scene cena = SceneManager.GetActiveScene();

        if (Object.FindFirstObjectByType<MenuPausa>(FindObjectsInactive.Include) == null)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cena);
            Undo.RegisterCreatedObjectUndo(inst, "Colocar MenuPausa");
        }

        // O botão "Lista (L)" estava no canto: passa para a direita do botão de pausa.
        ListaPOIs lista = Object.FindFirstObjectByType<ListaPOIs>(FindObjectsInactive.Include);
        if (lista != null && lista.botaoAbrir != null)
        {
            RectTransform rl = lista.botaoAbrir.transform as RectTransform;
            if (rl != null && rl.anchorMin == new Vector2(0f, 1f))
            {
                Undo.RecordObject(rl, "Afastar botão da lista");
                rl.anchoredPosition = new Vector2(Margem + TamanhoBotaoPausa + Espaco, rl.anchoredPosition.y);
            }
        }

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
    }
}
