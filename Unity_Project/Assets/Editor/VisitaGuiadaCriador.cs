// ============================================================================
// VisitaGuiadaCriador.cs  (só Editor)
// Prepara a Visita Guiada com um clique: menu Viana > Visita Guiada > Criar prefab da interface.
//   1. Cria o prefab Assets/Prefabs/VisitaGuiadaUI.prefab: um Canvas próprio com a barra inferior
//      (Anterior, Pausar/Retomar, Seguinte, Sair + "Paragem 2 de 4" e o nome) e a janela
//      "Visita concluída" (Recomeçar / Exploração Livre), já ligados ao script VisitaGuiadaUI.
//   2. Junta o script VisitaGuiada (desligado) ao prefab Assets/Prefabs/ModoJogo.prefab, se faltar.
//   3. Põe uma instância da interface na cena aberta, se ainda não houver, e grava a cena.
// Pode correr-se outra vez sem problema: refaz o prefab da interface e não duplica nada.
// ============================================================================

using TMPro;
using UnityEditor;
using UnityEditor.Events;           // UnityEventTools: liga o OnClick dos botões e fica gravado
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Viana;

public static class VisitaGuiadaCriador
{
    const string CaminhoPrefab = "Assets/Prefabs/VisitaGuiadaUI.prefab";
    const string CaminhoModoJogo = "Assets/Prefabs/ModoJogo.prefab";

    // As cores de sempre: o fundo do cartão dos POIs, o azul dos botões escolhidos, o cinzento e o vermelho do "Fechar".
    static readonly Color corFundo = new Color(0.133f, 0.133f, 0.133f, 0.94f);
    static readonly Color corAzul = new Color(0.10f, 0.50f, 0.90f, 1f);
    static readonly Color corCinzento = new Color(0.25f, 0.25f, 0.25f, 1f);
    static readonly Color corVermelho = new Color(0.70f, 0.20f, 0.20f, 1f);
    static readonly Color corTextoSecundario = new Color(0.78f, 0.78f, 0.78f, 1f);

    [MenuItem("Viana/Visita Guiada/Criar prefab da interface")]
    public static void Criar()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");

        GameObject prefab = CriarPrefab();
        JuntarAoModoJogo();
        ColocarNaCena(prefab);

