// ============================================================================
// VisitaGuiadaUI.cs
// A INTERFACE da Visita Guiada (ecrã E07): a barra no fundo do ecrã com os botões
// Anterior, Pausar/Retomar, Seguinte e Sair, o texto "Paragem 2 de 4" com o nome
// do POI, e a janela "Visita concluída" (Recomeçar / Exploração Livre).
//
// Como se liga ao Unity:
//   - Está no prefab Assets/Prefabs/VisitaGuiadaUI.prefab (há UMA instância na SampleScene),
//     criado pelo menu Viana > Visita Guiada > Criar prefab da interface (ver Editor/VisitaGuiadaCriador.cs).
//   - O prefab tem o seu próprio Canvas, por cima do Canvas principal, e começa escondido.
//   - Os botões chamam as funções públicas daqui (OnClick), que passam o pedido à VisitaGuiada.
//   - Os textos fixos usam o TextoLocalizado; os que mudam (progresso, Pausar/Retomar) são escritos aqui.
//
// Este script só mostra e esconde coisas: a lógica da visita está toda na VisitaGuiada.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;  // Button

namespace Viana
{
    public class VisitaGuiadaUI : MonoBehaviour
    {
        [Header("Barra inferior")]
        public GameObject barraRaiz;        // a barra inteira (mostra-se durante a visita)
        public TMP_Text progressoTexto;     // "Paragem 2 de 4"
        public TMP_Text nomeTexto;          // nome da paragem (título do POI)
        public TMP_Text pausarTexto;        // texto do botão Pausar/Retomar
        public Button botaoAnterior;
        public Button botaoPausar;
        public Button botaoSeguinte;

        [Header("Fim da visita")]
        public GameObject fimRaiz;          // janela "Visita concluída"

        [Tooltip("Visita a que os botões dão ordens (vazio = procura na cena)")]
        public VisitaGuiada visita;

        // Valores mostrados agora (guardados para se poderem reescrever se o idioma mudar).
        int numero, total;
        string nome = "";
        bool pausado;

        void Awake()
        {
            if (visita == null) visita = FindFirstObjectByType<VisitaGuiada>(FindObjectsInactive.Include);
            if (barraRaiz != null) barraRaiz.SetActive(false);
            if (fimRaiz != null) fimRaiz.SetActive(false);
        }

        void OnEnable() { Definicoes.AoMudar += Escrever; }
        void OnDisable() { Definicoes.AoMudar -= Escrever; }

        // ---------- Chamadas pela VisitaGuiada ----------

        // Mostra ou esconde tudo (a barra aparece; a janela do fim fica sempre escondida).
        public void Mostrar(bool mostrar)
        {
            if (barraRaiz != null) barraRaiz.SetActive(mostrar);
            if (fimRaiz != null) fimRaiz.SetActive(false);
        }

        // Mostra a janela "Visita concluída" no lugar da barra (ou volta à barra).
        public void MostrarFim(bool fim)
        {
            if (barraRaiz != null) barraRaiz.SetActive(!fim);
            if (fimRaiz != null) fimRaiz.SetActive(fim);
        }

        // Atualiza o progresso: "Paragem numero de total" e o nome da paragem.
        // Também liga/desliga os botões que não fazem sentido (ex.: Anterior na primeira paragem).
        public void AtualizarProgresso(int numero, int total, string nome)
        {
            this.numero = numero;
            this.total = total;
            this.nome = nome ?? "";
            if (botaoAnterior != null) botaoAnterior.interactable = numero > 1;
            Escrever();
        }

        // Troca o texto do botão entre "Pausar" e "Retomar".
        public void AtualizarPausa(bool pausado)
        {
            this.pausado = pausado;
            Escrever();
        }

        // Pode o botão Pausar ser usado? (só faz sentido durante a deslocação entre paragens)
        public void PausaDisponivel(bool disponivel)
        {
            if (botaoPausar != null) botaoPausar.interactable = disponivel;
        }

        // Escreve os textos que mudam, no idioma atual.
        void Escrever()
        {
            if (progressoTexto != null) progressoTexto.text = string.Format(Textos.Obter("visita.progresso"), numero, total);
            if (nomeTexto != null) nomeTexto.text = nome;
            if (pausarTexto != null) pausarTexto.text = Textos.Obter(pausado ? "visita.retomar" : "visita.pausar");
        }

        // ---------- Ligar ao OnClick dos botões ----------

        public void Anterior() { if (visita != null) visita.Anterior(); }
        public void PausarRetomar() { if (visita != null) visita.PausarRetomar(); }
        public void Seguinte() { if (visita != null) visita.Seguinte(); }
        public void Sair() { if (visita != null) visita.Sair(); }
        public void Recomecar() { if (visita != null) visita.Recomecar(); }
        public void ExploracaoLivre() { if (visita != null) visita.Sair(); }
    }
}
