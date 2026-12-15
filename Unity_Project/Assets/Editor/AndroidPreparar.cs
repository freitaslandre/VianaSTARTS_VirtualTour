// ============================================================================
// AndroidPreparar.cs  (Editor)
// Menu Viana > Android > Preparar cenas e prefabs.
// Faz as alterações de cenas/prefabs da versão Android (RF2). Pode correr-se
// várias vezes: o que já estiver feito não se repete.
//   1. PainelDefinicoes (cena MenuInicial e cópia no prefab MenuPausa): linha
//      "Contador de FPS" com os botões Ligado / Desligado.
//   2. AreaSegura nos elementos encostados aos cantos/bordas do ecrã:
//      BotaoPausa (MenuPausa), Painel (Minimapa), Barra (VisitaGuiadaUI) e, na
//      SampleScene, BotaoLista, Progresso e BotaoElevador.
//   3. SampleScene: objeto "ControlosToque" (joystick e botões do telemóvel).
// ============================================================================

using UnityEditor;
using UnityEditor.Events;            // UnityEventTools: ligar OnClick por código
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Viana;

public static class AndroidPreparar
{
    const string CenaMenu = "Assets/Scenes/MenuInicial.unity";
    const string CenaJogo = "Assets/Scenes/SampleScene.unity";
    const string PrefabPausa = "Assets/Prefabs/MenuPausa.prefab";
    const string PrefabMinimapa = "Assets/Prefabs/Minimapa.prefab";
    const string PrefabVisita = "Assets/Prefabs/VisitaGuiadaUI.prefab";

    [MenuItem("Viana/Android/Preparar cenas e prefabs")]
    public static void Preparar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string cenaAberta = SceneManager.GetActiveScene().path;

        // --- Prefabs ---
        EditarPrefab(PrefabPausa, raiz =>
        {
            AdicionarAreaSegura(raiz.transform, "BotaoPausa");
            PainelDefinicoes p = raiz.GetComponentInChildren<PainelDefinicoes>(true);
            if (p != null) AdicionarLinhaFPS(p);
        });
        EditarPrefab(PrefabMinimapa, raiz => AdicionarAreaSegura(raiz.transform, "Painel"));
        EditarPrefab(PrefabVisita, raiz => AdicionarAreaSegura(raiz.transform, "Barra"));

