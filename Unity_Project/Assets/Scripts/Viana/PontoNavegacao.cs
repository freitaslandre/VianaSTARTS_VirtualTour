// ============================================================================
// PontoNavegacao.cs
// Um PONTO da rede de navegação por setas (estilo Google Street View).
// O jogador "salta" de ponto em ponto: em cada ponto aparecem setas no chão,
// uma por cada vizinho.
//
// Como se liga ao Unity:
//   - Cada ponto é um GameObject vazio, filho do objeto "PontosNavegacao" (ver RedeNavegacao).
//   - A posição do objeto é a posição dos PÉS do jogador nesse ponto (no chão).
//   - Os pontos são criados pelo menu Viana > Navegação > Gerar rede (ver Editor/RedeNavegacaoEditor.cs),
//     mas podem mover-se e ligar-se à mão no Inspector.
//
// Na janela Scene vê-se uma esfera em cada ponto (laranja nos pontos junto a um POI)
// e uma linha até cada vizinho.
// ============================================================================

using System.Collections.Generic;  // List: lista de vizinhos
using UnityEngine;

namespace Viana
{
    public class PontoNavegacao : MonoBehaviour
    {
        [Tooltip("Identificador do ponto (ex.: N042). Só serve para nos orientarmos.")]
        public string id;

        [Tooltip("Pontos para onde se pode ir a partir deste (uma seta por cada um). " +
                 "As ligações devem ser nos dois sentidos: o Validar avisa se não forem.")]
        public List<PontoNavegacao> vizinhos = new List<PontoNavegacao>();

        [Tooltip("Id do POI junto a este ponto (ex.: P04). Vazio = ponto normal.")]
        public string poiId;

        [Tooltip("Rotação sugerida da câmara ao chegar aqui: X = inclinação (graus, positivo = para baixo), Y = direção (graus).")]
        public Vector2 rotacaoInicial;

        // Verdadeiro se este ponto está junto a um POI.
        public bool TemPoi { get { return !string.IsNullOrEmpty(poiId); } }

        // ---------------- Gizmos (só no Editor) ----------------

        static readonly Color corNormal = new Color(0.2f, 0.8f, 1f, 0.9f);  // azul claro
        static readonly Color corPoi = new Color(1f, 0.55f, 0.1f, 1f);      // laranja
        static readonly Color corLigacao = new Color(0.2f, 1f, 0.4f, 0.7f); // verde

        void OnDrawGizmos()
        {
            Vector3 p = transform.position + Vector3.up * 0.1f;  // um pouco acima do chão, para se ver

            Gizmos.color = TemPoi ? corPoi : corNormal;
            Gizmos.DrawSphere(p, TemPoi ? 0.35f : 0.22f);

            // Linhas até aos vizinhos. Cada ligação é desenhada pelos dois pontos, mas fica igual.
            Gizmos.color = corLigacao;
            if (vizinhos == null) return;
            foreach (PontoNavegacao v in vizinhos)
                if (v != null) Gizmos.DrawLine(p, v.transform.position + Vector3.up * 0.1f);
        }

        // Com o ponto selecionado: seta amarela com a direção inicial sugerida da câmara.
        void OnDrawGizmosSelected()
        {
            Vector3 olhos = transform.position + Vector3.up * 1.6f;
            Vector3 dir = Quaternion.Euler(rotacaoInicial.x, rotacaoInicial.y, 0f) * Vector3.forward;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(olhos, olhos + dir * 1.5f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.45f);
        }
    }
}
