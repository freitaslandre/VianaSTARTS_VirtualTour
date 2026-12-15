// ============================================================================
// Elevador.cs
// Faz a cabine do elevador subir e descer entre o piso 0 e o piso 1.
//
// Como se usa no jogo:
//   - Dentro da cabine, a tecla E (ou o botão no ecrã) leva ao outro piso.
//   - Fora, junto à porta, a mesma tecla CHAMA a cabine se ela estiver no outro piso.
//
// Como se liga ao Unity (objeto "Elevador"):
//   - "Cabine": o grupo com o chão, o teto e as paredes baixas (é o que se move).
//   - "PortaPiso0" e "PortaPiso1": barreiras invisíveis na boca do poço. Cada uma só
//     está ligada quando a cabine NÃO está nesse piso, para o jogador não cair.
//
// O objeto "Elevador" está no centro do poço, sem rotação, e a porta fica do lado -Z.
// ============================================================================

using TMPro;                    // TMP_Text: o texto do botão no ecrã
using UnityEngine;
using UnityEngine.InputSystem;  // Keyboard: a tecla E

namespace Viana
{
    // Ordem 50: corre DEPOIS do JogadorSimples (ordem 0). Assim, durante a viagem,
    // é este script que tem a última palavra sobre a posição do jogador.
    [DefaultExecutionOrder(50)]
    public class Elevador : MonoBehaviour
    {
        // O elevador que neste momento se pode usar (subir, descer ou chamar), ou null.
        // O botão "Usar" dos ControlosToque chama Disponivel.Usar(), como a tecla E.
        public static Elevador Disponivel { get; private set; }

        // ---------------- Campos que se ligam no Inspector ----------------

        [Header("Pecas do elevador")]
        public Transform cabine;       // o grupo que sobe e desce
        public GameObject portaPiso0;  // barreira invisível no piso 0
        public GameObject portaPiso1;  // barreira invisível no piso 1

        [Header("Alturas (metros)")]
        public float alturaCabinePiso0 = 0f;    // posição Y da cabine no piso 0
        public float alturaCabinePiso1 = 4.4f;  // posição Y da cabine no piso 1
        public float espessuraChao = 0.1f;      // grossura do chão da cabine

        [Header("Movimento [a confirmar]")]
        public float velocidade = 1.5f;           // metros por segundo
        public float distanciaParaChamar = 2.5f;  // a que distância da porta se pode chamar

        [Header("Botao no ecra")]
        public GameObject botaoRaiz;  // o botão (só aparece quando se pode usar o elevador)
        public TMP_Text botaoTexto;

        // ---------------- Estado interno ----------------

        float destino;                    // altura para onde a cabine vai
        bool aMover;                      // verdadeiro durante a viagem
        Transform jogador;
        CharacterController controlador;  // a "cápsula" do jogador

        void Start()
        {
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null)
            {
                jogador = obj.transform;
                controlador = obj.GetComponent<CharacterController>();
            }

            if (cabine == null || jogador == null || controlador == null)
            {
                Debug.LogError("[Elevador] Falta ligar a cabine no Inspector ou não há jogador com a tag Player.", this);
                enabled = false;
                return;
            }

            destino = cabine.localPosition.y;
            AtualizarPortas();
            MostrarBotao(null);
        }

        void Update()
        {
            // Com uma janela aberta (POI ou lista) o elevador não faz nada.
            if (POIManager.Instance != null && POIManager.Instance.JanelaAberta) { MostrarBotao(null); return; }
            if (MenuPausa.Bloqueia) return;  // menu de pausa aberto: a tecla E não faz nada

            if (aMover) { MostrarBotao(null); Mover(); return; }

            // Na Visita Guiada e na Navegação por Setas o elevador não se usa à mão.
            if (ModoJogoManager.Instance != null && ModoJogoManager.Instance.ModoAtual != ModoJogo.ExploracaoLivre) { MostrarBotao(null); return; }

            // Há alguma coisa a fazer? (subir, descer, chamar ou nada)
            float novoDestino;
            string acao = AcaoPossivel(out novoDestino);
            MostrarBotao(acao);

            Keyboard teclado = Keyboard.current;
            if (acao != null && teclado != null && teclado.eKey.wasPressedThisFrame) Usar();
        }

        // Chamado pela tecla E ou pelo OnClick do botão no ecrã.
        public void Usar()
        {
            if (aMover) return;

            float novoDestino;
            if (AcaoPossivel(out novoDestino) == null) return;

            destino = novoDestino;
            aMover = true;
            AtualizarPortas();  // fecha as duas portas durante a viagem
        }

