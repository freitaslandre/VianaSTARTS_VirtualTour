// ============================================================================
// POIDataManager.cs
// Vai buscar os CONTEÚDOS dos POIs à base de dados Supabase e entrega-os aos POIs da cena.
// Há UM por cena, num GameObject chamado "POIDataManager".
//
// Ideia: os textos e as imagens passam a poder ser editados no backoffice, sem abrir o Unity.
// O Unity pede tudo de uma vez à função get_manifesto (ver 003_manifesto.sql).
//
// Como funciona, no arranque do jogo:
//   1. PEDIDO: pede o manifesto (JSON) ao Supabase, com um tempo limite (~8 s).
//   2. CACHE: se correu bem, guarda o JSON num ficheiro (manifesto.json) no dispositivo.
//      Se falhou (sem internet, projeto Supabase pausado, chave errada...), lê esse ficheiro.
//   3. FALLBACK: se também não houver ficheiro, ficam os dados dos ScriptableObjects
//      (Assets/Data/POIs/*.asset), como antes de haver base de dados.
//   4. Para cada POITrigger da cena, procura o POI com o mesmo id no manifesto e troca os
//      dados por uma CÓPIA feita em memória. Os ficheiros .asset NUNCA são alterados, e as
//      posições continuam as da cena.
//   5. Descarrega as imagens (ou lê-as da cache local) e transforma-as em Sprites.
//   6. Avisa quem estiver interessado (evento DadosCarregados) e escreve na Console uma
//      linha com a origem dos dados: Online, Cache ou Local.
//
// Funciona em WebGL e Android:
//   * UnityWebRequest funciona nos dois (em WebGL usa o fetch do navegador).
//   * Em WebGL, Application.persistentDataPath é guardado no IndexedDB do navegador.
//     Depois de escrever ficheiros é preciso "sincronizar" (plugin VianaFicheiros.jslib),
//     senão perdem-se ao fechar o separador.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;                       // File, Path, Directory: ler e escrever a cache
using System.Linq;                     // OrderBy: ordenar as imagens
using System.Text;                     // Encoding: o corpo "{}" do pedido em bytes
using UnityEngine;
using UnityEngine.Networking;          // UnityWebRequest: pedidos HTTP

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;  // DllImport: chamar a função JavaScript do plugin .jslib
#endif

namespace Viana
{
    /// <summary>De onde vieram os dados que estão a ser mostrados.</summary>
    public enum OrigemDados
    {
        ACarregar,  // ainda à espera
        Online,     // acabados de chegar do Supabase
        Cache,      // lidos do ficheiro guardado da última vez que houve internet
        Local       // os ScriptableObjects do projeto (sem internet e sem cache)
    }

    // Corre ANTES dos outros scripts (o POIManager tem -50), para o Instance já existir quando eles arrancam.
    [DefaultExecutionOrder(-100)]
    public class POIDataManager : MonoBehaviour
    {
        // Permite a qualquer script chamar POIDataManager.Instance (só pode haver um).
        public static POIDataManager Instance { get; private set; }

        [Header("Configuracao")]
        [Tooltip("Ficheiro Assets/Data/ConfigSupabase.asset (URL, chave pública e idioma)")]
        public ConfigSupabase config;

        [Header("Imagens")]
        [Tooltip("Segundos máximos para descarregar CADA imagem")]
        [Min(1f)] public float tempoLimiteImagemSegundos = 15f;

        // ----- O que os outros scripts podem consultar -----

        // Origem dos dados atuais (Online / Cache / Local).
        public OrigemDados Estado { get; private set; } = OrigemDados.ACarregar;
        // O manifesto lido (null se o Estado for Local).
        public Manifesto Manifesto { get; private set; }
        // Verdadeiro quando já terminou (com ou sem sucesso).
        public bool Carregado { get { return Estado != OrigemDados.ACarregar; } }
        // Avisa quando os dados (textos E imagens) já estão nos POIs. Recebe a origem.
        public event Action<OrigemDados> DadosCarregados;

        // ----- Estado interno -----

        const string NomeFicheiroManifesto = "manifesto.json";
        const string NomePastaImagens = "imagens";

