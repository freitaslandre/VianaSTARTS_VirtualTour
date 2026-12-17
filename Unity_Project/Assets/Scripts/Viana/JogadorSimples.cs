// ============================================================================
// JogadorSimples.cs
// Controlador de primeira pessoa provisório para andar pelo edifício.
//
// Como se liga ao Unity:
//   - Este script vai num GameObject chamado "Jogador".
//   - O "Jogador" tem um CharacterController (a "cápsula" que anda e bate nas paredes).
//   - A Main Camera é FILHA do "Jogador", a 1,6 m de altura (altura dos olhos).
//
// Ideia geral (o que acontece em cada frame, no Update):
//   1. Lê o rato  -> roda o corpo para os lados e inclina a câmara para cima/baixo.
//   2. Lê o teclado (W A S D) -> calcula para onde o jogador quer andar.
//   3. Aplica gravidade para o jogador ficar no chão.
//   4. Move o CharacterController, que respeita as colisões do modelo.
// ============================================================================

// "using" importa espaços de nomes: dizem ao C# onde procurar as classes que usamos.
using UnityEngine;              // classes base do Unity: MonoBehaviour, Vector3, Transform, Time, Cursor...
using UnityEngine.InputSystem;  // novo sistema de input do Unity: Keyboard, Mouse (o projeto usa só este)
using UnityEngine.InputSystem.Controls;  // TouchControl: cada dedo no ecrã
using UnityEngine.EventSystems; // EventSystem: sabe se o rato está por cima da interface

// Um "namespace" agrupa as nossas classes para não se confundirem com outras do mesmo nome.
namespace Viana
{
    /// <summary>
    /// Controlador de primeira pessoa PROVISÓRIO (até se importar o Starter Assets - First Person).
    /// Desktop: W A S D para andar, rato para olhar. Esc / P abrem o menu de pausa (MenuPausa), que liberta o cursor;
    /// se o cursor ficar livre (ex.: no browser), um clique no cenário volta a prendê-lo.
    /// Telemóvel (ModoToque.Ativo): joystick virtual e botão Saltar (ControlosToque) e arrastar o dedo
    /// na metade direita do ecrã para olhar.
    /// Requer um CharacterController e uma câmara filha (olhos a 1,6 m).
    /// </summary>
    // Este atributo obriga o Unity a garantir que existe um CharacterController no mesmo objeto.
    // Se o adicionares a um objeto sem ele, o Unity cria-o automaticamente.
    [RequireComponent(typeof(CharacterController))]
    // MonoBehaviour é a classe base de qualquer script que se põe num GameObject.
    // Dá-nos acesso aos métodos especiais Awake, OnEnable, Update, etc.
    public class JogadorSimples : MonoBehaviour
    {
        // ---------------- Campos públicos (aparecem no Inspector do Unity) ----------------

        // [Header] cria um título no Inspector; [Tooltip] mostra um texto de ajuda ao passar o rato.
        [Header("Movimento")]
        [Tooltip("Velocidade de caminhada em m/s (especificação: 1,5)")]
        public float velocidade = 7.5f;   // metros por segundo. O "f" indica que o número é float.
        public float gravidade = -9.81f;  // aceleração da gravidade (m/s²), negativa porque puxa para baixo (eixo Y)
        [Tooltip("Altura do salto em metros")]public float alturaSalto = 1.0f;

        [Header("Olhar")]
        [Tooltip("Já não é usado: o rato usa a sensibilidade das Definições (Definicoes.Sensibilidade)")]
        public float sensibilidade = 0.1f;  // mantido só para não perder o valor guardado na cena
        public float limiteVertical = 85f;  // impede de olhar para cima/baixo além de 85° (evita "virar de cabeça para baixo")
        [Tooltip("Multiplica a sensibilidade das Definições quando se arrasta o dedo no ecrã")]
        public float fatorToque = 1.5f;

        [Tooltip("Câmara do jogador (filha deste objeto)")]
        public Transform camara;  // Transform = posição/rotação/escala de um objeto. Aqui guardamos o da câmara.

        // ---------------- Campos privados (só este script os usa) ----------------

        CharacterController controlador;  // referência ao componente que move o jogador e deteta colisões
        float inclinacao;      // rotação vertical atual da câmara, em graus (positivo = olhar para baixo)
        float velocidadeQueda; // velocidade vertical acumulada pela gravidade (m/s); negativa = a cair
        int dedoOlhar = -1;    // id do dedo que está a rodar a câmara no telemóvel (-1 = nenhum)

        // ---------------- Métodos do Unity ----------------

        // Awake corre UMA vez, quando o objeto é criado (antes de tudo o resto).
        // Serve para preparar referências.
        void Awake()
        {
            // Vai buscar o CharacterController que está neste mesmo GameObject.
            controlador = GetComponent<CharacterController>();

            // Se ninguém arrastou a câmara no Inspector, usa a câmara principal da cena (tag MainCamera).
            if (camara == null && Camera.main != null)
                camara = Camera.main.transform;
        }

