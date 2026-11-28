// ============================================================================
// ConfigSupabase.cs
// Guarda a CONFIGURAÇÃO de acesso à base de dados Supabase: o endereço do projeto,
// a chave pública e o idioma dos conteúdos.
//
// Ideia: o endereço e a chave não ficam escritos no código. Ficam num ficheiro .asset
// (Assets/Data/ConfigSupabase.asset) que se preenche no Inspector. Assim, se o projeto
// Supabase mudar, basta editar este ficheiro.
//
// A chave é a PÚBLICA (publishable "sb_publishable_..." ou a antiga "anon").
// Pode ir dentro do jogo: só dá acesso de LEITURA aos conteúdos ativos, porque as
// regras de segurança (RLS, ficheiro 002_seguranca.sql) bloqueiam o resto.
// NUNCA pôr aqui a chave secreta / service_role.
//
// Como se usa no Unity:
//   botão direito na pasta Assets/Data > Create > Viana > Config Supabase
//   e preenches os campos no Inspector.
// ============================================================================

using UnityEngine;

namespace Viana
{
    /// <summary>
    /// Configuração de acesso ao Supabase (URL, chave pública e idioma).
    /// Cria-se com: botão direito > Create > Viana > Config Supabase.
    /// </summary>
    [CreateAssetMenu(menuName = "Viana/Config Supabase", fileName = "ConfigSupabase")]
    public class ConfigSupabase : ScriptableObject
    {
        [Header("Projeto Supabase")]
        [Tooltip("Endereço do projeto, sem barra no fim (ex.: https://xxxx.supabase.co)")]
        public string url = "https://gpdyxgmwufnnsbekjxax.supabase.co";

        [Tooltip("Chave PÚBLICA (publishable ou anon). Nunca a chave secreta / service_role.")]
        public string chavePublica = "";

        [Header("Conteudos")]
        [Tooltip("Idioma dos textos: \"pt\" ou \"en\". Se um texto não existir nesse idioma, usa-se o português.")]
        public string idioma = "pt";

        [Tooltip("Segundos máximos à espera da resposta do servidor antes de desistir e usar a cache")]
        [Min(1f)] public float tempoLimiteSegundos = 8f;

        // Endereço completo da função get_manifesto (ver 003_manifesto.sql).
        // TrimEnd('/') evita ficar com "//" se o URL tiver uma barra no fim.
        public string UrlManifesto
        {
            get { return (url ?? "").Trim().TrimEnd('/') + "/rest/v1/rpc/get_manifesto"; }
        }

        // A chave antiga "anon" é um JWT (três partes separadas por pontos, começa por "eyJ").
        // Essas chaves também têm de ir no cabeçalho "Authorization: Bearer ...".
        // As chaves novas "sb_publishable_..." NÃO são JWT e só vão no cabeçalho "apikey".
        public bool ChaveEJwt
        {
            get
            {
                string c = (chavePublica ?? "").Trim();
                return c.StartsWith("eyJ") && c.Split('.').Length == 3;
            }
        }
    }
}
