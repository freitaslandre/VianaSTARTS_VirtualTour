// ============================================================================
// TextoLocalizado.cs
// Põe-se num texto (TextMeshPro) da interface. Escreves a CHAVE no Inspector
// (ex.: "menu.livre") e o texto mostra-se no idioma atual. Se o idioma mudar
// nas Definições, o texto atualiza-se sozinho.
// ============================================================================

using TMPro;
using UnityEngine;

namespace Viana
{
    // Obriga a haver um TMP_Text no mesmo objeto.
    [RequireComponent(typeof(TMP_Text))]
    public class TextoLocalizado : MonoBehaviour
    {
        [Tooltip("Chave na tabela Textos (ex.: menu.livre)")]
        public string chave;

        TMP_Text texto;  // o texto onde escrevemos a tradução

        void Awake()
        {
            texto = GetComponent<TMP_Text>();
        }

        // OnEnable: corre quando o objeto aparece. Inscreve-se no aviso de mudança e atualiza logo.
        void OnEnable()
        {
            Definicoes.AoMudar += Atualizar;
            Atualizar();
        }

        // OnDisable: corre quando o objeto desaparece. Cancela a inscrição.
        void OnDisable()
        {
            Definicoes.AoMudar -= Atualizar;
        }

        void Atualizar()
        {
            if (texto != null && !string.IsNullOrEmpty(chave))
                texto.text = Textos.Obter(chave);
        }
    }
}