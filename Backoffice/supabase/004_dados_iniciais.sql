-- ============================================================================
-- 004_dados_iniciais.sql
-- Dados iniciais: 4 temas e 16 POIs. Idempotente: pode ser corrido várias
-- vezes; se a linha já existir, é atualizada (on conflict do update).
--
-- ATENÇÃO: correr este ficheiro outra vez REPÕE estes valores por cima de
-- edições feitas no backoffice aos mesmos campos.
--
-- Origem dos dados:
--   * P01, P04, P05: resumo, texto e raio copiados de
--     Unity_Project/Assets/Data/POIs/P01|P04|P05.asset; posições lidas de
--     Assets/Scenes/SampleScene.unity (objetos POI_P01/P04/P05; o pai "POIs"
--     está na origem sem rotação nem escala, por isso posição = m_LocalPosition).
--   * Restantes POIs: posição 0,0,0, textos vazios e ativo = false até serem
--     colocados na cena.
--   * Textos EN (resumo/texto) ficam vazios: ainda não há tradução validada.
-- ============================================================================

-- ---------------------------------------------------------------------------
-- Temas (cores provisórias, a definir pela equipa)
-- ---------------------------------------------------------------------------
insert into public.tema (id, nome_pt, nome_en, cor_hex) values
    ('arquitetura',  'Arquitetura e Património', 'Architecture and Heritage', '#B5553C'),
    ('programa',     'Programa Funcional',       'Functional Programme',      '#2F7FB8'),
    ('construtivas', 'Soluções Construtivas',    'Construction Solutions',    '#6B8E23'),
    ('inovacao',     'Inovação',                 'Innovation',                '#8E44AD')
on conflict (id) do update set
    nome_pt = excluded.nome_pt,
    nome_en = excluded.nome_en,
    cor_hex = excluded.cor_hex;

-- ---------------------------------------------------------------------------
-- POIs
-- ---------------------------------------------------------------------------
insert into public.poi (
    id, tema_id, titulo_pt, titulo_en,
    resumo_pt, resumo_en, texto_pt, texto_en,
    pos_x, pos_y, pos_z, raio_ativacao_m, ativo
) values
    ('P01', 'arquitetura',
     'Fachada Nascente e Pórtico de Entrada', 'East Façade and Entrance Portico',
     'Alçado nascente e entrada do edifício. [a confirmar]', 'East façade and entrance of the building. [to be confirmed]',
     E'O Viana S+T+ARTS Center é o antigo Matadouro Municipal de Viana do Castelo, reabilitado.\n\nAlçado nascente, onde fica a entrada.\n\n[a confirmar: elementos preservados, intervenção e materiais da fachada.]', E'The Viana S+T+ARTS Center is the former Municipal Slaughterhouse of Viana do Castelo, now rehabilitated.\n\nEast façade, where the entrance is.\n\n[to be confirmed: preserved elements, intervention and façade materials.]',
     20.6, 1, 0.3, 5, true),

    ('P02', 'inovacao',
     'Casa Giratória', 'Rotating House',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P03', 'programa',
     'Pátio Exterior, Átrio e Cafetaria', 'Outdoor Courtyard, Atrium and Café',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P04', 'programa',
     'Receção e Acolhimento', 'Reception and Welcome',
     'Espaço 010 do projeto de execução. [a confirmar]', 'Space 010 of the execution project. [to be confirmed]',
     E'Receção do edifício (espaço 010 do projeto de execução da MVCC Arquitectos).\n\n[a confirmar: função, área, materiais e relação com a nave.]', E'Reception of the building (space 010 of the MVCC Arquitectos execution project).\n\n[to be confirmed: function, area, materials and relation to the main hall.]',
     2.85, 1, -9.05, 3, true),

    ('P05', 'programa',
     'Nave Principal e Área de Exposição', 'Main Hall and Exhibition Area',
     'Espaço 030 do projeto de execução. [a confirmar]', 'Space 030 of the execution project. [to be confirmed]',
     E'Nave e área de exposição (espaço 030 do projeto de execução da MVCC Arquitectos).\n\nÉ aqui que está previsto o quiosque interativo (conceito ainda por validar com os orientadores).\n\n[a confirmar: dimensões, usos e estrutura da cobertura.]', E'Main hall and exhibition area (space 030 of the MVCC Arquitectos execution project).\n\nThe interactive kiosk is planned to be here (concept still to be validated with the supervisors).\n\n[to be confirmed: dimensions, uses and roof structure.]',
     9.35, 1, 0.3, 3, true),

    ('P06', 'programa',
     'Laboratório de Criação', 'Creative Lab',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P07', 'programa',
     'Novo Volume Contemporâneo', 'New Contemporary Volume',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P08', 'programa',
     'Piso 1 e Vazio da Nave', 'First Floor and Hall Void',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P09', 'construtivas',
     'Terraço e Cobertura Ajardinada', 'Terrace and Green Roof',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P10', 'construtivas',
     'Cobertura e Estrutura da Nave', 'Hall Roof and Structure',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P11', 'construtivas',
     'Pavimento Radiante e Envolvente Térmica', 'Underfloor Heating and Thermal Envelope',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P12', 'construtivas',
     'Madeira e Acabamentos Interiores', 'Timber and Interior Finishes',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P13', 'arquitetura',
     'Antes e Depois da Reabilitação', 'Before and After the Rehabilitation',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P14', 'arquitetura',
     'Pilastras, Coruchéus e Letreiro', 'Pilasters, Pinnacles and Lettering',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P15', 'construtivas',
     'Janelas Trapezoidais e Caixilharia', 'Trapezoidal Windows and Frames',
     '', '', '', '',
     0, 0, 0, 3, false),

    ('P16', 'programa',
     'Escada Exterior e Acesso ao Terraço', 'Outdoor Staircase and Terrace Access',
     '', '', '', '',
     0, 0, 0, 3, false)
on conflict (id) do update set
    tema_id         = excluded.tema_id,
    titulo_pt       = excluded.titulo_pt,
    titulo_en       = excluded.titulo_en,
    resumo_pt       = excluded.resumo_pt,
    resumo_en       = excluded.resumo_en,
    texto_pt        = excluded.texto_pt,
    texto_en        = excluded.texto_en,
    pos_x           = excluded.pos_x,
    pos_y           = excluded.pos_y,
    pos_z           = excluded.pos_z,
    raio_ativacao_m = excluded.raio_ativacao_m,
    ativo           = excluded.ativo;
