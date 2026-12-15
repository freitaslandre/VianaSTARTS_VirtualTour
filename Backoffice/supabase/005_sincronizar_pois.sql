-- ============================================================================
-- 005_sincronizar_pois.sql
-- Sincroniza a tabela poi com os 22 POIs que existem no Unity (P01 a P22).
-- Aplicar depois do 004. Idempotente: pode ser corrido várias vezes.
--
-- Regra principal: NUNCA apaga nem sobrepõe texto que já esteja na base de
-- dados. Só preenche campos vazios, para não perder edições feitas no painel
-- do Supabase (ao contrário do 004, que repõe os valores).
--
-- Origem dos dados:
--   * Títulos, resumos, textos (só PT) e raio: Unity_Project/Assets/Data/POIs/P01..P22.asset.
--     Os .asset não têm textos em inglês: resumo_en/texto_en ficam como estão
--     (o Unity mostra o PT quando o EN está vazio). Os títulos EN de P17..P22
--     são uma tradução provisória, editável no painel.
--   * Posições: posição no mundo dos objetos POI_Pxx da SampleScene (pai "POIs").
--   * Temas: P17..P22 (POIs de materiais: cânhamo, cortiça, palha, painel PR01)
--     usam na cena o tema "Soluções Construtivas" (material MarcadorPOI_Construtivas,
--     #6B8E23). Na cena só existem as 4 cores dos temas do 004, por isso não há
--     tema novo a criar.
--
-- Verificação do esquema: o único limite ao id é  check (id ~ '^P[0-9]{2}$'),
-- que aceita P01..P99. Não é preciso alargar nada para P21 e P22.
-- ============================================================================

begin;

-- ---------------------------------------------------------------------------
-- 1. Temas: garante que os 4 temas existem (com as cores usadas na cena).
--    "do nothing": se já existirem, nome e cor ficam como estão no painel.
-- ---------------------------------------------------------------------------
insert into public.tema (id, nome_pt, nome_en, cor_hex) values
    ('arquitetura',  'Arquitetura e Património', 'Architecture and Heritage', '#B5553C'),
    ('programa',     'Programa Funcional',       'Functional Programme',      '#2F7FB8'),
    ('construtivas', 'Soluções Construtivas',    'Construction Solutions',    '#6B8E23'),
    ('inovacao',     'Inovação',                 'Innovation',                '#8E44AD')
on conflict (id) do nothing;

-- ---------------------------------------------------------------------------
-- 2. Dados dos 22 POIs, tal como estão no Unity (tabela temporária, só existe
--    durante esta sessão).
-- ---------------------------------------------------------------------------
create temporary table dados_unity (
    id         text primary key,
    tema_id    text not null,
    titulo_pt  text not null,
    titulo_en  text not null,
    resumo_pt  text not null,
    texto_pt   text not null,
    pos_x      double precision not null,
    pos_y      double precision not null,
    pos_z      double precision not null,
    raio       double precision not null
) on commit drop;

insert into dados_unity values
    ('P01', 'arquitetura', 'Fachada nascente e entrada', 'East Façade and Entrance',
     'Alçado nascente e entrada do edifício. [a confirmar]',
     E'O Viana S+T+ARTS Center é o antigo Matadouro Municipal de Viana do Castelo, reabilitado.\n\nAlçado nascente, onde fica a entrada.\n\n[a confirmar: elementos preservados, intervenção e materiais da fachada.]',
     22.320, 1.000, -1.700, 5),

    ('P02', 'inovacao', 'Casa Giratória', 'Rotating House',
     'Casa que roda sobre uma plataforma, no exterior do edifício. [a confirmar]',
     E'Casa giratória no exterior do edifício. Nesta visita, um clique na esfera junto ao anel põe-na a rodar.\n\n[a confirmar: função, materiais e funcionamento da rotação.]',
     -10.617, 1.000, -13.800, 5),

    ('P03', 'programa', 'Pátio Exterior, Átrio e Cafetaria', 'Outdoor Courtyard, Atrium and Café',
     'Espaços 200–202 do projeto de execução. [a confirmar]',
     E'Pátio exterior, átrio e cafetaria (espaços 200–202 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: localização exata, função e materiais.]',
     -4.000, 1.000, 20.350, 5),

    ('P04', 'programa', 'Receção', 'Reception',
     'Espaço 010 do projeto de execução. [a confirmar]',
     E'Receção do edifício (espaço 010 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: função, área, materiais e relação com a nave.]',
     3.500, 1.000, -6.200, 3),

    ('P05', 'programa', 'Nave e área de exposição', 'Main Hall and Exhibition Area',
     'Espaço 030 do projeto de execução. [a confirmar]',
     E'Nave e área de exposição (espaço 030 do projeto de execução da MVCC Arquitectos).\n\nÉ aqui que está previsto o quiosque interativo (conceito ainda por validar com os orientadores).\n\n[a confirmar: dimensões, usos e estrutura da cobertura.]',
     9.350, 1.000, -3.000, 3),

    ('P06', 'programa', 'Laboratório de Criação', 'Creative Lab',
     'Espaço 040 do projeto de execução. [a confirmar]',
     E'Laboratório (espaço 040 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: função, área e equipamentos.]',
     3.836, 1.000, 6.450, 3),

    ('P07', 'programa', 'Novo Volume Contemporâneo', 'New Contemporary Volume',
     'Áreas de trabalho, espaços 050/051 do projeto de execução. [a confirmar]',
     E'Novo volume com áreas de trabalho (espaços 050 e 051 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: usos, área e materiais.]',
     -15.503, 1.000, 5.075, 3),

    ('P08', 'programa', 'Piso 1 e Vazio da Nave', 'First Floor and Hall Void',
     'Piso 1, espaços 031/052/053 do projeto de execução. [a confirmar]',
     E'Piso 1 e vazio sobre a nave (espaços 031, 052 e 053 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: usos e relação com a nave.]',
     6.500, 5.500, 4.740, 3),

    ('P09', 'construtivas', 'Terraço e Cobertura Ajardinada', 'Terrace and Green Roof',
     'Terraço e cobertura ajardinada, espaços 400/410. [a confirmar]',
     E'Terraço e cobertura ajardinada (400 e 410 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: camadas da cobertura ajardinada e acessos.]',
     -3.437, 5.500, 13.651, 5),

    ('P10', 'construtivas', 'Cobertura e Estrutura da Nave', 'Hall Roof and Structure',
     'Cobertura e estrutura de madeira da nave (corte ARQ 051). [a confirmar]',
     E'Cobertura e estrutura da nave, representadas no corte ARQ 051.\n\n[a confirmar: camadas, espessuras e materiais.]',
     16.000, 1.000, 4.740, 3),

    ('P11', 'construtivas', 'Pavimento Radiante e Envolvente Térmica', 'Underfloor Heating and Thermal Envelope',
     'Solução térmica do pavimento e da envolvente (corte ARQ 051). [a confirmar]',
     E'Pavimento radiante e envolvente térmica (corte ARQ 051).\n\n[a confirmar: sistema, materiais e espessuras.]',
     12.997, 1.000, -4.100, 3),

    ('P12', 'construtivas', 'Madeira e Acabamentos Interiores', 'Timber and Interior Finishes',
     'Madeira e acabamentos interiores (ARQ 041). [a confirmar]',
     E'Madeira e acabamentos interiores (folha ARQ 041).\n\n[a confirmar: espécies de madeira e acabamentos.]',
     1.500, 1.000, -4.100, 3),

    ('P13', 'arquitetura', 'Antes e Depois da Reabilitação', 'Before and After the Rehabilitation',
     'O antigo Matadouro antes e depois da reabilitação. [a confirmar]',
     E'Comparação entre o antigo Matadouro Municipal e o edifício reabilitado (folhas de demolições ARQ 002–004).\n\n[a confirmar: o que foi demolido, mantido e acrescentado.]',
     21.773, 1.000, 5.936, 5),

    ('P14', 'arquitetura', 'Pilastras, Coruchéus e Letreiro', 'Pilasters, Pinnacles and Lettering',
     'Elementos da fachada nascente. [a confirmar]',
     E'Pilastras, coruchéus e letreiro da fachada nascente.\n\n[a confirmar: elementos originais e restauro.]',
     21.773, 1.000, -5.323, 5),

    ('P15', 'construtivas', 'Janelas Trapezoidais e Caixilharia', 'Trapezoidal Windows and Frames',
     'Janelas e caixilharia (ARQ 031–033). [a confirmar]',
     E'Janelas trapezoidais e caixilharia (folhas ARQ 031–033).\n\n[a confirmar: materiais, vidro e desenho original.]',
     21.305, 1.000, -13.671, 5),

    ('P16', 'programa', 'Escada Exterior e Acesso ao Terraço', 'Outdoor Staircase and Terrace Access',
     'Escada exterior norte, de acesso ao terraço. [a confirmar]',
     E'Escada exterior norte, que dá acesso ao terraço.\n\n[a confirmar: materiais e condições de uso.]',
     -9.900, 1.000, 25.982, 5),

    -- POIs de materiais (painéis no modelo)
    ('P17', 'construtivas', 'Cânhamo: Sala do Meio', 'Hemp: Middle Room',
     'Painel que mostra o cânhamo na parede. [a confirmar]',
     E'Neste ponto o modelo mostra o cânhamo usado na parede.\n\n[a confirmar: composição, espessura, função e onde é aplicado.]',
     -12.972, 1.000, 5.195, 3),

    ('P18', 'construtivas', 'Cânhamo: Sala Norte', 'Hemp: North Room',
     'Painel que mostra o cânhamo na parede. [a confirmar]',
     E'Neste ponto o modelo mostra o cânhamo usado na parede.\n\n[a confirmar: composição, espessura, função e onde é aplicado.]',
     -18.025, 1.000, 6.422, 3),

    ('P19', 'construtivas', 'Cânhamo: Exterior junto às Escadas', 'Hemp: Outside by the Stairs',
     'Painel exterior que mostra o cânhamo na parede. [a confirmar]',
     E'Neste ponto, no exterior, o modelo mostra o cânhamo usado na parede.\n\n[a confirmar: composição, espessura, função e proteção ao exterior.]',
     -9.985, 1.000, 24.700, 5),

    ('P20', 'construtivas', 'Cortiça: Nave', 'Cork: Main Hall',
     'Painel que mostra a cortiça na parede da nave. [a confirmar]',
     E'Neste ponto o modelo mostra a cortiça usada na parede da nave.\n\n[a confirmar: espessura, função térmica ou acústica e origem.]',
     5.450, 1.000, 4.760, 3),

    ('P21', 'construtivas', 'Palha: Sala do Meio', 'Straw: Middle Room',
     'Painel que mostra a palha na parede. [a confirmar]',
     E'Neste ponto o modelo mostra a palha usada na parede.\n\n[a confirmar: composição, espessura, função e onde é aplicada.]',
     -12.968, 1.000, -4.232, 3),

    ('P22', 'construtivas', 'Painel PR01: Salão', 'Panel PR01: Hall',
     'Painel PR01 do salão. [a confirmar]',
     E'Painel identificado no modelo como PR01.\n\n[a confirmar: o que representa o painel PR01 e os seus materiais.]',
     -18.094, 1.000, -5.524, 3);

-- ---------------------------------------------------------------------------
-- 3. POIs que ainda não existem (P17..P22): inseridos completos e ativos.
--    "do nothing": se já existirem, não se mexe aqui (o passo 4 trata deles).
-- ---------------------------------------------------------------------------
insert into public.poi (
    id, tema_id, titulo_pt, titulo_en, resumo_pt, texto_pt,
    pos_x, pos_y, pos_z, raio_ativacao_m, ativo
)
select id, tema_id, titulo_pt, titulo_en, resumo_pt, texto_pt,
       pos_x, pos_y, pos_z, raio, true
from dados_unity
on conflict (id) do nothing;

-- ---------------------------------------------------------------------------
-- 4. POIs que já existem: só se preenche o que está vazio.
--    No SET, "p.campo" é sempre o valor ANTIGO da linha (antes do update).
--
--    * Textos: coalesce(nullif(valor_atual, ''), valor_do_unity) -> só entra o
--      texto do Unity se o campo estiver vazio ou nulo.
--    * Posição 0,0,0 conta como vazia -> passa a ser a posição da cena.
--    * P01, P04, P05: a posição só é trocada se ainda for a do 004 (semente).
--      Se já tiver sido mudada no painel, fica como está.
--    * Raio: só se muda nos POIs que ainda estavam por colocar (posição 0,0,0),
--      porque nesses o raio era o valor por omissão (3).
--    * Ativo: um POI que estava por colocar passa a ativo se ficar com texto.
--      Um POI já colocado mantém o ativo que tiver (pode ter sido desligado
--      de propósito no painel).
-- ---------------------------------------------------------------------------
with estado as (
    select p.id,
           (p.pos_x = 0 and p.pos_y = 0 and p.pos_z = 0) as pos_vazia,
           (p.id, p.pos_x, p.pos_y, p.pos_z) in (
               ('P01', 20.6::float8, 1::float8,  0.3::float8),
               ('P04', 2.85::float8, 1::float8, -9.05::float8),
               ('P05', 9.35::float8, 1::float8,  0.3::float8)) as pos_semente
    from public.poi p
)
update public.poi p
set titulo_pt = coalesce(nullif(p.titulo_pt, ''), d.titulo_pt),
    titulo_en = coalesce(nullif(p.titulo_en, ''), d.titulo_en),
    resumo_pt = coalesce(nullif(p.resumo_pt, ''), d.resumo_pt),
    texto_pt  = coalesce(nullif(p.texto_pt,  ''), d.texto_pt),
    pos_x = case when e.pos_vazia or e.pos_semente then d.pos_x else p.pos_x end,
    pos_y = case when e.pos_vazia or e.pos_semente then d.pos_y else p.pos_y end,
    pos_z = case when e.pos_vazia or e.pos_semente then d.pos_z else p.pos_z end,
    raio_ativacao_m = case when e.pos_vazia then d.raio else p.raio_ativacao_m end,
    ativo = p.ativo
            or (e.pos_vazia and coalesce(nullif(p.texto_pt, ''), d.texto_pt) <> '')
from dados_unity d
join estado e on e.id = d.id
where p.id = d.id
  -- Só toca nas linhas que têm alguma coisa para preencher. Assim, na segunda
  -- vez que se corre, nenhuma linha muda (nem o atualizado_em do trigger).
  and (   coalesce(p.titulo_pt, '') = ''
       or coalesce(p.titulo_en, '') = ''
       or coalesce(p.resumo_pt, '') = ''
       or coalesce(p.texto_pt,  '') = ''
       or e.pos_vazia
       or e.pos_semente);

commit;

-- ---------------------------------------------------------------------------
-- Verificação (opcional): correr à parte para ver o resultado.
-- ---------------------------------------------------------------------------
-- select id, tema_id, titulo_pt, ativo, pos_x, pos_y, pos_z, raio_ativacao_m,
--        length(texto_pt) as texto_pt_chars
-- from public.poi order by id;
