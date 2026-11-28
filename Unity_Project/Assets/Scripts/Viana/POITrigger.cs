// ============================================================================
// POITrigger.cs
// A "zona" de um POI no mundo. Quando o jogador entra nela, avisa o POIManager.
//
// Como se usa no Unity:
//   1. Cria um GameObject vazio na posição do POI (ex.: "POI_P04").
//   2. Adiciona-lhe este script. Ele cria sozinho um Sphere Collider em modo "Trigger".
//   3. Arrasta o ficheiro POIData desse POI para o campo "Dados".
//   O círculo azul na Scene mostra a zona de ativação.
//
// Para funcionar, o objeto do jogador tem de ter a tag "Player" e um CharacterController.
// ============================================================================

using UnityEngine;

namespace Viana
{
    /// <summary>
    /// Zona de ativação de um POI. Colocar num GameObject vazio, na posição do POI.
    /// O jogador (com a tag "Player") ao entrar na zona vê o botão «Interagir».
    /// </summary>
    // Obriga a existir um SphereCollider no mesmo objeto (o Unity cria-o se faltar).
    [RequireComponent(typeof(SphereCollider))]
    public class POITrigger : MonoBehaviour
    {
        public POIData dados;                 // os dados deste POI (título, texto, raio...)
        public string tagJogador = "Player";  // só reagimos a objetos com esta tag

        SphereCollider esfera;  // a zona de ativação (esfera)

        // Reset corre quando o script é adicionado ao objeto no Editor (ou se carregares em "Reset" no Inspector).
        void Reset()
        {
            esfera = GetComponent<SphereCollider>();
            esfera.isTrigger = true;  // Trigger = deteta quem entra, mas não bloqueia ninguém
        }

        // OnValidate corre no Editor sempre que mudas um valor no Inspector.
        // Aqui usamos para o raio da esfera acompanhar o raio definido no POIData.
        void OnValidate()
        {
            esfera = GetComponent<SphereCollider>();
            if (esfera == null) return;
            esfera.isTrigger = true;
            if (dados != null) esfera.radius = dados.raioAtivacao;
        }

        // O Unity chama isto quando um collider ENTRA na zona.
        void OnTriggerEnter(Collider outro)
        {
            if (!outro.CompareTag(tagJogador)) return;  // ignorar tudo o que não é o jogador
            // Avisa o POIManager (se existir na cena) que este POI está ao alcance.
            if (POIManager.Instance != null) POIManager.Instance.PoiAoAlcance(this);
        }

        // O Unity chama isto quando um collider SAI da zona.
        void OnTriggerExit(Collider outro)
        {
            if (!outro.CompareTag(tagJogador)) return;
            if (POIManager.Instance != null) POIManager.Instance.PoiForaDoAlcance(this);
        }

        // Desenha a zona na janela Scene (só no Editor, não aparece no jogo).
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.1f, 0.6f, 1f, 0.9f);  // azul
            float r = dados != null ? dados.raioAtivacao : 3f;  // se não houver dados, usa 3 m
            Gizmos.DrawWireSphere(transform.position, r);  // contorno da zona
            Gizmos.DrawSphere(transform.position, 0.15f);  // bolinha no centro do POI
        }
    }
}