        // --- Cena MenuInicial ---
        Scene menu = EditorSceneManager.OpenScene(CenaMenu, OpenSceneMode.Single);
        foreach (GameObject g in menu.GetRootGameObjects())
            foreach (PainelDefinicoes p in g.GetComponentsInChildren<PainelDefinicoes>(true))
                AdicionarLinhaFPS(p);
        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);

        // --- Cena do jogo ---
        Scene jogo = EditorSceneManager.OpenScene(CenaJogo, OpenSceneMode.Single);
        foreach (GameObject g in jogo.GetRootGameObjects())
        {
            if (g.GetComponent<Canvas>() == null || g.name != "Canvas") continue;
            AdicionarAreaSegura(g.transform, "BotaoLista");
            AdicionarAreaSegura(g.transform, "Progresso");
            AdicionarAreaSegura(g.transform, "BotaoElevador");
        }
        if (Object.FindFirstObjectByType<ControlosToque>(FindObjectsInactive.Include) == null)
        {
            GameObject obj = new GameObject("ControlosToque");
            obj.AddComponent<ControlosToque>();
            SceneManager.MoveGameObjectToScene(obj, jogo);
            Debug.Log("[Android] Criado o objeto ControlosToque na SampleScene.");
        }
        EditorSceneManager.MarkSceneDirty(jogo);
        EditorSceneManager.SaveScene(jogo);

        if (!string.IsNullOrEmpty(cenaAberta) && cenaAberta != CenaJogo)
            EditorSceneManager.OpenScene(cenaAberta, OpenSceneMode.Single);
        Debug.Log("[Android] Cenas e prefabs preparados.");
    }

    static void EditarPrefab(string caminho, System.Action<GameObject> editar)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(caminho);
        try
        {
            editar(raiz);
            PrefabUtility.SaveAsPrefabAsset(raiz, caminho);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    // Põe uma AreaSegura no elemento "nome", filho de um Canvas raiz dentro de "pai" (se ainda não tiver).
    static void AdicionarAreaSegura(Transform pai, string nome)
    {
        Transform t = ProcurarFilho(pai, nome);
        if (t == null) { Debug.LogWarning("[Android] Não encontrei " + pai.name + "/" + nome); return; }
        if (t.GetComponent<AreaSegura>() == null) t.gameObject.AddComponent<AreaSegura>();
    }

    // Procura "nome" nos descendentes de "pai" cujo pai é um Canvas raiz (o que ocupa o ecrã todo).
    static Transform ProcurarFilho(Transform pai, string nome)
    {
        foreach (Canvas c in pai.GetComponentsInChildren<Canvas>(true))
        {
            if (!c.isRootCanvas) continue;
            Transform t = c.transform.Find(nome);
            if (t != null) return t;
        }
        return null;
    }

    // Copia a linha do idioma (rótulo + 2 botões) e transforma-a na linha do contador de FPS.
    static void AdicionarLinhaFPS(PainelDefinicoes painel)
    {
        Transform janela = painel.transform.Find("Janela");
        if (janela == null) { Debug.LogWarning("[Android] PainelDefinicoes sem Janela."); return; }

        Transform modelo = janela.Find("LinhaIdioma");
        Transform sens = janela.Find("LinhaSensibilidade");
        Transform linha = janela.Find("LinhaFPS");
        if (linha == null)
        {
            if (modelo == null) { Debug.LogWarning("[Android] Falta a LinhaIdioma."); return; }
            linha = Object.Instantiate(modelo.gameObject, janela).transform;
            linha.name = "LinhaFPS";
            linha.SetSiblingIndex(sens != null ? sens.GetSiblingIndex() + 1 : modelo.GetSiblingIndex() + 1);

            // A janela cresce a altura de uma linha (mais o espaço entre linhas).
            RectTransform rj = (RectTransform)janela;
            LayoutElement le = modelo.GetComponent<LayoutElement>();
            VerticalLayoutGroup vl = janela.GetComponent<VerticalLayoutGroup>();
            float alturaLinha = le != null && le.preferredHeight > 0 ? le.preferredHeight : ((RectTransform)modelo).sizeDelta.y;
            rj.sizeDelta += new Vector2(0f, alturaLinha + (vl != null ? vl.spacing : 0f));
        }

        Transform rotulo = linha.Find("Rotulo");
        if (rotulo != null) rotulo.GetComponent<TextoLocalizado>().chave = "def.fps";

        Button ligado = PrepararBotao(linha, "BotaoPT", "BotaoFPSLigado", "def.ligado");
        Button desligado = PrepararBotao(linha, "BotaoEN", "BotaoFPSDesligado", "def.desligado");
        if (ligado == null) ligado = linha.Find("BotaoFPSLigado").GetComponent<Button>();
        if (desligado == null) desligado = linha.Find("BotaoFPSDesligado").GetComponent<Button>();

        LigarClique(ligado, painel, true);
        LigarClique(desligado, painel, false);

        painel.botaoFPSLigado = ligado;
        painel.botaoFPSDesligado = desligado;
        EditorUtility.SetDirty(painel);
    }

    // Renomeia um botão copiado e põe-lhe o texto localizado (o texto PT/EN original não tinha chave).
    static Button PrepararBotao(Transform linha, string nomeAntigo, string nomeNovo, string chave)
    {
        Transform b = linha.Find(nomeAntigo);
        if (b == null) return null;
        b.name = nomeNovo;
        Transform t = b.GetChild(0);
        TextoLocalizado tl = t.GetComponent<TextoLocalizado>();
        if (tl == null) tl = t.gameObject.AddComponent<TextoLocalizado>();
        tl.chave = chave;
        TMPro.TMP_Text texto = t.GetComponent<TMPro.TMP_Text>();
        if (texto != null) texto.text = Textos.Obter(chave);
        return b.GetComponent<Button>();
    }

    // Apaga os OnClick copiados (EscolherIdioma) e liga ao EscolherFPS(valor).
    static void LigarClique(Button botao, PainelDefinicoes painel, bool valor)
    {
        for (int i = botao.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(botao.onClick, i);
        UnityEventTools.AddBoolPersistentListener(botao.onClick, painel.EscolherFPS, valor);
        EditorUtility.SetDirty(botao);
    }
}
