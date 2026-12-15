// ============================================================================
// CasaGiratoria.cs
// Faz a casa giratória rodar. O jogador aponta para a esfera junto à casa e clica:
// um clique põe a casa a rodar, outro clique pára-a.
//
// Como se liga ao Unity:
//   - Este script vai num objeto vazio chamado "CasaGiratoria".
//   - Esse objeto tem como filho uma esfera (o "botão" no cenário).
//   - No Inspector ligam-se: as peças que rodam, o anel fixo e a esfera.
//
// As peças do modelo têm a origem no ponto (0,0,0) do mundo e não no meio da casa.
// Por isso não basta mudar a rotação delas: usamos RotateAround, que roda uma peça
// à volta de um ponto à nossa escolha (o centro do anel).
// ============================================================================

using UnityEngine;
using UnityEngine.EventSystems;  // EventSystem: sabe se o rato está por cima da interface
using UnityEngine.InputSystem;   // Pointer: o rato (no computador) ou o toque (no telemóvel)

namespace Viana
{
    // Ordem -40: corre depois do POIManager (-50) e antes do JogadorSimples (0).
    // Assim o clique é lido antes de o jogador voltar a prender o cursor.
    [DefaultExecutionOrder(-40)]
    public class CasaGiratoria : MonoBehaviour
    {
        // ---------------- Campos que se ligam no Inspector ----------------

        [Header("Pecas que rodam (paredes e cobertura)")]
        public Transform[] partes;      // [] = lista: pode ter várias peças

        [Header("Anel fixo (serve para saber onde e o centro)")]
        public Renderer anel;           // Renderer = a parte visível de uma peça

        [Header("Botao no cenario (a esfera)")]
        public Collider marcador;       // Collider = a forma onde o clique pode acertar

        [Header("Valores ajustaveis [a confirmar]")]
        public float grausPorSegundo = 10f;     // 10 = uma volta em 36 segundos; negativo roda ao contrário
        public float distanciaParaClicar = 5f;  // metros (regra RN01: 5 m no exterior)

        // ---------------- Estado interno ----------------

        bool aRodar;          // verdadeiro enquanto a casa está a rodar
        Camera camara;        // a câmara principal
        Transform jogador;    // o jogador, para medir a distância

        // Start corre uma vez, no início do Play.
        void Start()
        {
            camara = Camera.main;

            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) jogador = obj.transform;

            // Se faltar alguma ligação, avisa na Consola e desliga o script.
            if (anel == null || marcador == null || partes == null || partes.Length == 0)
            {
                Debug.LogError("[CasaGiratoria] Falta ligar as partes, o anel ou o marcador no Inspector.", this);
                enabled = false;
            }
        }

        // Update corre uma vez por frame.
        void Update()
        {
            // Cada clique no marcador troca o estado: parado <-> a rodar.
            if (CliqueNoMarcador()) aRodar = !aRodar;

            if (!aRodar) return;

            Vector3 centro = anel.bounds.center;  // o centro do anel, no mundo

            // Time.deltaTime é a duração do último frame, por isso a velocidade é igual
            // em qualquer computador. Com um POI aberto o tempo pára e a casa também.
            float angulo = grausPorSegundo * Time.deltaTime;

            // Roda cada peça à volta do eixo vertical (Vector3.up) que passa no centro.
            foreach (Transform parte in partes)
                if (parte != null) parte.RotateAround(centro, Vector3.up, angulo);
        }

        // Devolve verdadeiro se neste frame o jogador clicou na esfera.
        bool CliqueNoMarcador()
        {
            // Se há uma janela de POI aberta (ou acabou de fechar), o clique é dela.
            POIManager pois = POIManager.Instance;
            if (pois != null && (pois.JanelaAberta || pois.FechouNesteFrame)) return false;
            if (MenuPausa.Bloqueia) return false;  // menu de pausa aberto

            Pointer ponteiro = Pointer.current;
            if (ponteiro == null || !ponteiro.press.wasPressedThisFrame) return false;

            // Cursor preso: aponta-se com a mira (centro do ecrã). Cursor livre ou toque: posição do ponteiro.
            bool cursorPreso = Cursor.lockState == CursorLockMode.Locked && !Application.isMobilePlatform;

            // Um clique em cima de um botão da interface não conta.
            if (!cursorPreso && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;

            // O jogador está suficientemente perto? (distância na horizontal)
            if (camara == null || jogador == null) return false;
            Vector3 distancia = jogador.position - marcador.transform.position;
            distancia.y = 0f;
            if (distancia.magnitude > distanciaParaClicar) return false;

            Vector2 posicao = cursorPreso
                ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
                : ponteiro.position.ReadValue();

            // Dispara um raio desde a câmara e vê, do mais perto ao mais longe, em que acerta.
            Ray raio = camara.ScreenPointToRay(posicao);
            RaycastHit[] acertos = Physics.RaycastAll(raio, 100f, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(acertos, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit acerto in acertos)
            {
                if (acerto.collider == marcador) return true;  // acertou na esfera
                // O próprio jogador e as zonas invisíveis (triggers) não tapam a vista.
                if (acerto.collider.CompareTag("Player") || acerto.collider.isTrigger) continue;
                return false;  // há uma parede à frente
            }
            return false;
        }
    }
}
