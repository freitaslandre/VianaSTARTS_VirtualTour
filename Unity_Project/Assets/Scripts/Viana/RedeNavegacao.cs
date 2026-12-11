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

        // Devolve o ponto associado a um POI (ou null). Vai servir à Visita Guiada.
        public PontoNavegacao PontoDoPoi(string poiId)
        {
            foreach (PontoNavegacao p in Pontos)
                if (p.poiId == poiId) return p;
            return null;
        }
    }
}
