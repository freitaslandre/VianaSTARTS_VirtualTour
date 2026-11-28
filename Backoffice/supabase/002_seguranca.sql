-- ============================================================================
-- 002_seguranca.sql
-- Row Level Security (RLS) e bucket de Storage "media".
--
-- Regras:
--   * anon (qualquer pessoa com a chave pública, ex.: o Unity):
--       - só LÊ; em "poi" e "visita" só vê as linhas com ativo = true;
--       - nas outras tabelas vê tudo.
--   * authenticated (utilizador com login no backoffice):
--       - lê tudo (incluindo inativos) e pode inserir, alterar e apagar.
-- Pode ser corrido mais do que uma vez (apaga e recria as políticas).
-- ============================================================================

-- ---------------------------------------------------------------------------
-- 1. Ativar RLS em todas as tabelas
-- ---------------------------------------------------------------------------
alter table public.tema               enable row level security;
alter table public.poi                enable row level security;
alter table public.media              enable row level security;
alter table public.visita             enable row level security;
alter table public.paragem_visita     enable row level security;
alter table public.waypoint           enable row level security;
alter table public.camada_construtiva enable row level security;

-- ---------------------------------------------------------------------------
-- 2. Permissões base (o RLS filtra por cima destas)
-- ---------------------------------------------------------------------------
grant usage on schema public to anon, authenticated;

revoke insert, update, delete on all tables in schema public from anon;
grant select on all tables in schema public to anon;
grant select, insert, update, delete on all tables in schema public to authenticated;
grant usage, select on all sequences in schema public to authenticated;

-- ---------------------------------------------------------------------------
-- 3. Políticas
-- ---------------------------------------------------------------------------

-- Tabelas COM coluna "ativo": anon só vê ativos
drop policy if exists "leitura_publica_ativos" on public.poi;
create policy "leitura_publica_ativos" on public.poi
    for select to anon using (ativo = true);

drop policy if exists "leitura_publica_ativos" on public.visita;
create policy "leitura_publica_ativos" on public.visita
    for select to anon using (ativo = true);

-- Tabelas SEM coluna "ativo": anon vê tudo
drop policy if exists "leitura_publica" on public.tema;
create policy "leitura_publica" on public.tema
    for select to anon using (true);

drop policy if exists "leitura_publica" on public.media;
create policy "leitura_publica" on public.media
    for select to anon using (true);

drop policy if exists "leitura_publica" on public.paragem_visita;
create policy "leitura_publica" on public.paragem_visita
    for select to anon using (true);

drop policy if exists "leitura_publica" on public.waypoint;
create policy "leitura_publica" on public.waypoint
    for select to anon using (true);

drop policy if exists "leitura_publica" on public.camada_construtiva;
create policy "leitura_publica" on public.camada_construtiva
    for select to anon using (true);

-- authenticated: acesso total (ler, inserir, alterar, apagar) em todas as tabelas
do $$
declare
    t text;
begin
    foreach t in array array['tema', 'poi', 'media', 'visita',
                             'paragem_visita', 'waypoint', 'camada_construtiva']
    loop
        execute format('drop policy if exists "backoffice_total" on public.%I', t);
        execute format(
            'create policy "backoffice_total" on public.%I
                 for all to authenticated using (true) with check (true)', t);
    end loop;
end;
$$;

-- ---------------------------------------------------------------------------
-- 4. Storage: bucket público "media"
--    Público = qualquer pessoa descarrega pelo URL
--    (.../storage/v1/object/public/media/<ficheiro>).
--    Só authenticated pode enviar, substituir ou apagar ficheiros.
-- ---------------------------------------------------------------------------
insert into storage.buckets (id, name, public)
values ('media', 'media', true)
on conflict (id) do update set public = true;

drop policy if exists "media_upload_autenticado"  on storage.objects;
drop policy if exists "media_update_autenticado"  on storage.objects;
drop policy if exists "media_delete_autenticado"  on storage.objects;
drop policy if exists "media_select_autenticado"  on storage.objects;

create policy "media_upload_autenticado" on storage.objects
    for insert to authenticated with check (bucket_id = 'media');

create policy "media_update_autenticado" on storage.objects
    for update to authenticated using (bucket_id = 'media') with check (bucket_id = 'media');

create policy "media_delete_autenticado" on storage.objects
    for delete to authenticated using (bucket_id = 'media');

-- necessário para o backoffice listar ficheiros e para substituir (upsert)
create policy "media_select_autenticado" on storage.objects
    for select to authenticated using (bucket_id = 'media');