        // Cópias em memória dos POIData, por id (para lhes juntar as imagens depois).
        readonly Dictionary<string, POIData> copias = new Dictionary<string, POIData>();
        // Tudo o que criámos em memória (cópias, texturas, sprites), para apagar no fim.
        readonly List<UnityEngine.Object> criados = new List<UnityEngine.Object>();

        string respostaOnline;    // JSON recebido do servidor (ou null se falhou)
        Texture2D texturaRecebida; // última imagem descarregada (ou null se falhou)

        string CaminhoManifesto { get { return Path.Combine(Application.persistentDataPath, NomeFicheiroManifesto); } }
        string PastaImagens { get { return Path.Combine(Application.persistentDataPath, NomePastaImagens); } }

                // Idioma dos textos: o que o jogador escolheu nas Definições; se ainda não escolheu, o do ConfigSupabase.
        string Idioma
        {
            get
            {
                if (Definicoes.TemIdiomaGuardado) return Definicoes.Idioma;
                if (config == null || string.IsNullOrWhiteSpace(config.idioma)) return "pt";
                return config.idioma.Trim().ToLowerInvariant();
            }
        }

        string idiomaAplicado;   // idioma com que os textos foram aplicados da última vez

#if UNITY_WEBGL && !UNITY_EDITOR
        // Função do plugin Assets/Plugins/WebGL/VianaFicheiros.jslib (copia os ficheiros para o IndexedDB).
        [DllImport("__Internal")] static extern void Viana_SincronizarFicheiros();
#endif

        // Awake: garante que só existe um POIDataManager.
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // Ao sair, apaga as cópias, texturas e sprites que criámos (não são ficheiros, só memória).
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (UnityEngine.Object o in criados) if (o != null) Destroy(o);
            criados.Clear();
        }

        // Start como corrotina: pode "esperar" pela internet sem bloquear o jogo.
        IEnumerator Start()
        {
            // Versão que estava guardada da última vez (para saber se as imagens mudaram).
            Manifesto emCache = LerCache();
            string versaoEmCache = emCache != null ? emCache.versao_dados : null;

            // ---------- 1. PEDIDO ao Supabase ----------
            if (ConfigValida())
            {
                yield return PedirManifesto();
                if (respostaOnline != null)
                {
                    Manifesto m = Interpretar(respostaOnline);
                    if (m != null)
                    {
                        Manifesto = m;
                        Estado = OrigemDados.Online;
                        GuardarCache(respostaOnline);  // ---------- 2. guarda para a próxima vez ----------
                    }
                    else Debug.LogWarning("[POIDataManager] A resposta do servidor não é um manifesto válido. Vou usar a cache.");
                }
            }

            // ---------- 2. CACHE (se o pedido falhou) ----------
            if (Manifesto == null && emCache != null)
            {
                Manifesto = emCache;
                Estado = OrigemDados.Cache;
            }

            // ---------- 3. FALLBACK: ficam os ScriptableObjects ----------
            if (Manifesto == null)
            {
                Estado = OrigemDados.Local;
                int n = FindObjectsByType<POITrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                Debug.Log("[POIDataManager] Dados: Local (sem internet e sem cache; ScriptableObjects do projeto, " + n + " POIs)");
                if (DadosCarregados != null) DadosCarregados(Estado);
                yield break;
            }

            // ---------- 4. TEXTOS: cópias em memória dos POIData ----------
            int aplicados = AplicarTextos(Manifesto);
                idiomaAplicado = Idioma;   // lembra com que idioma ficaram os textos

            // ---------- 5. IMAGENS ----------
            // Só se volta a descarregar se estivermos online E a versão dos dados mudou.
            bool podeDescarregar = Estado == OrigemDados.Online;
            bool versaoMudou = podeDescarregar && versaoEmCache != Manifesto.versao_dados;
            int imagens = 0;
            yield return CarregarImagens(Manifesto, podeDescarregar, versaoMudou, total => imagens = total);

            // ---------- 6. AVISAR ----------
            string versao = string.IsNullOrEmpty(Manifesto.versao_dados) ? "?" : Manifesto.versao_dados.Substring(0, Mathf.Min(8, Manifesto.versao_dados.Length));
            Debug.Log("[POIDataManager] Dados: " + Estado + " (versão " + versao + ", " + aplicados + " POIs, " + imagens + " imagens)");
            if (DadosCarregados != null) DadosCarregados(Estado);
        }

