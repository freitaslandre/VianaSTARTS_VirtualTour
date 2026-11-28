-- ============================================================================
-- 003_manifesto.sql
-- Função get_manifesto(): devolve TODOS os conteúdos da visita num só JSON.
-- O Unity chama-a com:  POST <SUPABASE_URL>/rest/v1/rpc/get_manifesto
--
-- * "security invoker" (o padrão): corre com as permissões de quem chama, por
--   isso o RLS do 002 aplica-se. Mesmo assim filtramos ativo = true aqui, para
--   o resultado ser igual quando chamada por um utilizador autenticado.
-- * "versao_dados": impressão digital (md5) do conteúdo. Muda sempre que
--   qualquer dado muda (incluindo media, visitas e camadas); o Unity pode
--   compará-la com a versão em cache para saber se precisa de atualizar.
-- ============================================================================

create or replace function public.get_manifesto()
returns json
language sql
stable
set search_path = public
as $$
with conteudo as (
    select json_build_object(
        'ultima_atualizacao', (select max(atualizado_em) from poi),

        'temas', coalesce((
            select json_agg(json_build_object(
                       'id',      t.id,
                       'nome',    json_build_object('pt', t.nome_pt, 'en', t.nome_en),
                       'cor_hex', t.cor_hex)
                   order by t.id)
            from tema t), '[]'::json),

        'pois', coalesce((
            select json_agg(json_build_object(
                       'id',              p.id,
                       'tema_id',         p.tema_id,
                       'titulo',          json_build_object('pt', p.titulo_pt, 'en', p.titulo_en),
                       'resumo',          json_build_object('pt', p.resumo_pt, 'en', p.resumo_en),
                       'texto',           json_build_object('pt', p.texto_pt,  'en', p.texto_en),
                       'posicao',         json_build_array(p.pos_x, p.pos_y, p.pos_z),
                       'camara',          case when p.cam_pos_x is null then null
                                          else json_build_object(
                                              'posicao', json_build_array(p.cam_pos_x, p.cam_pos_y, p.cam_pos_z),
                                              'rotacao', json_build_array(p.cam_rot_x, p.cam_rot_y, p.cam_rot_z))
                                          end,
                       'raio_ativacao_m', p.raio_ativacao_m,
                       'ativo',           p.ativo,
                       'media', coalesce((
                           select json_agg(json_build_object(
                                      'tipo',      m.tipo,
                                      'url',       m.url,
                                      'legenda',   json_build_object('pt', m.legenda_pt, 'en', m.legenda_en),
                                      'ordem',     m.ordem,
                                      'duracao_s', m.duracao_s)
                                  order by m.ordem, m.id)
                           from media m
                           where m.poi_id = p.id), '[]'::json))
                   order by p.id)
            from poi p
            where p.ativo), '[]'::json),

        'visitas', coalesce((
            select json_agg(json_build_object(
                       'id',        v.id,
                       'nome',      json_build_object('pt', v.nome_pt, 'en', v.nome_en),
                       'descricao', json_build_object('pt', v.descricao_pt, 'en', v.descricao_en),
                       'paragens', coalesce((
                           select json_agg(json_build_object(
                                      'poi_id',  pv.poi_id,
                                      'ordem',   pv.ordem,
                                      'tempo_s', pv.tempo_s)
                                  order by pv.ordem, pv.id)
                           from paragem_visita pv
                           join poi p2 on p2.id = pv.poi_id and p2.ativo   -- só paragens em POIs ativos
                           where pv.visita_id = v.id), '[]'::json),
                       'waypoints', coalesce((
                           select json_agg(json_build_object(
                                      'ordem',   w.ordem,
                                      'posicao', json_build_array(w.pos_x, w.pos_y, w.pos_z),
                                      'rot_y',   w.rot_y)
                                  order by w.ordem, w.id)
                           from waypoint w
                           where w.visita_id = v.id), '[]'::json))
                   order by v.id)
            from visita v
            where v.ativo), '[]'::json),

        'camadas', coalesce((
            select json_agg(json_build_object(
                       'ordem',        c.ordem,
                       'nome_camada',  json_build_object('pt', c.nome_camada_pt, 'en', c.nome_camada_en),
                       'material',     json_build_object('pt', c.material_pt,    'en', c.material_en),
                       'espessura_mm', c.espessura_mm,
                       'funcao',       json_build_object('pt', c.funcao_pt,      'en', c.funcao_en))
                   order by c.ordem, c.id)
            from camada_construtiva c), '[]'::json)
    ) as j
)
select json_build_object(
    'versao_dados',       md5(j::text),          -- "impressão digital" do conteúdo
    'ultima_atualizacao', j -> 'ultima_atualizacao',
    'temas',              j -> 'temas',
    'pois',               j -> 'pois',
    'visitas',            j -> 'visitas',
    'camadas',            j -> 'camadas')
from conteudo;
$$;

-- Quem pode chamar a função: o público (anon) e o backoffice (authenticated).
revoke all on function public.get_manifesto() from public;
grant execute on function public.get_manifesto() to anon, authenticated;