        // OnEnable corre sempre que o script é ativado (inclui o início do Play).
        // Prende o cursor ao centro do ecrã para o rato poder rodar a câmara à vontade.
        void OnEnable()
        {
            dedoOlhar = -1;
            PrenderCursor(!ModoToque.Ativo);  // no telemóvel não há cursor para prender
        }

        // OnDisable corre quando o script é desativado ou o Play termina.
        // Devolve o cursor ao utilizador, para ele poder clicar noutras janelas.
        void OnDisable()
        {
            PrenderCursor(false);
        }

        // Update corre UMA vez por frame (por exemplo 60 vezes por segundo).
        void Update()
        {
            // "current" é o teclado e o rato ligados ao computador. Podem ser null (ex.: num telemóvel não há teclado).
            // "current" é o teclado e o rato ligados ao computador. Podem ser null (ex.: num telemóvel não há teclado).
            Keyboard teclado = Keyboard.current;
            Mouse rato = Mouse.current;
            bool toque = ModoToque.Ativo;  // telemóvel: joystick, arrastar para olhar e botões no ecrã

            // Com o painel de um POI aberto (ou no frame em que acabou de fechar) este script não faz nada:
            // o POIManager é que manda no cursor e no Esc. Sem esta linha, o primeiro clique num botão
            // do painel voltava a prender o cursor e já não se conseguia clicar mais.
            if (POIManager.Instance != null && (POIManager.Instance.JanelaAberta || POIManager.Instance.FechouNesteFrame)) { dedoOlhar = -1; return; }
            // Com o menu de pausa aberto (ou no frame em que fechou) o jogador não anda nem olha.
            if (MenuPausa.Bloqueia) { dedoOlhar = -1; return; }

            // --- Cursor: o Esc agora abre a pausa (MenuPausa). Um clique no cenário volta a prender o cursor ---
            // wasPressedThisFrame é verdadeiro só no frame em que a tecla foi carregada (um "clique", não "mantido").
            // O POIManager corre ANTES deste script: se o clique abriu um POI, a linha acima já terminou o Update.
            // Um clique em cima de um botão do ecrã (lista, elevador) não prende o cursor,
            // senão o rato saltava para o centro e o botão não chegava a ser clicado.
            // No telemóvel não há cursor: nunca se prende.
            bool emCimaDaInterface = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!toque && rato != null && rato.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !emCimaDaInterface)
                PrenderCursor(true);

            // Guardamos se o cursor está preso. Só se olha com o rato quando está preso.
            bool cursorPreso = Cursor.lockState == CursorLockMode.Locked && !toque;

            // --- Olhar (dedo na metade direita do ecrã) ---
            if (toque) OlharComToque();
            else dedoOlhar = -1;

            // --- Olhar (rato) ---
            if (cursorPreso && rato != null)
            {
                // delta = quanto o rato se moveu neste frame, em pixels (x = direita/esquerda, y = cima/baixo).
                // O FiltroRato tira os picos que o browser envia com o ponteiro bloqueado e ignora os
                // primeiros frames depois de prender o cursor. NÃO se multiplica por Time.deltaTime:
                // os píxeis já são "deste frame", por isso a rotação é a mesma a qualquer FPS.
                // Multiplicamos pela sensibilidade das Definições (graus por píxel).
                Vector2 delta = FiltroRato.Delta(rato) * Definicoes.Sensibilidade;

                // Rodar o CORPO do jogador à volta do eixo Y (vertical): vira para a esquerda/direita.
                transform.Rotate(0f, delta.x, 0f);

                // Inclinar só a CÂMARA para cima/baixo. Subtrai-se porque mover o rato para cima
                // deve fazer olhar para cima (rotação negativa em X no Unity).
                // Mathf.Clamp limita o valor entre -limiteVertical e +limiteVertical.
                inclinacao = Mathf.Clamp(inclinacao - delta.y, -limiteVertical, limiteVertical);

                if (camara != null)
                    camara.localRotation = Quaternion.Euler(inclinacao, 0f, 0f);  // rotação local só no eixo X
            }

            // --- Andar (teclado) ---
            // "isPressed" é verdadeiro enquanto a tecla está carregada.
            // (cond ? 1f : 0f) devolve 1 se a tecla está carregada e 0 se não.
            // frente: W dá +1, S dá -1. lado: D dá +1, A dá -1.
            float frente = 0f, lado = 0f;
            if (teclado != null)
            {
                frente = (teclado.wKey.isPressed ? 1f : 0f) - (teclado.sKey.isPressed ? 1f : 0f);
                lado = (teclado.dKey.isPressed ? 1f : 0f) - (teclado.aKey.isPressed ? 1f : 0f);
            }

            // --- Andar (joystick do ecrã ou comando) ---
            // O joystick virtual (ControlosToque) é um OnScreenStick ligado a <Gamepad>/leftStick:
            // cria um "comando" virtual, e o seu stick esquerdo soma-se às teclas W A S D.
            // Um comando a sério também funciona.
            Gamepad comando = Gamepad.current;
            if (comando != null)
            {
                Vector2 stick = comando.leftStick.ReadValue();
                frente += stick.y;
                lado += stick.x;
            }

