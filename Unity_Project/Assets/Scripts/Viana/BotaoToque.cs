// ============================================================================
// BotaoToque.cs
// Um botão de ecrã que reage logo que o dedo TOCA (não espera que se levante),
// como um botão de comando. Usado no Saltar e no Usar dos ControlosToque.
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.EventSystems;  // IPointerDownHandler, IPointerUpHandler

namespace Viana
{
    public class BotaoToque : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        // Quem criou o botão diz aqui o que acontece ao tocar.
        public Action aoCarregar;

        Vector3 escalaNormal = Vector3.one;

        void Awake()
        {
            escalaNormal = transform.localScale;
        }

        void OnDisable()
        {
            transform.localScale = escalaNormal;
        }

        public void OnPointerDown(PointerEventData dados)
        {
            transform.localScale = escalaNormal * 0.92f;  // "afunda" um pouco enquanto está carregado
            if (aoCarregar != null) aoCarregar();
        }

        public void OnPointerUp(PointerEventData dados)
        {
            transform.localScale = escalaNormal;
        }
    }
}