        // ====================================================================
        // 1. Pedido do manifesto
        // ====================================================================

        // Há configuração suficiente para tentar o pedido?
        bool ConfigValida()
        {
            if (config == null)
            {
                Debug.LogWarning("[POIDataManager] Falta ligar o ConfigSupabase no Inspector. Vou usar a cache ou os dados locais.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(config.url) || string.IsNullOrWhiteSpace(config.chavePublica))
            {
                Debug.LogWarning("[POIDataManager] O ConfigSupabase não tem URL ou chave pública. Vou usar a cache ou os dados locais.");
                return false;
            }
            return true;
        }

        // Faz o POST a /rest/v1/rpc/get_manifesto. Deixa o JSON em respostaOnline (ou null se falhou).
        IEnumerator PedirManifesto()
        {
            respostaOnline = null;
            string chave = config.chavePublica.Trim();

            // "using" garante que o pedido é libertado da memória no fim.
            using (UnityWebRequest pedido = new UnityWebRequest(config.UrlManifesto, UnityWebRequest.kHttpVerbPOST))
            {
                pedido.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));  // corpo: um objeto JSON vazio
                pedido.downloadHandler = new DownloadHandlerBuffer();                        // guarda a resposta em texto
                pedido.SetRequestHeader("Content-Type", "application/json");
                pedido.SetRequestHeader("apikey", chave);
                // A chave antiga "anon" (JWT) também tem de ir no Authorization. A nova publishable não.
                if (config.ChaveEJwt) pedido.SetRequestHeader("Authorization", "Bearer " + chave);

                yield return EnviarComTempoLimite(pedido, config.tempoLimiteSegundos);

                if (pedido.result == UnityWebRequest.Result.Success)
                {
                    respostaOnline = pedido.downloadHandler.text;
                }
                else
                {
                    // Mostra o código e o início da resposta (ex.: 401 "Invalid API key") para ajudar a perceber o erro.
                    string corpo = pedido.downloadHandler != null ? pedido.downloadHandler.text : "";
                    if (!string.IsNullOrEmpty(corpo) && corpo.Length > 200) corpo = corpo.Substring(0, 200) + "...";
                    Debug.LogWarning("[POIDataManager] Pedido ao Supabase falhou (" + pedido.responseCode + " " + pedido.error + ") " + corpo);
                }
            }
        }

        // Envia o pedido e espera pela resposta, desistindo ao fim de "limite" segundos.
        // Conta o tempo "real" (realtimeSinceStartup), por isso funciona mesmo com o jogo parado
        // (Time.timeScale = 0). Em WebGL o "timeout" do UnityWebRequest pode não ser respeitado
        // pelo navegador, por isso controlamos o tempo nós próprios e cancelamos com Abort().
        static IEnumerator EnviarComTempoLimite(UnityWebRequest pedido, float limite)
        {
            pedido.timeout = Mathf.CeilToInt(limite);
            float inicio = Time.realtimeSinceStartup;
            UnityWebRequestAsyncOperation operacao = pedido.SendWebRequest();
            while (!operacao.isDone)
            {
                if (Time.realtimeSinceStartup - inicio > limite) { pedido.Abort(); break; }
                yield return null;  // espera pelo frame seguinte
            }
        }