            // transform.forward e transform.right são as direções "para a frente" e "para a direita" do jogador.
            // Somamo-las para obter a direção do movimento no mundo.
            Vector3 direcao = transform.forward * frente + transform.right * lado;

            // Em diagonal (ex.: W + D) o comprimento do vetor seria 1,41. Normalizar põe-no a 1,
            // para andar na diagonal não ser mais rápido do que andar em frente.
            if (direcao.sqrMagnitude > 1f) direcao.Normalize();

            // --- Gravidade simples ---
            // Se está no chão e a "queda" ainda é negativa, fixa-a num valor pequeno (-2).
            // Isto mantém o CharacterController colado ao chão (senão isGrounded oscila).
            if (controlador.isGrounded && velocidadeQueda < 0f) velocidadeQueda = -2f;

            // Salto: só quando está no chão. v = raiz(altura * -2 * gravidade) dá a velocidade inicial
            // necessária para subir exatamente "alturaSalto" metros.
            // Espaço no teclado ou botão "Saltar" no ecrã (consome o toque mesmo no ar, para não saltar depois).
            bool saltar = (teclado != null && teclado.spaceKey.wasPressedThisFrame) | ControlosToque.ConsumirSalto();
            if (controlador.isGrounded && saltar)
                velocidadeQueda = Mathf.Sqrt(alturaSalto * -2f * gravidade);

            // Aceleração: velocidade += aceleração * tempo. Time.deltaTime é a duração do último frame (em segundos),
            // por isso o resultado é igual em computadores rápidos e lentos.
            velocidadeQueda += gravidade * Time.deltaTime;

            // Junta a velocidade horizontal (andar) com a vertical (gravidade): metros por segundo.
            Vector3 movimento = direcao * velocidade + Vector3.up * velocidadeQueda;

            // Move() desloca o jogador, mas PARA nas paredes e sobe/desce pequenos degraus (stepOffset).
            // Multiplicar por Time.deltaTime converte "metros por segundo" em "metros neste frame".
            controlador.Move(movimento * Time.deltaTime);
        }

        // Olhar com o dedo: um toque que COMEÇA na metade direita do ecrã, fora de botões e do joystick,
        // roda a câmara enquanto o dedo se arrasta. Só se segue um dedo de cada vez (o "dedoOlhar"),
        // para se poder andar com o joystick e olhar ao mesmo tempo.
        void OlharComToque()
        {
            Touchscreen ecra = Touchscreen.current;
            if (ecra == null) { dedoOlhar = -1; return; }

            Vector2 delta = Vector2.zero;
            bool dedoAindaNoEcra = false;
            foreach (TouchControl dedo in ecra.touches)
            {
                int id = dedo.touchId.ReadValue();
                if (dedoOlhar == -1 && dedo.press.wasPressedThisFrame)
                {
                    Vector2 pos = dedo.position.ReadValue();
                    if (pos.x >= Screen.width * 0.5f && !ControlosToque.SobreUI(pos)) dedoOlhar = id;
                }
                if (id == dedoOlhar && dedo.press.isPressed)
                {
                    dedoAindaNoEcra = true;
                    delta = dedo.delta.ReadValue();
                }
            }
            if (!dedoAindaNoEcra) { dedoOlhar = -1; return; }
            if (delta == Vector2.zero) return;

            // Graus = píxeis x sensibilidade das Definições x fator do toque. Divide-se pela altura do ecrã
            // (referência 1080) para o mesmo gesto rodar o mesmo em ecrãs com mais ou menos píxeis.
            float graus = Definicoes.Sensibilidade * fatorToque * (1080f / Mathf.Max(1, Screen.height));
            delta *= graus;
            transform.Rotate(0f, delta.x, 0f);  // dedo para a direita -> olha para a direita
            inclinacao = Mathf.Clamp(inclinacao - delta.y, -limiteVertical, limiteVertical);
            if (camara != null) camara.localRotation = Quaternion.Euler(inclinacao, 0f, 0f);
        }

        // Volta a câmara à horizontal (usado depois do teletransporte da lista de POIs).
        public void OlharEmFrente()
        {
            inclinacao = 0f;
            if (camara != null) camara.localRotation = Quaternion.identity;
        }

        // Método auxiliar: prende ou liberta o cursor.
        // "static" porque não usa nenhum campo deste objeto, só funções globais do Unity.
        static void PrenderCursor(bool prender)
        {
            // Locked = cursor fixo ao centro e invisível para movimento; None = cursor livre.
            Cursor.lockState = prender ? CursorLockMode.Locked : CursorLockMode.None;
            if (prender) FiltroRato.IgnorarProximosFrames();  // o 1.º movimento depois de prender pode ser um pico
            // Esconde o cursor quando está preso, mostra-o quando está livre.
            Cursor.visible = !prender;
        }
    }
}