        Debug.Log("[Visita] Prefab da interface criado em " + CaminhoPrefab + ".");
    }

    // ---------------- Prefab da interface ----------------

    static GameObject CriarPrefab()
    {
        GameObject raiz = new GameObject("VisitaGuiadaUI", typeof(RectTransform));
        raiz.layer = LayerMask.NameToLayer("UI");

        // Canvas próprio, por cima do Canvas principal (ordem 10), para a barra ficar sempre visível.
        Canvas canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler escala = raiz.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();
        VisitaGuiadaUI ui = raiz.AddComponent<VisitaGuiadaUI>();

        // --- Barra inferior ---
        GameObject barra = CriarUI("Barra", raiz.transform);
        RectTransform rb = (RectTransform)barra.transform;
        rb.anchorMin = new Vector2(0f, 0f);
        rb.anchorMax = new Vector2(1f, 0f);
        rb.pivot = new Vector2(0.5f, 0f);
        rb.anchoredPosition = Vector2.zero;
        rb.sizeDelta = new Vector2(0f, 120f);
        barra.AddComponent<AreaSegura>();  // fora do recorte da câmara do telemóvel
        barra.AddComponent<Image>().color = corFundo;

        // Progresso e nome, à esquerda.
        TMP_Text progresso = CriarTexto("Progresso", barra.transform, "Paragem 1 de 4", 26f, corTextoSecundario, FontStyles.Normal, TextAlignmentOptions.BottomLeft);
        Ancorar(progresso.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(40f, 0f), new Vector2(760f, -14f), new Vector2(0f, 1f));
        TMP_Text nome = CriarTexto("Nome", barra.transform, "Receção", 36f, Color.white, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Ancorar(nome.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(760f, -10f), new Vector2(0f, 0f));
        nome.textWrappingMode = TextWrappingModes.NoWrap;
        nome.overflowMode = TextOverflowModes.Truncate;  // a fonte não tem o carácter das reticências

        // Botões, à direita.
        GameObject botoes = CriarUI("Botoes", barra.transform);
        RectTransform rbo = (RectTransform)botoes.transform;
        rbo.anchorMin = new Vector2(1f, 0.5f);
        rbo.anchorMax = new Vector2(1f, 0.5f);
        rbo.pivot = new Vector2(1f, 0.5f);
        rbo.anchoredPosition = new Vector2(-32f, 0f);
        rbo.sizeDelta = new Vector2(4 * 210f + 3 * 16f, 72f);
        HorizontalLayoutGroup linha = botoes.AddComponent<HorizontalLayoutGroup>();
        linha.spacing = 16f;
        linha.childControlWidth = linha.childControlHeight = true;
        linha.childForceExpandWidth = linha.childForceExpandHeight = true;

        Button anterior = CriarBotao("BotaoAnterior", botoes.transform, "visita.anterior", corCinzento, ui.Anterior);
        Button pausar = CriarBotao("BotaoPausar", botoes.transform, null, corCinzento, ui.PausarRetomar);
        Button seguinte = CriarBotao("BotaoSeguinte", botoes.transform, "visita.seguinte", corAzul, ui.Seguinte);
        CriarBotao("BotaoSair", botoes.transform, "visita.sair", corVermelho, ui.Sair);

        // --- Janela "Visita concluída", ao centro ---
        GameObject fim = CriarUI("Fim", raiz.transform);
        RectTransform rf = (RectTransform)fim.transform;
        rf.anchorMin = rf.anchorMax = rf.pivot = new Vector2(0.5f, 0.5f);
        rf.sizeDelta = new Vector2(720f, 300f);
        Image fundoFim = fim.AddComponent<Image>();
        fundoFim.color = corFundo;
        fundoFim.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fundoFim.type = Image.Type.Sliced;

        TMP_Text titulo = CriarTexto("Titulo", fim.transform, "", 52f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
        titulo.gameObject.AddComponent<TextoLocalizado>().chave = "visita.concluida";
        Ancorar(titulo.rectTransform, new Vector2(0f, 0.55f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-40f, -20f), new Vector2(0.5f, 0.5f));

        GameObject botoesFim = CriarUI("Botoes", fim.transform);
        RectTransform rbf = (RectTransform)botoesFim.transform;
        rbf.anchorMin = new Vector2(0f, 0f);
        rbf.anchorMax = new Vector2(1f, 0.5f);
        rbf.offsetMin = new Vector2(48f, 48f);
        rbf.offsetMax = new Vector2(-48f, -24f);
        HorizontalLayoutGroup linhaFim = botoesFim.AddComponent<HorizontalLayoutGroup>();
        linhaFim.spacing = 24f;
        linhaFim.childControlWidth = linhaFim.childControlHeight = true;
        linhaFim.childForceExpandWidth = linhaFim.childForceExpandHeight = true;
        CriarBotao("BotaoRecomecar", botoesFim.transform, "visita.recomecar", corAzul, ui.Recomecar);
        CriarBotao("BotaoExploracaoLivre", botoesFim.transform, "visita.livre", corCinzento, ui.ExploracaoLivre);

        // --- Ligações do script ---
        ui.barraRaiz = barra;
        ui.progressoTexto = progresso;
        ui.nomeTexto = nome;
        ui.pausarTexto = pausar.GetComponentInChildren<TMP_Text>();
        ui.botaoAnterior = anterior;
        ui.botaoPausar = pausar;
        ui.botaoSeguinte = seguinte;
        ui.fimRaiz = fim;

        barra.SetActive(false);  // o script também as esconde no Awake, mas assim o prefab já fica arrumado
        fim.SetActive(false);

        GameObject guardado = PrefabUtility.SaveAsPrefabAsset(raiz, CaminhoPrefab);
        Object.DestroyImmediate(raiz);
        return guardado;
    }

    // Um botão com fundo arredondado e um texto. "chave" vazia = texto escrito pelo script (ex.: Pausar/Retomar).
    static Button CriarBotao(string nome, Transform pai, string chave, Color cor, UnityAction aoClicar)
    {
        GameObject obj = CriarUI(nome, pai);
        Image img = obj.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = cor;
        Button botao = obj.AddComponent<Button>();
        ColorBlock cores = botao.colors;
        cores.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.35f);  // botão desligado fica esbatido
        botao.colors = cores;
        UnityEventTools.AddPersistentListener(botao.onClick, aoClicar);

        TMP_Text texto = CriarTexto("Texto", obj.transform, chave == null ? "Pausar" : "", 30f, Color.white, FontStyles.Normal, TextAlignmentOptions.Center);
        Ancorar(texto.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, -6f), new Vector2(0.5f, 0.5f));
        texto.raycastTarget = false;
        if (chave != null) texto.gameObject.AddComponent<TextoLocalizado>().chave = chave;
        return botao;
    }

    static TMP_Text CriarTexto(string nome, Transform pai, string texto, float tamanho, Color cor, FontStyles estilo, TextAlignmentOptions alinhamento)
    {
        GameObject obj = CriarUI(nome, pai);
        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        t.text = texto;
        t.fontSize = tamanho;
        t.color = cor;
        t.fontStyle = estilo;
        t.alignment = alinhamento;
        t.raycastTarget = false;
        return t;
    }

    static void Ancorar(RectTransform rt, Vector2 min, Vector2 max, Vector2 posicao, Vector2 tamanho, Vector2 pivot)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;
    }

    static GameObject CriarUI(string nome, Transform pai)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(pai, false);
        return obj;
    }

    // ---------------- Prefab ModoJogo ----------------

    // Junta o script VisitaGuiada (desligado: é o ModoJogoManager que o liga) ao prefab ModoJogo.
    static void JuntarAoModoJogo()
    {
        GameObject conteudo = PrefabUtility.LoadPrefabContents(CaminhoModoJogo);
        if (conteudo == null) { Debug.LogWarning("[Visita] Não encontrei " + CaminhoModoJogo + "."); return; }

        if (conteudo.GetComponent<VisitaGuiada>() == null)
        {
            VisitaGuiada visita = conteudo.AddComponent<VisitaGuiada>();
            visita.enabled = false;
            ModoJogoManager gestor = conteudo.GetComponent<ModoJogoManager>();
            if (gestor != null) gestor.visitaGuiada = visita;
            PrefabUtility.SaveAsPrefabAsset(conteudo, CaminhoModoJogo);
        }
        PrefabUtility.UnloadPrefabContents(conteudo);
    }

    // ---------------- Cena ----------------

    // Põe uma instância da interface na cena aberta, se ainda não houver, e grava a cena.
    static void ColocarNaCena(GameObject prefab)
    {
        if (Object.FindFirstObjectByType<VisitaGuiadaUI>(FindObjectsInactive.Include) != null) return;
        if (Object.FindFirstObjectByType<ModoJogoManager>(FindObjectsInactive.Include) == null) return;  // só na cena do jogo

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(inst, "Colocar VisitaGuiadaUI");
        EditorSceneManager.MarkSceneDirty(inst.scene);
        EditorSceneManager.SaveScene(inst.scene);
    }
}