        // Converte o texto JSON num Manifesto. Devolve null se não for válido.
        static Manifesto Interpretar(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                Manifesto m = JsonUtility.FromJson<Manifesto>(json);
                // Uma resposta de erro do Supabase também é JSON, mas não tem "pois" nem "versao_dados".
                if (m == null || m.pois == null || string.IsNullOrEmpty(m.versao_dados)) return null;
                return m;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[POIDataManager] JSON inválido: " + e.Message);
                return null;
            }
        }

        // ====================================================================
        // 2. Cache local (ficheiros em Application.persistentDataPath)
        // ====================================================================

        // Lê o manifesto guardado da última vez. Devolve null se não houver ou estiver estragado.
        Manifesto LerCache()
        {
            try
            {
                if (!File.Exists(CaminhoManifesto)) return null;
                return Interpretar(File.ReadAllText(CaminhoManifesto, Encoding.UTF8));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[POIDataManager] Não consegui ler a cache: " + e.Message);
                return null;
            }
        }

        // Guarda o JSON recebido, para funcionar sem internet da próxima vez.
        void GuardarCache(string json)
        {
            try
            {
                File.WriteAllText(CaminhoManifesto, json, Encoding.UTF8);
                SincronizarWebGL();
            }
            catch (Exception e)
            {
                // Não é grave: os dados já estão em memória, só não ficam para a próxima vez.
                Debug.LogWarning("[POIDataManager] Não consegui guardar a cache: " + e.Message);
            }
        }

        // Em WebGL, copia os ficheiros escritos para o IndexedDB do navegador. Nas outras plataformas não faz nada.
        static void SincronizarWebGL()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Viana_SincronizarFicheiros();
