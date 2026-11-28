-- ============================================================================
-- 001_schema.sql
-- Tabelas da base de dados da visita virtual ao Viana S+T+ARTS Center.
-- Aplicar primeiro. Pode ser corrido mais do que uma vez (usa "if not exists").
-- ============================================================================

-- ---------------------------------------------------------------------------
-- tema: os 4 temas dos POIs (arquitetura, programa, construtivas, inovacao)
-- ---------------------------------------------------------------------------
create table if not exists public.tema (
    id       text primary key,              -- ex.: 'arquitetura'
    nome_pt  text not null,
    nome_en  text not null default '',
    cor_hex  text not null default '#888888'
             check (cor_hex ~ '^#[0-9A-Fa-f]{6}$')
);

-- ---------------------------------------------------------------------------
-- poi: um ponto de interesse da visita
-- ---------------------------------------------------------------------------
create table if not exists public.poi (
    id               text primary key check (id ~ '^P[0-9]{2}$'),   -- 'P01'..'P20'
    tema_id          text not null references public.tema(id),
    titulo_pt        text not null default '',
    titulo_en        text not null default '',
    resumo_pt        text not null default '',
    resumo_en        text not null default '',
    texto_pt         text not null default '',
    texto_en         text not null default '',
    -- posição do POI no mundo do Unity (metros)
    pos_x            double precision not null default 0,
    pos_y            double precision not null default 0,
    pos_z            double precision not null default 0,
    raio_ativacao_m  double precision not null default 3 check (raio_ativacao_m > 0),
    -- ponto de vista sugerido para a câmara (opcional)
    cam_pos_x        double precision,
    cam_pos_y        double precision,
    cam_pos_z        double precision,
    cam_rot_x        double precision,
    cam_rot_y        double precision,
    cam_rot_z        double precision,
    ativo            boolean not null default true,
    atualizado_em    timestamptz not null default now()
);

create index if not exists poi_tema_id_idx on public.poi (tema_id);

-- Trigger: sempre que um POI é alterado, atualizado_em passa a ser "agora".
create or replace function public.tocar_atualizado_em()
returns trigger
language plpgsql
as $$
begin
    new.atualizado_em := now();
    return new;
end;
$$;

drop trigger if exists poi_atualizado_em on public.poi;
create trigger poi_atualizado_em
    before update on public.poi
    for each row execute function public.tocar_atualizado_em();

-- ---------------------------------------------------------------------------
-- media: imagens, vídeos, modelos 3D e comparações antes/depois de cada POI
-- ---------------------------------------------------------------------------
create table if not exists public.media (
    id          serial primary key,
    poi_id      text not null references public.poi(id) on delete cascade,
    tipo        text not null check (tipo in ('imagem', 'video', 'modelo3d', 'comparacao')),
    url         text not null,
    legenda_pt  text not null default '',
    legenda_en  text not null default '',
    ordem       int  not null default 0,
    duracao_s   int  check (duracao_s is null or duracao_s >= 0)   -- só para vídeos
);

create index if not exists media_poi_id_idx on public.media (poi_id);

-- ---------------------------------------------------------------------------
-- visita: um percurso guiado (ex.: "Visita rápida", "Visita completa")
-- ---------------------------------------------------------------------------
create table if not exists public.visita (
    id            serial primary key,
    nome_pt       text not null default '',
    nome_en       text not null default '',
    descricao_pt  text not null default '',
    descricao_en  text not null default '',
    ativo         boolean not null default true
);

-- ---------------------------------------------------------------------------
-- paragem_visita: os POIs por onde uma visita passa, por ordem
-- ---------------------------------------------------------------------------
create table if not exists public.paragem_visita (
    id         serial primary key,
    visita_id  int  not null references public.visita(id) on delete cascade,
    poi_id     text not null references public.poi(id) on delete cascade,
    ordem      int  not null default 0,
    tempo_s    int  check (tempo_s is null or tempo_s >= 0)   -- tempo sugerido na paragem
);

create index if not exists paragem_visita_visita_id_idx on public.paragem_visita (visita_id);
create index if not exists paragem_visita_poi_id_idx    on public.paragem_visita (poi_id);

-- ---------------------------------------------------------------------------
-- waypoint: pontos intermédios do caminho da câmara numa visita
-- ---------------------------------------------------------------------------
create table if not exists public.waypoint (
    id         serial primary key,
    visita_id  int not null references public.visita(id) on delete cascade,
    ordem      int not null default 0,
    pos_x      double precision not null default 0,
    pos_y      double precision not null default 0,
    pos_z      double precision not null default 0,
    rot_y      double precision not null default 0     -- rotação horizontal (graus)
);

create index if not exists waypoint_visita_id_idx on public.waypoint (visita_id);

-- ---------------------------------------------------------------------------
-- camada_construtiva: camadas de uma solução construtiva (ex.: parede, cobertura)
-- ---------------------------------------------------------------------------
create table if not exists public.camada_construtiva (
    id              serial primary key,
    ordem           int  not null default 0,
    nome_camada_pt  text not null default '',
    nome_camada_en  text not null default '',
    material_pt     text not null default '',
    material_en     text not null default '',
    espessura_mm    numeric check (espessura_mm is null or espessura_mm >= 0),
    funcao_pt       text not null default '',
    funcao_en       text not null default ''
);
