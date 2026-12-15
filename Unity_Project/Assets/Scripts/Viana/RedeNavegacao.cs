// ============================================================================
// RedeNavegacao.cs
// Vai no objeto "PontosNavegacao" da cena, que tem todos os PontoNavegacao como filhos.
// Dá acesso à rede a quem precisar (ex.: NavegacaoSetas): lista de pontos,
// ponto mais próximo de uma posição e ponto junto a um POI.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace Viana
{
    public class RedeNavegacao : MonoBehaviour
    {
        // Permite a qualquer script chamar RedeNavegacao.Instance (só há uma rede por cena).
        public static RedeNavegacao Instance { get; private set; }

        readonly List<PontoNavegacao> pontos = new List<PontoNavegacao>();

        // Todos os pontos da rede (filhos deste objeto).
        public List<PontoNavegacao> Pontos
        {
            get
            {
                if (pontos.Count == 0) GetComponentsInChildren(false, pontos);
                return pontos;
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            pontos.Clear();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Devolve o ponto mais próximo de uma posição. A altura conta o triplo,
        // para não escolher um ponto do piso de cima/baixo que esteja "por cima" de nós.
        public PontoNavegacao MaisProximo(Vector3 posicao)
        {
            PontoNavegacao melhor = null;
            float melhorDist = float.MaxValue;
            foreach (PontoNavegacao p in Pontos)
            {
                Vector3 d = p.transform.position - posicao;
                d.y *= 3f;
                float dist = d.sqrMagnitude;
                if (dist < melhorDist) { melhorDist = dist; melhor = p; }
            }
            return melhor;
        }

        // Devolve o ponto associado a um POI (ou null). Serve à Visita Guiada.
        // 1.º o ponto que a rede ligou a esse POI (campo poiId do PontoNavegacao).
        // 2.º se não houver (POIs colocados depois de gerar a rede), o ponto mais próximo
        //     que seja VÁLIDO: ver PontoValidoPerto.
        public PontoNavegacao PontoDoPoi(string poiId)
        {
            foreach (PontoNavegacao p in Pontos)
                if (p.poiId == poiId) return p;

            // O resultado do fallback fica guardado (a rede não muda durante o jogo).
            PontoNavegacao guardado;
            if (pontoPorPoi.TryGetValue(poiId, out guardado)) return guardado;

            POITrigger poi = ProcurarPoi(poiId);
            PontoNavegacao escolhido = poi != null ? PontoValidoPerto(poi) : null;
            if (escolhido == null)
                Debug.LogWarning("[Navegação] O POI " + poiId + " não tem ponto na rede nem nenhum ponto válido perto (dentro do raio e com vista para o marcador).", poi);
            pontoPorPoi[poiId] = escolhido;
            return escolhido;
        }

        // ---------------- Fallback: ponto mais próximo válido ----------------

        // Margem dentro do raio de ativação, para o jogador ficar mesmo dentro da zona
        // (pequena: alguns pontos da rede ficam a 2,7–2,9 m de POIs com raio de 3 m).
        const float MargemRaio = 0.1f;
        // Altura dos olhos acima do ponto (igual à usada ao gerar a rede).
        const float AlturaOlhos = 1.6f;
        // Diferença de altura máxima entre o ponto e o POI (para não escolher outro piso).
        const float DesnivelMaximo = 2f;

        readonly Dictionary<string, PontoNavegacao> pontoPorPoi = new Dictionary<string, PontoNavegacao>();

        // Ponto da rede mais próximo de um POI que cumpra as duas regras:
        //   - fica dentro do raio de ativação (distância na horizontal, como o POIManager mede);
        //   - dali vê-se o marcador do POI, sem paredes pelo meio.
        // Se o mais próximo não cumprir, tenta o seguinte, e assim por diante. Devolve null se nenhum cumprir.
        public PontoNavegacao PontoValidoPerto(POITrigger poi)
        {
            if (poi == null) return null;
            float raio = poi.dados != null ? poi.dados.raioAtivacao : 3f;
            Vector3 centro = poi.transform.position;
            // O marcador é o primeiro filho do POI (a esfera), como na Visita Guiada.
            Vector3 marcador = poi.transform.childCount > 0 ? poi.transform.GetChild(0).position : centro;

            // Candidatos: só os que estão dentro do raio e no mesmo piso, do mais perto para o mais longe.
            List<PontoNavegacao> candidatos = new List<PontoNavegacao>();
            foreach (PontoNavegacao p in Pontos)
            {
                Vector3 d = p.transform.position - centro;
                if (Mathf.Abs(d.y) > DesnivelMaximo) continue;
                d.y = 0f;
                if (d.magnitude <= raio - MargemRaio) candidatos.Add(p);
            }
            candidatos.Sort((a, b) => DistanciaHorizontal(a.transform.position, centro).CompareTo(DistanciaHorizontal(b.transform.position, centro)));

            foreach (PontoNavegacao p in candidatos)
                if (VeMarcador(p.transform.position + Vector3.up * AlturaOlhos, marcador, poi.transform)) return p;
            return null;
        }

        static float DistanciaHorizontal(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // Linha de vista dos olhos até ao marcador. Ignora os Triggers (zonas dos POIs),
        // o próprio POI e o jogador; qualquer outro collider (paredes, lajes...) tapa a vista.
        static bool VeMarcador(Vector3 olhos, Vector3 marcador, Transform poi)
        {
            Vector3 d = marcador - olhos;
            float dist = d.magnitude;
            if (dist < 0.001f) return true;
            foreach (RaycastHit h in Physics.RaycastAll(olhos, d / dist, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.transform.IsChildOf(poi)) continue;
                if (h.collider is CharacterController || h.collider.CompareTag("Player")) continue;
                return false;
            }
            return true;
        }

        // O POITrigger da cena com este id (ou null).
        static POITrigger ProcurarPoi(string poiId)
        {
            foreach (POITrigger t in FindObjectsByType<POITrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.dados != null && t.dados.id == poiId) return t;
            return null;
        }
    }
}
