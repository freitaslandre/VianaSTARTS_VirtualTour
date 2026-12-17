// ============================================================================
// ListaPOIs.cs
// O menu dos pontos de interesse (RF03): lista os POIs por tema, marca os já
// visitados e, ao clicar num, leva o jogador para junto dele (teletransporte).
//
// Abre-se com a tecla L ou com o botão no canto do ecrã. Fecha-se com L, Esc
// ou o botão "Fechar".
//
// A lista é construída por código a partir dos POIs que existem na cena: se se
// acrescentar um POI, aparece aqui sozinho. Para isso há dois "moldes" escondidos
// (um título de tema e um botão), que o script copia as vezes que forem precisas.
//
// Cada POI tem um filho chamado "Chegada": é o sítio onde o jogador aparece.
// ============================================================================

using System.Collections.Generic;  // List
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;     // Keyboard: teclas L e Esc
using UnityEngine.UI;              // Button

namespace Viana
{
    // Ordem -45: depois do POIManager (-50) e antes do JogadorSimples (0).
    [DefaultExecutionOrder(-45)]
    public class ListaPOIs : MonoBehaviour
    {
        // ---------------- Campos que se ligam no Inspector ----------------

        [Header("Janela da lista")]
        public GameObject painel;        // a janela inteira
        public RectTransform conteudo;   // onde se põem as linhas (dentro da zona que faz scroll)
        public TMP_Text modeloTema;      // molde de um título de tema (escondido)
        public Button modeloPOI;         // molde de um botão de POI (escondido)

        [Header("Botao para abrir (canto do ecra)")]
        public GameObject botaoAbrir;

        [Header("Cores")]
        public Color corPorVisitar = Color.white;
        public Color corVisitado = new Color(0.55f, 0.95f, 0.6f);

        bool cursorEstavaPreso;  // para repor o cursor ao fechar

        public bool Aberta { get { return painel != null && painel.activeSelf; } }

        void Start()
        {
            if (painel != null) painel.SetActive(false);
        }

        void Update()
        {
            // O botão de abrir só aparece quando não há nenhuma janela.
            bool haJanela = POIManager.Instance != null && POIManager.Instance.JanelaAberta;
            if (botaoAbrir != null) botaoAbrir.SetActive(!haJanela);

            // Com o menu de pausa aberto (ou no frame em que fechou), a tecla L não faz nada.
            if (MenuPausa.Bloqueia) return;

            Keyboard teclado = Keyboard.current;
            if (teclado == null) return;

            if (teclado.lKey.wasPressedThisFrame) { if (Aberta) Fechar(); else Abrir(); }
            else if (Aberta && teclado.escapeKey.wasPressedThisFrame) Fechar();
        }

        // ---------------- Ligar ao OnClick dos botões ----------------

        public void Abrir()
        {
            if (painel == null || Aberta) return;
            // Se está aberto um cartão ou painel de POI, não se abre a lista por cima.
            if (POIManager.Instance != null && POIManager.Instance.JanelaAberta) return;

            Construir();
            painel.SetActive(true);
            if (POIManager.Instance != null) POIManager.Instance.DefinirListaAberta(true);

            Time.timeScale = 0f;  // RN02: com uma janela aberta o jogo pára
            cursorEstavaPreso = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Fechar()
        {
            if (!Aberta) return;

            painel.SetActive(false);
            if (POIManager.Instance != null) POIManager.Instance.DefinirListaAberta(false);
            Time.timeScale = 1f;

            if (cursorEstavaPreso && !ModoToque.Ativo)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                FiltroRato.IgnorarProximosFrames();  // o 1.º movimento depois de prender pode ser um pico
            }
        }

        // ---------------- Construir a lista ----------------

        void Construir()
        {
            // Apaga as linhas da vez anterior (os textos e os "visitados" podem ter mudado).
            for (int i = conteudo.childCount - 1; i >= 0; i--) Destroy(conteudo.GetChild(i).gameObject);

            // Todos os POIs da cena que têm dados, ordenados pelo id (P01, P02...).
            List<POITrigger> pois = new List<POITrigger>();
            foreach (POITrigger p in FindObjectsByType<POITrigger>(FindObjectsSortMode.None))
                if (p.dados != null) pois.Add(p);
            pois.Sort((a, b) => string.CompareOrdinal(a.dados.id, b.dados.id));

            // Os temas, pela ordem em que aparecem.
            List<string> temas = new List<string>();
            foreach (POITrigger p in pois)
            {
                string chave = ChaveTema(p.dados.tema);
                if (!temas.Contains(chave)) temas.Add(chave);
            }

            foreach (string chave in temas)
            {
                // Instantiate copia o molde; o molde está desligado, por isso liga-se a cópia.
                TMP_Text titulo = Instantiate(modeloTema, conteudo);
                titulo.text = Textos.Obter("tema." + chave);
                titulo.gameObject.SetActive(true);

                foreach (POITrigger p in pois)
                    if (ChaveTema(p.dados.tema) == chave) CriarLinha(p);
            }
        }

        // Cria o botão de um POI.
        void CriarLinha(POITrigger poi)
        {
            Button botao = Instantiate(modeloPOI, conteudo);
            bool visitado = POIManager.Instance != null && POIManager.Instance.FoiVisitado(poi.dados.id);

            TMP_Text texto = botao.GetComponentInChildren<TMP_Text>();
            texto.text = poi.dados.id + "   " + poi.dados.titulo + (visitado ? "   (" + Textos.Obter("lista.visitado") + ")" : "");
            texto.color = visitado ? corVisitado : corPorVisitar;

            botao.onClick.AddListener(() => IrPara(poi));  // o que acontece ao clicar nesta linha
            botao.gameObject.SetActive(true);
        }

        // O nome do tema vem em português ou inglês, completo ou curto. Passa-o a uma só chave.
        static string ChaveTema(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return "programa";
            if (nome.StartsWith("Arquitetura") || nome.StartsWith("Architecture")) return "arquitetura";
            if (nome.StartsWith("Solu") || nome.StartsWith("Construct") || nome.StartsWith("Constru")) return "construtivas";
            if (nome.StartsWith("Inova") || nome.StartsWith("Innovation")) return "inovacao";
            return "programa";
        }

        // ---------------- Teletransporte ----------------

        void IrPara(POITrigger poi)
        {
            Fechar();

            Transform chegada = poi.transform.Find("Chegada");
            GameObject jogador = GameObject.FindGameObjectWithTag("Player");
            if (chegada == null || jogador == null)
            {
                Debug.LogWarning("[ListaPOIs] " + poi.name + " não tem o filho 'Chegada'.", poi);
                return;
            }

            // Na Visita Guiada ou na Navegação por Setas é outro script que move o jogador.
            // Por isso, escolher um ponto na lista passa primeiro para a Exploração Livre.
            ModoJogoManager modos = ModoJogoManager.Instance;
            if (modos != null && modos.ModoAtual != ModoJogo.ExploracaoLivre) modos.MudarModo(ModoJogo.ExploracaoLivre);

            // Um CharacterController ignora mudanças diretas de posição: desliga-se um instante.
            CharacterController controlador = jogador.GetComponent<CharacterController>();
            if (controlador != null) controlador.enabled = false;
            jogador.transform.position = chegada.position;
            jogador.transform.rotation = Quaternion.Euler(0f, chegada.eulerAngles.y, 0f);  // virado para o POI
            if (controlador != null) controlador.enabled = true;

            JogadorSimples movimento = jogador.GetComponent<JogadorSimples>();
            if (movimento != null) movimento.OlharEmFrente();
        }
    }
}
