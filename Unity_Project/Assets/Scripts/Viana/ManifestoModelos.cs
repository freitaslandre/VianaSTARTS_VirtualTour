// ============================================================================
// ManifestoModelos.cs
// Classes que têm a MESMA FORMA que o JSON devolvido pela função get_manifesto
// do Supabase (ver Backoffice/supabase/003_manifesto.sql).
//
// Ideia: o JsonUtility do Unity lê o texto JSON e preenche estas classes sozinho,
// desde que os NOMES dos campos sejam iguais às chaves do JSON (ex.: "raio_ativacao_m").
// Por isso os nomes aqui não seguem o estilo habitual do C#: têm de bater certo com o JSON.
//
// Notas sobre o JsonUtility (limitações e como as contornámos):
//   * Não lê dicionários. Os textos traduzidos vêm como {"pt": "...", "en": "..."},
//     que lemos como uma classe com dois campos (TextoTraduzido).
//   * Não distingue "null" de "vazio". O campo "camara" pode vir null: nesse caso
//     o JsonUtility cria um objeto Camara vazio, por isso confirma-se se tem posição.
//   * Não tem números "anuláveis" (int?). Os campos duracao_s, tempo_s e espessura_mm
//     podem vir null e NÃO são usados nesta versão, por isso ficaram de fora (o
//     JsonUtility simplesmente ignora as chaves do JSON que não existem na classe).
//     Se um dia forem precisos, ver a nota no fim do ficheiro.
// ============================================================================

using System;

namespace Viana
{
    // [Serializable] é obrigatório: sem isto o JsonUtility não preenche a classe.

    /// <summary>Texto em dois idiomas, tal como vem do JSON: {"pt": "...", "en": "..."}.</summary>
    [Serializable]
    public class TextoTraduzido
    {
        public string pt;
        public string en;

        // Devolve o texto no idioma pedido. Se estiver vazio (ex.: ainda sem tradução
        // inglesa), devolve o português, para o painel nunca ficar em branco.
        public string Em(string idioma)
        {
            string t = idioma == "en" ? en : pt;
            return string.IsNullOrEmpty(t) ? (pt ?? "") : t;
        }
    }

    /// <summary>O documento inteiro devolvido por get_manifesto().</summary>
    [Serializable]
    public class Manifesto
    {
        public string versao_dados;        // md5 do conteúdo: muda sempre que algum dado muda
        public string ultima_atualizacao;  // data da última edição de um POI (texto ISO 8601)
        public TemaManifesto[] temas;
        public POIManifesto[] pois;
        public VisitaManifesto[] visitas;
        public CamadaManifesto[] camadas;
    }

    /// <summary>Um tema (arquitetura, programa, construtivas, inovacao).</summary>
    [Serializable]
    public class TemaManifesto
    {
        public string id;
        public TextoTraduzido nome;
        public string cor_hex;   // ex.: "#B5553C"
    }

    /// <summary>Um ponto de interesse.</summary>
    [Serializable]
    public class POIManifesto
    {
        public string id;              // "P01".."P20": é a ligação ao POITrigger da cena
        public string tema_id;
        public TextoTraduzido titulo;
        public TextoTraduzido resumo;
        public TextoTraduzido texto;
        public float[] posicao;        // [x, y, z] em metros (NÃO é usada: a posição fica a da cena)
        public CamaraManifesto camara; // pode vir null no JSON (ver nota no topo)
        public float raio_ativacao_m;
        public bool ativo;
        public MediaManifesto[] media;
    }

    /// <summary>Ponto de vista sugerido para a câmara num POI (opcional).</summary>
    [Serializable]
    public class CamaraManifesto
    {
        public float[] posicao;   // [x, y, z]
        public float[] rotacao;   // [x, y, z] em graus

        // Como o JsonUtility transforma "null" num objeto vazio, isto diz se há mesmo dados.
        public bool Existe { get { return posicao != null && posicao.Length == 3; } }
    }

    /// <summary>Uma imagem, vídeo, modelo 3D ou comparação de um POI.</summary>
    [Serializable]
    public class MediaManifesto
    {
        public string tipo;            // "imagem", "video", "modelo3d" ou "comparacao"
        public string url;
        public TextoTraduzido legenda;
        public int ordem;
        // duracao_s fica de fora: pode vir null (ver nota no topo).
    }

    /// <summary>Um percurso guiado (ainda não usado no Unity).</summary>
    [Serializable]
    public class VisitaManifesto
    {
        public int id;
        public TextoTraduzido nome;
        public TextoTraduzido descricao;
        public ParagemManifesto[] paragens;
        public WaypointManifesto[] waypoints;
    }

    /// <summary>Um POI por onde uma visita passa.</summary>
    [Serializable]
    public class ParagemManifesto
    {
        public string poi_id;
        public int ordem;
        // tempo_s fica de fora: pode vir null (ver nota no topo).
    }

    /// <summary>Ponto intermédio do caminho da câmara numa visita.</summary>
    [Serializable]
    public class WaypointManifesto
    {
        public int ordem;
        public float[] posicao;   // [x, y, z]
        public float rot_y;       // rotação horizontal em graus
    }

    /// <summary>Camada de uma solução construtiva (ainda não usada no Unity).</summary>
    [Serializable]
    public class CamadaManifesto
    {
        public int ordem;
        public TextoTraduzido nome_camada;
        public TextoTraduzido material;
        public TextoTraduzido funcao;
        // espessura_mm fica de fora: pode vir null (ver nota no topo).
    }

    // ------------------------------------------------------------------------
    // Nota para o futuro: se for preciso ler duracao_s / tempo_s / espessura_mm
    // distinguindo "null" de 0, há duas opções:
    //   1. Mudar o 003_manifesto.sql para enviar coalesce(campo, -1) e tratar -1
    //      como "sem valor" no Unity (não exige pacotes novos);
    //   2. Instalar o pacote com.unity.nuget.newtonsoft-json (Json.NET), que
    //      suporta int? e dicionários.
    // ------------------------------------------------------------------------
}