#endif
        }

                // ====================================================================
        // Idioma: troca os textos quando o jogador muda o idioma nas Definições
        // ====================================================================

        // Inscreve-se no aviso das Definições enquanto este objeto existe.
        void OnEnable()  { Definicoes.AoMudar += AoMudarDefinicoes; }
        void OnDisable() { Definicoes.AoMudar -= AoMudarDefinicoes; }

        // Chamado quando QUALQUER definição muda (volume, qualidade...). Só nos interessa o idioma.
        void AoMudarDefinicoes()
        {
            if (Manifesto == null) return;          // sem manifesto (dados Locais) não há traduções
            if (Idioma == idiomaAplicado) return;   // o idioma não mudou
            idiomaAplicado = Idioma;

            // Troca os textos das cópias que já existem, sem criar cópias novas e sem mexer nas imagens.
            Dictionary<string, TemaManifesto> temas = new Dictionary<string, TemaManifesto>();
            if (Manifesto.temas != null) foreach (TemaManifesto t in Manifesto.temas) if (t != null && !string.IsNullOrEmpty(t.id)) temas[t.id] = t;

            foreach (POIManifesto p in Manifesto.pois)
            {
                POIData copia;
                if (p == null || !copias.TryGetValue(p.id, out copia)) continue;

                copia.titulo = Escolher(p.titulo, copia.titulo);
                copia.resumo = Escolher(p.resumo, copia.resumo);
                copia.texto = Escolher(p.texto, copia.texto);

                TemaManifesto tema;
                if (temas.TryGetValue(p.tema_id ?? "", out tema)) copia.tema = Escolher(tema.nome, copia.tema);

                // Legendas: só se houver tantas como imagens do manifesto, pela mesma ordem.
                if (p.media != null && copia.legendas != null)
                {
                    List<MediaManifesto> lista = p.media.Where(x => x != null && x.tipo == "imagem" && !string.IsNullOrWhiteSpace(x.url)).OrderBy(x => x.ordem).ToList();
                    if (lista.Count == copia.legendas.Length)
                        for (int i = 0; i < lista.Count; i++) copia.legendas[i] = lista[i].legenda != null ? lista[i].legenda.Em(Idioma) : "";
                }
            }
        }


        // ====================================================================
        // 4. Textos: cópia de cada POIData com os dados do manifesto
        // ====================================================================

        // Devolve quantos POIs da cena receberam dados do manifesto.
        int AplicarTextos(Manifesto m)
        {
            // Índices por id, para encontrar depressa o POI e o tema.
            Dictionary<string, POIManifesto> poisPorId = new Dictionary<string, POIManifesto>();
            foreach (POIManifesto p in m.pois) if (p != null && !string.IsNullOrEmpty(p.id)) poisPorId[p.id] = p;

            Dictionary<string, TemaManifesto> temasPorId = new Dictionary<string, TemaManifesto>();
            if (m.temas != null) foreach (TemaManifesto t in m.temas) if (t != null && !string.IsNullOrEmpty(t.id)) temasPorId[t.id] = t;

            int aplicados = 0;
            POITrigger[] triggers = FindObjectsByType<POITrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (POITrigger trigger in triggers)
            {
                POIData original = trigger.dados;
                if (original == null) { Debug.LogWarning("[POIDataManager] " + trigger.name + " não tem POIData ligado: fica sem dados."); continue; }

                POIManifesto p;
                if (!poisPorId.TryGetValue(original.id, out p))
                {
                    // Pode estar marcado como inativo no backoffice (o manifesto só traz os ativos).
                    Debug.LogWarning("[POIDataManager] O POI " + original.id + " não está no manifesto (inativo?). Ficam os dados locais.");
                    continue;
                }

                // Cópia NOVA, só em memória. O .asset original não é tocado.
                POIData copia = ScriptableObject.CreateInstance<POIData>();
                copia.name = original.name + " (Supabase)";
                copia.hideFlags = HideFlags.DontSave;  // nunca é gravada em disco pelo Editor
                criados.Add(copia);

                copia.id = original.id;
                copia.titulo = Escolher(p.titulo, original.titulo);
                copia.resumo = Escolher(p.resumo, original.resumo);
                copia.texto = Escolher(p.texto, original.texto);

                TemaManifesto tema;
                copia.tema = temasPorId.TryGetValue(p.tema_id ?? "", out tema) ? Escolher(tema.nome, original.tema) : original.tema;

                copia.raioAtivacao = p.raio_ativacao_m > 0f ? p.raio_ativacao_m : original.raioAtivacao;

                // As imagens começam iguais às do .asset; CarregarImagens troca-as se o manifesto tiver imagens.
                copia.imagens = original.imagens;
                copia.legendas = original.legendas;
                copia.video = original.video;

                trigger.dados = copia;

                // A esfera de ativação acompanha o novo raio (o POITrigger só o faz no Editor, no OnValidate).
                SphereCollider esfera = trigger.GetComponent<SphereCollider>();
                if (esfera != null) esfera.radius = copia.raioAtivacao;

                copias[copia.id] = copia;
                aplicados++;
            }
            return aplicados;
        }

        // Texto no idioma escolhido; se estiver vazio em todos os idiomas, fica o que estava no .asset.
        string Escolher(TextoTraduzido t, string original)
        {
            string valor = t != null ? t.Em(Idioma) : null;
            return string.IsNullOrEmpty(valor) ? original : valor;
        }

        // ====================================================================
        // 5. Imagens: descarregar (ou ler da cache) e criar Sprites
        // ====================================================================

        // podeDescarregar = estamos online; versaoMudou = os dados mudaram desde a última cache.
        // No fim chama aoTerminar com o total de imagens carregadas.
        IEnumerator CarregarImagens(Manifesto m, bool podeDescarregar, bool versaoMudou, Action<int> aoTerminar)
        {
            int total = 0;
            HashSet<string> ficheirosUsados = new HashSet<string>();  // para apagar imagens antigas no fim

            try { Directory.CreateDirectory(PastaImagens); }
            catch (Exception e) { Debug.LogWarning("[POIDataManager] Não consegui criar a pasta das imagens: " + e.Message); }

            foreach (POIManifesto p in m.pois)
            {
                POIData copia;
                if (p == null || p.media == null || !copias.TryGetValue(p.id, out copia)) continue;

                // Só as imagens, pela ordem definida no backoffice.
                List<MediaManifesto> lista = p.media
                    .Where(x => x != null && x.tipo == "imagem" && !string.IsNullOrWhiteSpace(x.url))
                    .OrderBy(x => x.ordem)
                    .ToList();
                if (lista.Count == 0) continue;  // sem imagens no manifesto: ficam as do .asset (se houver)

                List<Sprite> sprites = new List<Sprite>();
                List<string> legendas = new List<string>();

                foreach (MediaManifesto media in lista)
                {
                    // Nome do ficheiro em cache: id do POI + "impressão digital" do URL.
                    string ficheiro = Path.Combine(PastaImagens, p.id + "_" + Hash(media.url) + ".img");
                    ficheirosUsados.Add(Path.GetFileName(ficheiro));
                    bool existeEmCache = File.Exists(ficheiro);

                    Texture2D textura = null;

                    // a) Versão igual (ou sem internet): usa o ficheiro guardado.
                    if (existeEmCache && !versaoMudou) textura = LerTextura(ficheiro);

                    // b) Não havia ficheiro, ou a versão mudou: descarrega e guarda.
                    if (textura == null && podeDescarregar)
                    {
                        yield return DescarregarImagem(media.url, ficheiro);
                        textura = texturaRecebida;
                    }

                    // c) O download falhou mas há um ficheiro antigo: melhor do que nada.
                    if (textura == null && existeEmCache) textura = LerTextura(ficheiro);

                    if (textura == null)
                    {
                        Debug.LogWarning("[POIDataManager] Imagem do " + p.id + " indisponível: " + media.url);
                        continue;
                    }

                    criados.Add(textura);
                    Sprite sprite = Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height), new Vector2(0.5f, 0.5f));
                    sprite.name = p.id + "_" + sprites.Count;
                    criados.Add(sprite);

                    sprites.Add(sprite);
                    legendas.Add(media.legenda != null ? media.legenda.Em(Idioma) : "");
                }

                // Só troca as imagens se conseguiu pelo menos uma.
                if (sprites.Count > 0)
                {
                    copia.imagens = sprites.ToArray();
                    copia.legendas = legendas.ToArray();
                    total += sprites.Count;
                }
            }

            // Com dados frescos do servidor, apaga as imagens em cache que já não são usadas.
            if (podeDescarregar) LimparImagensAntigas(ficheirosUsados);
            SincronizarWebGL();

            aoTerminar(total);
        }

        // Descarrega uma imagem e guarda os bytes em "ficheiro". Deixa a textura em texturaRecebida (ou null).
        IEnumerator DescarregarImagem(string url, string ficheiro)
        {
            texturaRecebida = null;
            using (UnityWebRequest pedido = UnityWebRequestTexture.GetTexture(url))
            {
                yield return EnviarComTempoLimite(pedido, tempoLimiteImagemSegundos);

                if (pedido.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("[POIDataManager] Falhou o download da imagem (" + pedido.responseCode + " " + pedido.error + "): " + url);
                    yield break;
                }

                texturaRecebida = DownloadHandlerTexture.GetContent(pedido);

                // Guarda os bytes originais (PNG/JPG) para funcionar sem internet.
                byte[] bytes = pedido.downloadHandler.data;
                if (bytes != null && bytes.Length > 0)
                {
                    try { File.WriteAllBytes(ficheiro, bytes); }
                    catch (Exception e) { Debug.LogWarning("[POIDataManager] Não consegui guardar a imagem em cache: " + e.Message); }
                }
            }
        }

        // Lê uma imagem (PNG/JPG) guardada em disco. Devolve null se falhar.
        static Texture2D LerTextura(string ficheiro)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(ficheiro);
                Texture2D t = new Texture2D(2, 2);  // o tamanho certo é definido pelo LoadImage
                if (t.LoadImage(bytes)) return t;   // LoadImage percebe sozinho se é PNG ou JPG
                Destroy(t);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[POIDataManager] Não consegui ler a imagem " + ficheiro + ": " + e.Message);
            }
            return null;
        }

        // Apaga da pasta de imagens os ficheiros que o manifesto atual já não usa.
        void LimparImagensAntigas(HashSet<string> usados)
        {
            try
            {
                if (!Directory.Exists(PastaImagens)) return;
                foreach (string f in Directory.GetFiles(PastaImagens, "*.img"))
                    if (!usados.Contains(Path.GetFileName(f))) File.Delete(f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[POIDataManager] Não consegui limpar imagens antigas: " + e.Message);
            }
        }

        // "Impressão digital" curta de um texto (FNV-1a de 32 bits, em hexadecimal).
        // Usamos esta em vez de string.GetHashCode porque esta dá SEMPRE o mesmo resultado,
        // em qualquer plataforma e em qualquer execução (precisamos disso para reencontrar o ficheiro).
        static string Hash(string texto)
        {
            uint h = 2166136261;
            foreach (char c in texto) { h ^= c; h *= 16777619; }
            return h.ToString("x8");
        }
    }
}
