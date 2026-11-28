// ============================================================================
// POIData.cs
// Guarda os DADOS de um Ponto de Interesse (POI): título, texto, imagens, raio.
//
// Ideia: o código (POIManager) não tem textos escritos lá dentro. Os conteúdos ficam
// em ficheiros separados (um por POI), por isso podes mudar um texto sem tocar no código.
// Isto cumpre o requisito RF18 do Relatório C2 (conteúdos separados do código).
//
// Como se usa no Unity:
//   botão direito na pasta Assets/Data/POIs > Create > Viana > POI  -> cria um ficheiro .asset
//   e preenches os campos no Inspector.
// ============================================================================

using UnityEngine;
using UnityEngine.Video;   // VideoClip: tipo do ficheiro de vídeo (o vídeo ainda não é usado, fica para a próxima versão)

namespace Viana
{
    /// <summary>
    /// Dados de um ponto de interesse (POI). Cria-se no Unity com: botão direito na pasta Assets/Data/POIs > Create > Viana > POI.
    /// Os conteúdos ficam aqui, separados do código (requisito RF18 do Relatório C2).
    /// </summary>
    // ScriptableObject = um "contentor de dados" que vive como ficheiro no projeto, sem precisar de estar na cena.
    // [CreateAssetMenu] cria a entrada de menu Create > Viana > POI; fileName é o nome por omissão do ficheiro novo.
    [CreateAssetMenu(menuName = "Viana/POI", fileName = "P00_Novo")]
    public class POIData : ScriptableObject
    {
        [Header("Identificacao")]
        public string id = "P01";                      // código do POI (ex.: P04). O POIManager usa-o para contar os visitados.
        public string titulo = "Titulo do POI";        // aparece no painel e no botão "Interagir"
        public string tema = "Arquitetura e patrimonio"; // Arquitetura, Programa ou Construtivas (segundo o CLAUDE.md)

        [Header("Conteudo")]
        // [TextArea(min, max) faz a caixa de texto do Inspector ter várias linhas.
        [TextArea(2, 4)] public string resumo;   // até 200 caracteres (ainda não aparece no painel)
        [TextArea(6, 14)] public string texto;   // texto principal do painel (600 a 900 caracteres). O que não for confirmado fica marcado [a confirmar].
        public Sprite[] imagens;                 // lista de imagens do POI (pode ficar vazia)
        public string[] legendas;                // uma legenda por imagem, pela mesma ordem de "imagens"
        public VideoClip video;                  // reservado para a próxima versão

        [Header("Ativacao")]
        // [Min] impede de pôr um valor abaixo de 0,5 no Inspector.
        // Raio da zona de ativação em metros (RN01: 3 m no interior, 5 m no exterior).
        [Min(0.5f)] public float raioAtivacao = 3f;
    }
}
