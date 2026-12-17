// ============================================================================
// Backoffice da Visita Virtual Viana S+T+ARTS
// Edita os POIs e as suas imagens diretamente no Supabase.
//
// Segurança: usa SÓ a chave pública (publishable), a mesma do Unity
// (Assets/Data/ConfigSupabase.asset). Sem login, as regras RLS
// (Backoffice/supabase/002_seguranca.sql) só deixam ler conteúdos ativos.
// Com login (conta criada no painel do Supabase), o utilizador pode escrever.
// ============================================================================

(function () {
  "use strict";

  // --------------------------------------------------------------------------
  // Configuração
  // --------------------------------------------------------------------------
  const SUPABASE_URL = "https://gpdyxgmwufnnsbekjxax.supabase.co";
  const SUPABASE_CHAVE_PUBLICA = "sb_publishable_lQEbL_3dIfBCuUDkssERWg_EXnVehyS";

  const BUCKET = "media";
  const TAMANHO_MAX_MB = 5;
  const TIPOS_PERMITIDOS = {
    "image/jpeg": ["jpg", "jpeg"],
    "image/png": ["png"],
    "image/webp": ["webp"],
  };

  // Campos editáveis do POI (nome da coluna -> id do elemento no formulário)
  const CAMPOS_TEXTO = {
    titulo_pt: "ed-titulo-pt",
    titulo_en: "ed-titulo-en",
    resumo_pt: "ed-resumo-pt",
    resumo_en: "ed-resumo-en",
    texto_pt: "ed-texto-pt",
    texto_en: "ed-texto-en",
  };

  // --------------------------------------------------------------------------
  // Estado
  // --------------------------------------------------------------------------
  const $ = (id) => document.getElementById(id);
  let sb = null;
  let temas = [];          // [{id, nome_pt}]
  let pois = [];           // linhas resumidas para a lista
  let poiAtual = null;     // linha completa do POI aberto no editor
  let mediaAtual = [];     // media do POI aberto
  let versaoDados = null;  // versao_dados do manifesto
  let ocupado = false;

  // --------------------------------------------------------------------------
  // Utilitários de interface
  // --------------------------------------------------------------------------
  function mostrarMensagem(el, texto, tipo) {
    el.textContent = texto;
    el.className = "mensagem " + (tipo || "");
    el.hidden = !texto;
  }

  function mostrarMensagemDetalhada(el, linhas, tipo) {
    el.replaceChildren();
    linhas.forEach((l, i) => {
      const p = document.createElement(i === 0 ? "strong" : "p");
      p.textContent = l;
      el.appendChild(p);
    });
    el.className = "mensagem " + (tipo || "");
    el.hidden = linhas.length === 0;
  }

  function textoErro(erro) {
    if (!erro) return "Erro desconhecido.";
    const msg = erro.message || String(erro);
    if (/JWT|token|not authenticated|401/i.test(msg)) {
      return "A sessão expirou ou não é válida. Termine a sessão e entre de novo.";
    }
    if (/row-level security|permission denied|403|Unauthorized/i.test(msg)) {
      return "Sem permissão para esta operação (" + msg + ").";
    }
    if (/Failed to fetch|NetworkError|network/i.test(msg)) {
      return "Não foi possível contactar o servidor. Verifique a ligação à Internet.";
    }
    return msg;
  }

  function definirOcupado(valor) {
    ocupado = valor;
    ["btn-gravar", "btn-repor", "btn-carregar"].forEach((id) => { $(id).disabled = valor; });
    document.querySelectorAll(".lista-media button").forEach((b) => { b.disabled = valor; });
  }

  function versaoCurta(v) {
    return v ? v.substring(0, 8) : "?";
  }

  // --------------------------------------------------------------------------
  // Arranque e sessão
  // --------------------------------------------------------------------------
  async function iniciar() {
    if (!window.supabase || !window.supabase.createClient) {
      $("carregar-inicial").textContent =
        "Não foi possível carregar a biblioteca do Supabase (cdn.jsdelivr.net). Verifique a ligação e recarregue a página.";
      return;
    }

    sb = window.supabase.createClient(SUPABASE_URL, SUPABASE_CHAVE_PUBLICA, {
      auth: { persistSession: true, autoRefreshToken: true, detectSessionInUrl: false },
    });

    $("max-mb").textContent = String(TAMANHO_MAX_MB);
    ligarEventos();

    const { data } = await sb.auth.getSession();
    await aplicarSessao(data.session);

    sb.auth.onAuthStateChange((evento, sessao) => {
      if (evento === "SIGNED_OUT") aplicarSessao(null);
      else if (evento === "SIGNED_IN" && $("app").hidden) aplicarSessao(sessao);
    });
  }

  async function aplicarSessao(sessao) {
    $("carregar-inicial").hidden = true;
    if (!sessao) {
      $("app").hidden = true;
      $("ecra-login").hidden = false;
      poiAtual = null;
      $("login-email").focus();
      return;
    }
    $("ecra-login").hidden = true;
    $("app").hidden = false;
    $("utilizador").textContent = sessao.user && sessao.user.email ? sessao.user.email : "";
    await carregarDadosIniciais();
  }

  async function entrar(ev) {
    ev.preventDefault();
    const email = $("login-email").value.trim();
    const pass = $("login-pass").value;
    const erroEl = $("login-erro");
    if (!email || !pass) {
      mostrarMensagem(erroEl, "Preencha o e-mail e a palavra-passe.", "erro");
      return;
    }
    $("btn-entrar").disabled = true;
    mostrarMensagem(erroEl, "", "");
    const { data, error } = await sb.auth.signInWithPassword({ email, password: pass });
    $("btn-entrar").disabled = false;
    if (error) {
      const msg = /Invalid login credentials/i.test(error.message)
        ? "E-mail ou palavra-passe incorretos."
        : /Email not confirmed/i.test(error.message)
          ? "O e-mail desta conta ainda não foi confirmado."
          : textoErro(error);
      mostrarMensagem(erroEl, msg, "erro");
      return;
    }
    $("login-pass").value = "";
    await aplicarSessao(data.session);
  }

  async function sair() {
    if (temAlteracoes() && !confirm("Há alterações por gravar neste POI. Terminar a sessão na mesma?")) return;
    await sb.auth.signOut();
    await aplicarSessao(null);
  }

  // --------------------------------------------------------------------------
  // Dados: temas, lista de POIs, manifesto
  // --------------------------------------------------------------------------
  async function carregarDadosIniciais() {
    mostrarMensagem($("aviso-global"), "", "");
    const [rTemas, rPois] = await Promise.all([
      sb.from("tema").select("id, nome_pt").order("id"),
      sb.from("poi").select("id, titulo_pt, tema_id, ativo").order("id"),
    ]);
    if (rTemas.error || rPois.error) {
      mostrarMensagem($("aviso-global"), "Erro a carregar os dados: " + textoErro(rTemas.error || rPois.error), "erro");
      return;
    }
    temas = rTemas.data || [];
    pois = rPois.data || [];
    preencherTemas();
    desenharLista();
    atualizarVersao();
  }

  async function obterVersao() {
    const { data, error } = await sb.rpc("get_manifesto");
    if (error) throw error;
    return data && data.versao_dados ? data.versao_dados : null;
  }

  async function atualizarVersao() {
    try {
      versaoDados = await obterVersao();
      $("versao-dados").textContent = versaoCurta(versaoDados);
    } catch (e) {
      $("versao-dados").textContent = "erro";
    }
    return versaoDados;
  }

  // Depois de gravar: compara a versão antes/depois e explica o que acontece na app.
  async function mensagemVersao(versaoAntes, poiAtivo) {
    let depois;
    try {
      depois = await obterVersao();
    } catch (e) {
      return "Não foi possível confirmar a versão dos dados (" + textoErro(e) + ").";
    }
    versaoDados = depois;
    $("versao-dados").textContent = versaoCurta(depois);
    if (depois && depois !== versaoAntes) {
      return "Versão dos dados: " + versaoCurta(versaoAntes) + " → " + versaoCurta(depois) +
        ". A app vai receber estas alterações na próxima vez que abrir com Internet.";
    }
    if (!poiAtivo) {
      return "Versão dos dados: " + versaoCurta(depois) + " (sem alteração). Este POI está inativo, por isso não aparece na app.";
    }
    return "Versão dos dados: " + versaoCurta(depois) + " (sem alteração no que a app recebe).";
  }

  function nomeTema(id) {
    const t = temas.find((x) => x.id === id);
    return t ? t.nome_pt : id;
  }

  function preencherTemas() {
    const sel = $("ed-tema");
    sel.replaceChildren();
    temas.forEach((t) => {
      const o = document.createElement("option");
      o.value = t.id;
      o.textContent = t.nome_pt + " (" + t.id + ")";
      sel.appendChild(o);
    });
  }

  function desenharLista() {
    const filtro = $("pesquisa").value.trim().toLowerCase();
    const ul = $("lista-pois");
    ul.replaceChildren();
    const visiveis = pois.filter((p) =>
      !filtro ||
      p.id.toLowerCase().includes(filtro) ||
      (p.titulo_pt || "").toLowerCase().includes(filtro));

    visiveis.forEach((p) => {
      const li = document.createElement("li");
      const b = document.createElement("button");
      b.type = "button";
      b.className = "item-poi" + (poiAtual && poiAtual.id === p.id ? " selecionado" : "");
      b.addEventListener("click", () => abrirPoi(p.id));

      const linha1 = document.createElement("span");
      linha1.className = "item-linha1";
      const id = document.createElement("span");
      id.className = "id-poi";
      id.textContent = p.id;
      const estado = document.createElement("span");
      estado.className = "etiqueta " + (p.ativo ? "ativo" : "inativo");
      estado.textContent = p.ativo ? "Ativo" : "Inativo";
      linha1.append(id, estado);

      const titulo = document.createElement("span");
      titulo.className = "item-titulo";
      titulo.textContent = p.titulo_pt || "(sem título)";

      const tema = document.createElement("span");
      tema.className = "item-tema";
      tema.textContent = nomeTema(p.tema_id);

      b.append(linha1, titulo, tema);
      li.appendChild(b);
      ul.appendChild(li);
    });
    $("lista-vazia").hidden = visiveis.length > 0;
  }

  // --------------------------------------------------------------------------
  // Editor do POI
  // --------------------------------------------------------------------------
  function valoresFormulario() {
    const v = {};
    Object.keys(CAMPOS_TEXTO).forEach((col) => { v[col] = $(CAMPOS_TEXTO[col]).value; });
    v.tema_id = $("ed-tema").value;
    v.raio_ativacao_m = parseFloat(String($("ed-raio").value).replace(",", "."));
    v.ativo = $("ed-ativo").checked;
    return v;
  }

  function alteracoes() {
    if (!poiAtual) return {};
    const v = valoresFormulario();
    const dif = {};
    Object.keys(v).forEach((k) => {
      const original = poiAtual[k];
      const igual = k === "raio_ativacao_m" ? Number(original) === v[k] : original === v[k];
      if (!igual) dif[k] = v[k];
    });
    return dif;
  }

  function temAlteracoes() {
    return Object.keys(alteracoes()).length > 0;
  }

  function atualizarEstadoGravacao() {
    $("ed-estado-gravacao").textContent = temAlteracoes() ? "Alterações por gravar" : "";
  }

  function preencherFormulario(p) {
    Object.keys(CAMPOS_TEXTO).forEach((col) => { $(CAMPOS_TEXTO[col]).value = p[col] || ""; });
    $("ed-tema").value = p.tema_id;
    $("ed-raio").value = p.raio_ativacao_m;
    $("ed-ativo").checked = !!p.ativo;
    $("ed-id").textContent = p.id;
    $("ed-titulo-cab").textContent = p.titulo_pt || "";
    atualizarEstadoGravacao();
  }

  async function abrirPoi(id) {
    if (ocupado) return;
    if (poiAtual && poiAtual.id !== id && temAlteracoes() &&
        !confirm("Há alterações por gravar em " + poiAtual.id + ". Descartar e abrir " + id + "?")) {
      return;
    }
    const { data, error } = await sb
      .from("poi")
      .select("id, tema_id, titulo_pt, titulo_en, resumo_pt, resumo_en, texto_pt, texto_en, raio_ativacao_m, ativo, atualizado_em")
      .eq("id", id)
      .single();
    if (error) {
      mostrarMensagem($("aviso-global"), "Erro a abrir " + id + ": " + textoErro(error), "erro");
      return;
    }
    poiAtual = data;
    preencherFormulario(data);
    mostrarMensagem($("ed-mensagem"), "", "");
    mostrarMensagem($("media-mensagem"), "", "");
    $("editor-vazio").hidden = true;
    $("editor").hidden = false;
    desenharLista();
    await carregarMedia();
  }

  async function gravar(ev) {
    ev.preventDefault();
    if (!poiAtual || ocupado) return;
    const msgEl = $("ed-mensagem");
    const dif = alteracoes();

    if (Object.keys(dif).length === 0) {
      mostrarMensagem(msgEl, "Não há alterações para gravar.", "info");
      return;
    }
    if ("raio_ativacao_m" in dif && !(dif.raio_ativacao_m > 0)) {
      mostrarMensagem(msgEl, "O raio de ativação tem de ser um número maior que 0.", "erro");
      $("ed-raio").focus();
      return;
    }
    if (!temas.some((t) => t.id === $("ed-tema").value)) {
      mostrarMensagem(msgEl, "Escolha um tema válido.", "erro");
      return;
    }

    const nomes = {
      titulo_pt: "título PT", titulo_en: "título EN", resumo_pt: "resumo PT", resumo_en: "resumo EN",
      texto_pt: "texto PT", texto_en: "texto EN", tema_id: "tema", raio_ativacao_m: "raio", ativo: "ativo/inativo",
    };
    const lista = Object.keys(dif).map((k) => nomes[k] || k).join(", ");
    if (!confirm("Gravar as alterações em " + poiAtual.id + "?\n\nCampos alterados: " + lista)) return;

    definirOcupado(true);
    mostrarMensagem(msgEl, "A gravar…", "info");
    const versaoAntes = versaoDados || (await atualizarVersao());

    const { data, error } = await sb
      .from("poi")
      .update(dif)
      .eq("id", poiAtual.id)
      .select("id, tema_id, titulo_pt, titulo_en, resumo_pt, resumo_en, texto_pt, texto_en, raio_ativacao_m, ativo, atualizado_em");

    if (error || !data || data.length === 0) {
      definirOcupado(false);
      const motivo = error ? textoErro(error) : "nenhuma linha foi alterada (sem permissão ou POI inexistente).";
      mostrarMensagem(msgEl, "Erro: as alterações NÃO foram gravadas. " + motivo, "erro");
      return;
    }

    poiAtual = data[0];
    const i = pois.findIndex((p) => p.id === poiAtual.id);
    if (i >= 0) {
      pois[i] = { id: poiAtual.id, titulo_pt: poiAtual.titulo_pt, tema_id: poiAtual.tema_id, ativo: poiAtual.ativo };
    }
    preencherFormulario(poiAtual);
    desenharLista();

    const sobreVersao = await mensagemVersao(versaoAntes, poiAtual.ativo);
    definirOcupado(false);
    mostrarMensagemDetalhada(msgEl, ["Alterações gravadas com sucesso em " + poiAtual.id + ".", sobreVersao], "sucesso");
  }

  function repor() {
    if (!poiAtual) return;
    if (temAlteracoes() && !confirm("Descartar as alterações por gravar?")) return;
    preencherFormulario(poiAtual);
    mostrarMensagem($("ed-mensagem"), "", "");
  }

  // --------------------------------------------------------------------------
  // Media
  // --------------------------------------------------------------------------
  // Caminho do ficheiro dentro do bucket, a partir do URL público.
  // Devolve null se o URL não for deste projeto/bucket (ex.: imagem externa).
  function caminhoNoBucket(url) {
    const prefixo = SUPABASE_URL + "/storage/v1/object/public/" + BUCKET + "/";
    if (typeof url !== "string" || !url.startsWith(prefixo)) return null;
    const resto = url.substring(prefixo.length).split("?")[0];
    try { return decodeURIComponent(resto); } catch (e) { return resto; }
  }

  async function carregarMedia() {
    if (!poiAtual) return;
    const { data, error } = await sb
      .from("media")
      .select("id, poi_id, tipo, url, legenda_pt, legenda_en, ordem")
      .eq("poi_id", poiAtual.id)
      .order("ordem")
      .order("id");
    if (error) {
      mostrarMensagem($("media-mensagem"), "Erro a carregar as imagens: " + textoErro(error), "erro");
      return;
    }
    mediaAtual = data || [];
    desenharMedia();
  }

  function desenharMedia() {
    const ul = $("lista-media");
    ul.replaceChildren();
    mediaAtual.forEach((m, i) => {
      const li = document.createElement("li");
      li.className = "item-media";

      const vista = document.createElement("div");
      vista.className = "media-vista";
      if (m.tipo === "imagem") {
        const img = document.createElement("img");
        img.src = m.url;
        img.alt = m.legenda_pt || "Imagem " + (i + 1);
        img.loading = "lazy";
        vista.appendChild(img);
      } else {
        vista.textContent = m.tipo;
      }

      const info = document.createElement("div");
      info.className = "media-info";
      const pos = document.createElement("strong");
      pos.textContent = (i + 1) + ". " + (m.tipo === "imagem" ? "Imagem" : m.tipo);
      const leg = document.createElement("span");
      leg.textContent = m.legenda_pt || "(sem legenda)";
      const link = document.createElement("a");
      link.href = m.url;
      link.target = "_blank";
      link.rel = "noopener noreferrer";
      link.textContent = "Abrir ficheiro";
      info.append(pos, leg, link);

      const acoes = document.createElement("div");
      acoes.className = "media-acoes";
      const cima = botao("↑", "Subir", () => mover(i, -1));
      cima.disabled = i === 0 || ocupado;
      const baixo = botao("↓", "Descer", () => mover(i, +1));
      baixo.disabled = i === mediaAtual.length - 1 || ocupado;
      const apagar = botao("Apagar", "Apagar esta imagem", () => apagarMedia(m));
      apagar.classList.add("perigo");
      apagar.disabled = ocupado;
      acoes.append(cima, baixo, apagar);

      li.append(vista, info, acoes);
      ul.appendChild(li);
    });
    $("media-vazia").hidden = mediaAtual.length > 0;
  }

  function botao(texto, titulo, aoClicar) {
    const b = document.createElement("button");
    b.type = "button";
    b.className = "btn pequeno";
    b.textContent = texto;
    b.title = titulo;
    b.setAttribute("aria-label", titulo);
    b.addEventListener("click", aoClicar);
    return b;
  }

  // Troca a posição de duas imagens e regrava "ordem" (0, 1, 2, …) nas que mudaram.
  async function mover(indice, delta) {
    const j = indice + delta;
    if (ocupado || j < 0 || j >= mediaAtual.length) return;
    const nova = mediaAtual.slice();
    [nova[indice], nova[j]] = [nova[j], nova[indice]];

    const mudancas = [];
    nova.forEach((m, k) => { if (m.ordem !== k) mudancas.push({ id: m.id, ordem: k }); });

    definirOcupado(true);
    mostrarMensagem($("media-mensagem"), "A gravar a nova ordem…", "info");
    const versaoAntes = versaoDados;
    let falhou = null;
    for (const c of mudancas) {
      const { data, error } = await sb.from("media").update({ ordem: c.ordem }).eq("id", c.id).select("id");
      if (error || !data || data.length === 0) { falhou = error || new Error("sem permissão para alterar a ordem."); break; }
    }
    await carregarMedia();
    if (falhou) {
      definirOcupado(false);
      desenharMedia();
      mostrarMensagem($("media-mensagem"), "Erro: a ordem não foi gravada por completo. " + textoErro(falhou), "erro");
      return;
    }
    const sobreVersao = await mensagemVersao(versaoAntes, poiAtual.ativo);
    definirOcupado(false);
    desenharMedia();
    mostrarMensagemDetalhada($("media-mensagem"), ["Ordem gravada.", sobreVersao], "sucesso");
  }

  async function apagarMedia(m) {
    if (ocupado) return;
    const caminho = caminhoNoBucket(m.url);
    const aviso = caminho
      ? "Apagar esta imagem?\n\nO registo e o ficheiro no Storage (" + caminho + ") vão ser apagados. Não é possível desfazer."
      : "Apagar este registo?\n\nO ficheiro não está no bucket \"media\" deste projeto, por isso só o registo é apagado. Não é possível desfazer.";
    if (!confirm(aviso)) return;

    definirOcupado(true);
    mostrarMensagem($("media-mensagem"), "A apagar…", "info");
    const versaoAntes = versaoDados;

    // 1.º o registo (para a app deixar logo de pedir o ficheiro), 2.º o ficheiro.
    const { data, error } = await sb.from("media").delete().eq("id", m.id).select("id");
    if (error || !data || data.length === 0) {
      definirOcupado(false);
      mostrarMensagem($("media-mensagem"), "Erro: a imagem NÃO foi apagada. " +
        (error ? textoErro(error) : "Sem permissão ou registo inexistente."), "erro");
      return;
    }

    let avisoFicheiro = "";
    if (caminho) {
      const r = await sb.storage.from(BUCKET).remove([caminho]);
      if (r.error) {
        avisoFicheiro = "Atenção: o registo foi apagado, mas o ficheiro ficou no Storage (" + textoErro(r.error) + ").";
      } else if (!r.data || r.data.length === 0) {
        avisoFicheiro = "Atenção: o registo foi apagado, mas o ficheiro não foi encontrado no Storage.";
      }
    }

    await carregarMedia();
    const sobreVersao = await mensagemVersao(versaoAntes, poiAtual.ativo);
    definirOcupado(false);
    desenharMedia();
    const linhas = ["Imagem apagada."];
    if (avisoFicheiro) linhas.push(avisoFicheiro);
    linhas.push(sobreVersao);
    mostrarMensagemDetalhada($("media-mensagem"), linhas, avisoFicheiro ? "info" : "sucesso");
  }

  function validarFicheiro(f) {
    const ext = (f.name.split(".").pop() || "").toLowerCase();
    const exts = TIPOS_PERMITIDOS[f.type];
    if (!exts || !exts.includes(ext)) {
      return f.name + ": tipo não permitido (só JPG, PNG ou WebP).";
    }
    if (f.size > TAMANHO_MAX_MB * 1024 * 1024) {
      return f.name + ": tem " + (f.size / 1048576).toFixed(1) + " MB (máximo " + TAMANHO_MAX_MB + " MB).";
    }
    if (f.size === 0) return f.name + ": ficheiro vazio.";
    return null;
  }

  function nomeUnico(ext) {
    const aleatorio = Array.from(crypto.getRandomValues(new Uint8Array(4)))
      .map((b) => b.toString(16).padStart(2, "0")).join("");
    return Date.now() + "-" + aleatorio + "." + ext;
  }

  async function carregarImagens() {
    if (!poiAtual || ocupado) return;
    const input = $("media-ficheiros");
    const ficheiros = Array.from(input.files || []);
    const msgEl = $("media-mensagem");
    if (ficheiros.length === 0) {
      mostrarMensagem(msgEl, "Escolha pelo menos uma imagem.", "erro");
      return;
    }
    const erros = ficheiros.map(validarFicheiro).filter(Boolean);
    if (erros.length) {
      mostrarMensagemDetalhada(msgEl, ["Nenhuma imagem foi carregada:"].concat(erros), "erro");
      return;
    }
    if (!confirm("Carregar " + ficheiros.length + " imagem(ns) para " + poiAtual.id + "?")) return;

    definirOcupado(true);
    const versaoAntes = versaoDados;
    const legendaPt = $("media-legenda-pt").value.trim();
    const legendaEn = $("media-legenda-en").value.trim();
    let proximaOrdem = mediaAtual.reduce((max, m) => Math.max(max, m.ordem), -1) + 1;
    let ok = 0;
    const falhas = [];

    for (const f of ficheiros) {
      mostrarMensagem(msgEl, "A carregar " + f.name + "…", "info");
      const ext = f.name.split(".").pop().toLowerCase().replace("jpeg", "jpg");
      const caminho = poiAtual.id + "/" + nomeUnico(ext);

      const up = await sb.storage.from(BUCKET).upload(caminho, f, {
        contentType: f.type, cacheControl: "31536000", upsert: false,
      });
      if (up.error) { falhas.push(f.name + ": " + textoErro(up.error)); continue; }

      const url = sb.storage.from(BUCKET).getPublicUrl(caminho).data.publicUrl;
      const ins = await sb.from("media").insert({
        poi_id: poiAtual.id, tipo: "imagem", url: url,
        legenda_pt: legendaPt, legenda_en: legendaEn, ordem: proximaOrdem,
      }).select("id");

      if (ins.error || !ins.data || ins.data.length === 0) {
        // O registo falhou: retira o ficheiro para não ficar perdido no Storage.
        await sb.storage.from(BUCKET).remove([caminho]);
        falhas.push(f.name + ": " + (ins.error ? textoErro(ins.error) : "o registo não foi criado."));
        continue;
      }
      proximaOrdem++;
      ok++;
    }

    await carregarMedia();
    const linhas = [];
    if (ok) {
      input.value = "";
      $("media-legenda-pt").value = "";
      $("media-legenda-en").value = "";
      linhas.push(ok + " imagem(ns) carregada(s) com sucesso.");
    }
    if (falhas.length) linhas.push(...(ok ? ["Algumas falharam:"] : ["Nenhuma imagem foi carregada:"]), ...falhas);
    if (ok) linhas.push(await mensagemVersao(versaoAntes, poiAtual.ativo));
    definirOcupado(false);
    desenharMedia();
    mostrarMensagemDetalhada(msgEl, linhas, falhas.length ? (ok ? "info" : "erro") : "sucesso");
  }

  // --------------------------------------------------------------------------
  // Eventos
  // --------------------------------------------------------------------------
  function ligarEventos() {
    $("form-login").addEventListener("submit", entrar);
    $("btn-sair").addEventListener("click", sair);
    $("pesquisa").addEventListener("input", desenharLista);
    $("form-poi").addEventListener("submit", gravar);
    $("form-poi").addEventListener("input", atualizarEstadoGravacao);
    $("form-poi").addEventListener("change", atualizarEstadoGravacao);
    $("btn-repor").addEventListener("click", repor);
    $("btn-carregar").addEventListener("click", carregarImagens);
    window.addEventListener("beforeunload", (e) => {
      if (temAlteracoes()) { e.preventDefault(); e.returnValue = ""; }
    });
  }

  iniciar();
})();