        // ---------------- Auxiliares ----------------

        // A cabine está no piso 1? (acima do meio do percurso)
        bool CabineNoPiso1()
        {
            return cabine.localPosition.y > (alturaCabinePiso0 + alturaCabinePiso1) * 0.5f;
        }

        // O jogador está dentro da cabine? Mede-se em relação ao centro da cabine.
        bool JogadorNaCabine()
        {
            Vector3 p = jogador.position - cabine.position;
            return Mathf.Abs(p.x) < 0.55f && p.z > -0.75f && p.z < 0.55f && p.y > -0.5f && p.y < 2f;
        }

        // Devolve a chave do texto da ação possível (ou null) e o destino correspondente.
        string AcaoPossivel(out float novoDestino)
        {
            bool noPiso1 = CabineNoPiso1();
            novoDestino = noPiso1 ? alturaCabinePiso0 : alturaCabinePiso1;  // o outro piso

            // 1) Dentro da cabine: ir para o outro piso.
            if (JogadorNaCabine()) return noPiso1 ? "elevador.descer" : "elevador.subir";

            // 2) Fora, junto à porta: chamar a cabine se estiver no outro piso.
            Vector3 porta = transform.position + new Vector3(0f, 0f, -0.9f);
            Vector3 d = jogador.position - porta;
            float alturaJogador = jogador.position.y - transform.position.y;
            d.y = 0f;
            if (d.magnitude > distanciaParaChamar) return null;

            bool jogadorNoPiso0 = Mathf.Abs(alturaJogador - (alturaCabinePiso0 + espessuraChao)) < 1f;
            bool jogadorNoPiso1 = Mathf.Abs(alturaJogador - (alturaCabinePiso1 + espessuraChao)) < 1f;

            if (jogadorNoPiso0 && noPiso1) { novoDestino = alturaCabinePiso0; return "elevador.chamar"; }
            if (jogadorNoPiso1 && !noPiso1) { novoDestino = alturaCabinePiso1; return "elevador.chamar"; }
            return null;
        }

        // Um passo da viagem (um frame).
        void Mover()
        {
            // Decide ANTES de mexer a cabine se o jogador vai lá dentro.
            bool levaJogador = JogadorNaCabine();

            Vector3 pos = cabine.localPosition;
            // MoveTowards aproxima do destino sem o ultrapassar.
            pos.y = Mathf.MoveTowards(pos.y, destino, velocidade * Time.deltaTime);
            cabine.localPosition = pos;
            Physics.SyncTransforms();  // avisa já a física de que o chão mudou de sítio

            if (levaJogador)
            {
                // Põe o jogador em cima do chão da cabine e não o deixa sair a meio da viagem.
                Vector3 p = jogador.position;
                p.x = Mathf.Clamp(p.x, cabine.position.x - 0.2f, cabine.position.x + 0.2f);
                p.z = Mathf.Clamp(p.z, cabine.position.z - 0.2f, cabine.position.z + 0.2f);
                p.y = cabine.position.y + espessuraChao + 0.02f;

                // Um CharacterController ignora mudanças diretas de posição: desliga-se um instante.
                controlador.enabled = false;
                jogador.position = p;
                controlador.enabled = true;
            }

            if (Mathf.Approximately(pos.y, destino))
            {
                aMover = false;
                AtualizarPortas();  // abre a porta do piso onde chegou
            }
        }

        // Liga a barreira dos pisos onde a cabine não está (as duas durante a viagem).
        void AtualizarPortas()
        {
            bool noPiso1 = CabineNoPiso1();
            if (portaPiso0 != null) portaPiso0.SetActive(aMover || noPiso1);
            if (portaPiso1 != null) portaPiso1.SetActive(aMover || !noPiso1);
        }

        // Mostra o botão com o texto da ação, ou esconde-o (acao = null).
        // Também diz aos ControlosToque se este elevador pode ser usado (botão "Usar" no telemóvel).
        void MostrarBotao(string acao)
        {
            if (acao != null) Disponivel = this;
            else if (Disponivel == this) Disponivel = null;

            if (botaoRaiz == null) return;
            botaoRaiz.SetActive(acao != null);
            // No telemóvel não há tecla E: mostra só a ação.
            string tecla = ModoToque.Ativo ? "" : "E  -  ";
            if (acao != null && botaoTexto != null) botaoTexto.text = tecla + Textos.Obter(acao);
        }

        void OnDisable()
        {
            if (Disponivel == this) Disponivel = null;
        }
    }
}
