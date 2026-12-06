# Auditoria do modelo Blender — Viana S+T+ARTS Center

- **Ficheiro auditado:** `Blender_Source/UNITY_Viana_STARTS_completo_v1.1.blend` (aberto só para leitura, nunca guardado)
- **Ferramentas:** Blender 5.3.0 (Microsoft Store, `blender-launcher.exe --background`), Python 3.12 + ezdxf 1.4.5, numpy, scipy, matplotlib
- **Data:** 2026-11-30
- **Material de apoio:** `Referencias/_auditoria/` (imagens, sobreposições e JSON intermédios). Esta pasta não entra no Git.
- **Ficheiro atual (atualizado a 2026-11-30):** o modelo é agora um ficheiro único, `Blender_Source/UNITY_Viana_STARTS.blend`. Já inclui as correções da Fase 1 (v1.2) e as do terraço e da empena (v1.3). Os ficheiros v1.1 e v1.2 saíram do repositório.

> **Como ler as medidas.** O modelo usa 1 unidade = 1 m, com +X = Nascente, +Y = Norte, +Z = cima e z = 0 no pavimento acabado do piso 0.
> Os DXF são folhas completas. As medidas foram tiradas da geometria (linhas) e não de cotas escritas (ver §(f)).
> Precisão estimada da comparação: ±2–5 cm em planta; ±10–20 cm em altura nos alçados, por causa do registo vertical (ver §(c)).

---

## (a) Resumo do estado do modelo

**Identidade dos ficheiros**

| Verificação | Resultado |
|---|---|
| v1 vs v1.1 | **Idênticos byte a byte** (SHA-256 `f06913d0…cae47` nos dois ficheiros, ambos com 326 329 B). O "v1.1" é uma cópia do v1. |
| v1.1 vs FBX no Unity | **Corresponde.** O FBX tem 59 malhas com os mesmos nomes, o mesmo número de vértices e faces e as mesmas bounding boxes (diferença < 1 cm). O `.blend` tem também 1 luz (`Sol`), que não é exportada. |
| Versão do ficheiro | Guardado com Blender 5.2 (5.2.45) |

**Cena**
- Unidades: Métrico, `scale_length` = 1.0, comprimento em metros. A escala está correta.
- Todas as 60 peças têm localização (0,0,0), rotação (0,0,0) e escala (1,1,1): **não há transformações por aplicar**.
- A origem de cada peça está na origem do mundo e não no centro da peça. Para um modelo estático isto é aceitável.
- Não há modificadores, parentes nem coleções escondidas.
- O FBX volta a importar com rotação X = 90° em cada objeto: é a conversão de eixos normal do exportador, sem "Apply Transform". No Unity cada filho aparece com −90° em X. Não é um erro, mas convém exportar com *Apply Transform* para os filhos ficarem com rotação 0.
- Extensão total, sem o terreno: X −21,25 … 21,25 (42,5 m); Y −26,05 … 26,75 (52,8 m); Z 0 … 12,66 m.

**Coleções** (`Viana_STARTS_Exterior` →)

| Coleção | Objetos |
|---|---|
| EXT_Existente (9) | Paredes_Edificio_Existente, Pilares, Pilares_Soco, Pilares_Remate, Capiteis_Pilares, Molduras_Janelas, Molduras_Entrada, Soco_Fachada_Nascente, Tubos_Exaustao |
| EXT_Novo (11) | Paredes_Volume_Novo, Lajes_Estrutura, Terraco_Piso1, Cobertura_Ajardinada, Colunas_Terraco, Escada_Exterior_Norte, Escada_Degraus_Granito, Escada_Espelhos_Granito, Casa_Giratoria_Paredes/Plataforma/Cobertura |
| EXT_Vaos (3) | Vidros, Caixilharia, Portas |
| EXT_Cobertura (3) | Cobertura_Principal, Cobertura_Anexo_Norte, Cobertura_Anexo_Sul |
| EXT_Envolvente (1) | Terreno |
| INT_Piso0 (25) / INT_Piso1 (7) | interiores (tetos, vigas, revestimentos, pavimentos, elevador, escada, etc.) |

**Dimensões das peças estruturais exteriores** (bounding box, m)

| Objeto | X min…max | Y min…max | Z min…max |
|---|---|---|---|
| Paredes_Edificio_Existente | −8,26 … 21,06 | −25,88 … 26,57 | 0 … 11,30 |
| Pilares | −3,68 … 21,13 | −20,35 … 18,70 | 0 … 12,20 |
| Capiteis_Pilares | −3,81 … 21,25 | −20,47 … 18,81 | 2,63 … 12,66 |
| Paredes_Volume_Novo | −21,25 … −10,40 | −13,30 … 26,25 | 0 … 7,91 |
| Lajes_Estrutura | −20,50 … 9,90 | −25,14 … 26,49 | 3,90 … 7,85 |
| Terraco_Piso1 | −10,40 … 9,90 | −13,62 … 26,50 | 4,20 … 4,50 |
| Cobertura_Principal | −3,42 … 20,57 | −13,59 … 14,32 | 5,51 … 9,40 |
| Cobertura_Anexo_Norte | 9,65 … 21,05 | 20,10 … 26,75 | 4,65 … 6,30 |
| Cobertura_Anexo_Sul | 9,90 … 21,25 | −26,05 … −19,40 | 4,65 … 6,30 |
| Cobertura_Ajardinada | −20,45 … 9,80 | −25,00 … 19,80 | 4,45 … 5,95 |
| Casa_Giratoria (plataforma Ø12 m) | −20,85 … −8,85 | −25,59 … −13,59 | 0 … 2,30 (+cob. 3,60) |
| Escada_Exterior_Norte | −7,24 … 2,40 | 24,66 … 26,31 | 0 … 4,45 |
| Terreno | −36 … 49 | −40 … 35 | −0,40 … −0,02 |

A lista completa de bounding boxes está em `Referencias/_auditoria/dados/inv.json`.

**Avaliação geral.**
- **A planta é muito fiel ao projeto.** Registada a planta do piso 0 (folha 011), 84% dos pontos das paredes do modelo ficam a menos de 10 cm das linhas do DXF. As paredes do edifício existente têm mediana de 1,0 cm; pilares e paredes interiores, menos de 1 cm.
- **As alturas principais estão corretas a ±5 cm:** topo das paredes da nave 9,40 m (DXF 9,36 m), piso 1 a 4,50 m e cornija dos anexos.
- **Tecnicamente, as malhas estão limpas:** todas as ilhas são fechadas e não há arestas non-manifold, buracos, geometria solta nem normais invertidas por volume. Os problemas reais estão nos **remates e pormenores estruturais**: coroamentos/coruchéus, coberturas dos anexos, vãos dos anexos e pilastras do corpo de entrada. Há ainda **sobreposições** (peças duplicadas e faces coincidentes) e um **terreno plano 2 cm abaixo do edifício**.

---

## (b) Falhas técnicas de malha

Método: bmesh em coordenadas do mundo; KD-tree com tolerância de 0,1 mm para vértices duplicados; volume com sinal por ilha fechada; BVH para sobreposições.

### b.1 Resumo por objeto (só os que têm alguma falha)

| Objeto | Falha | Onde | Gravidade |
|---|---|---|---|
| **Capiteis_Pilares** | **224 arestas com winding inconsistente**: a face de base de cada um dos 28 capitéis está com a normal virada ao contrário (8 arestas × 28) | anéis de base a z = 3,26 / 4,36 / 5,46 / 6,06 / 6,46 / 7,06 / 8,46 / 10,46 | Média: sombreamento errado vista de baixo; *Recalculate Outside* resolve |
| Paredes_Edificio_Existente | 6 faces duplicadas (coincidentes); 2 faces de área zero | duplicadas: (−1,72; ±13,9; 1,15), (19,82 e 8,73; 5,65; 2,97); área zero: (−1,72 e 7,28; 13,92; 6,90) | Média: z-fighting |
| Asnas_Madeira | 12 faces duplicadas | cumeeira x=2,8, z=9,01 (y = 6,5…13,0) | Baixa (interior) |
| Revestimento_Cortica_Nave | 6 faces duplicadas | parede nascente da nave x=19,75 | Baixa (interior) |
| Molduras_Entrada | 2 faces duplicadas | (20,63; −0,87 e 1,58; 3,88) | Baixa |
| Tetos_Betao (2), Pavimento_Betao (1), Tetos_Acusticos (1), Caixilharia (1) | faces duplicadas | ver `mesh.json` | Baixa |
| Vários (Caixilharia 552, Molduras_Janelas 272, Revestimento 162, Paredes_Existente 148, …) | vértices "duplicados": cantos coincidentes de **caixas diferentes** (ilhas separadas) | — | Informativo: não é erro, mas mostra que as peças são caixas soltas encostadas, não uma malha unida |
| Paredes_Edificio_Existente (262 caixas), Molduras_Janelas, Caixilharia, Elevador_Estrutura… | caixas da **mesma** peça que se interpenetram (pares de triângulos que se cruzam: 1626, 1132, 5444, 816) | — | Baixa para render; aumenta faces escondidas e o custo das colisões |

**Sem ocorrências em nenhum objeto:** arestas non-manifold (> 2 faces), arestas de fronteira (buracos), arestas soltas, vértices soltos, ilhas abertas e faces não planas (> 1 mm). Pelo sinal do volume, também não há ilhas invertidas. Os 59 objetos estão em `Referencias/_auditoria/dados/mesh.json`.

### b.2 Folgas (1 mm – 10 cm) e sobreposições entre peças exteriores

Distância de cada vértice à superfície da outra peça, nos dois sentidos. Lista completa em `pairs.json`.

| Peças | Folga / problema | Onde | Confiança |
|---|---|---|---|
| **Terreno ↔ todo o edifício** | **2 cm**: topo do terreno a z = −0,02, edifício a z = 0 (o edifício "flutua") | perímetro inteiro | Alta |
| **Escada_Exterior_Norte + Escada_Degraus_Granito + Escada_Espelhos_Granito** | **três peças sobrepostas para a mesma escada**: o sólido em degraus mais degraus e espelhos soltos, desfasados 2–9 cm entre si | x −7,3…2,4; y 24,6…26,3 | Alta |
| Escada (topo) ↔ Terraco_Piso1 | último degrau a 4,45 m, terraço a 4,50 m: **degrau de 5 cm**; fim da escada a 1–9 cm da parede | x ≈ 2,3; z 4,45 | Alta |
| Soco_Fachada_Nascente ↔ Paredes | placa do soco **3,2 cm afastada** da parede (frincha visível) | x 20,57→20,60; y −5,5…6,1 | Alta |
| Molduras_Entrada ↔ Paredes / Pilares | moldura da porta principal afastada 3,2 cm da parede e 4 mm do pilar | x 20,6; y −1,23…1,94 | Média |
| Cobertura_Principal ↔ Paredes_Existente | folgas de 1,8 mm a 9 cm em várias arestas (fugas de luz) | ex.: (19,82; −4,66; 6,16), (8,26; 5,3; 6,0) | Média |
| Cobertura_Anexo_Norte / Sul ↔ Paredes | folga de 1,8–2,8 mm ao longo da cornija | z ≈ 4,80 | Média |
| Capiteis_Pilares ↔ Pilares | capitel a flutuar 1,6 mm | ex.: (8,7; 14,3; 6,18) | Baixa |
| Terraco_Piso1 ↔ Lajes_Estrutura | 1,0–1,4 cm nos cantos | (−3,0; 20,1; 4,2), (9,9; 23,2…26,5; 4,2) | Média |
| Paredes_Volume_Novo ↔ Lajes_Estrutura | 1 cm | (−10,39; 23,19; 3,9–4,2) | Baixa |
| Colunas_Terraco ↔ Lajes_Estrutura | 1 cm | (−3,0; 20,1; 3,9–4,2) | Baixa |
| Casa_Giratoria_Paredes ↔ Cobertura | parede até 2,30 e cobertura a partir de 2,28 (sobreposição de 2 cm) com folga de 2 cm nos cantos | — | Baixa |
| Vigas_Madeira ↔ Laje_Madeira_Piso1 | 5 cm (interior) | z 3,90–3,95 | Baixa |
| Pilares ↔ Pilares_Soco, Paredes ↔ Cobertura_Principal, Paredes ↔ Lajes, Pilares ↔ Capiteis | interpenetração normal entre caixas (não há faces coincidentes à vista, exceto as da b.1) | — | Informativo |

### b.3 Nomes vs prefixos do `ViannaModelSetup.cs`

Todos os 59 nomes seguem um padrão legível. **27 ganham colisão** e 32 não ganham. Pontos a decidir:

| Objeto | Situação | Risco |
|---|---|---|
| **Vidros** (inclui todo o vidro exterior: grandes envidraçados do volume novo a partir de z = 0,08, casa giratória, piso 1) | sem colisão | **Alto**: o jogador atravessa envidraçados até ao chão |
| **Guarda_Vidro_FG15 / Guarda_Corrimao_FG15** | sem colisão | **Alto**: o jogador pode cair da galeria do piso 1 |
| Caixilharia, Portas, Portas_Salao, Portas_Interiores_Piso1 | sem colisão | Médio (intencional para portas?) |
| Cobertura_Ajardinada | sem colisão | Baixo, se o jogador nunca lá chegar |
| Elevador_Vidro / Elevador_Cabine | sem colisão | Médio |
| `Laje_Madeira_Piso1` vs `Lajes_Estrutura` | dois prefixos para o mesmo tipo (`Laje_` e `Lajes_`) | Inconsistência: o script já cobre os dois |
| `Pilares_Remate`, `Pilares_Soco` | têm colisão só por começarem por "Pilares" (provavelmente desejado) | — |

---

## (c) Diferenças em relação ao projeto (por importância)

### Como foi feita a comparação

- **Folhas e unidades.** Os DXF são **folhas inteiras convertidas** (A1 = 84,1 × 59,4 com `$INSUNITS` = 5, cm). Têm WIPEOUT, tramas, cotas explodidas em linhas e nenhuma entidade DIMENSION. A **1:100, 1 unidade da folha = 1 m real**. As folhas 031–033 estão a 1:50 em A3 (1 un. = 0,5 m). A folha 001 está a 1:500 (A3 em mm).
- **Registo da planta (011)** pelo melhor ajuste entre as paredes do modelo (corte a z = 1,2 m) e as camadas `Parede exterior/interior`: **modelo = DXF − (36,000; 29,405)**, só translação, sem escala nem rotação. O ajuste é muito bom, o que confirma a escala 1:1.
- **Alçados (021)** registados da mesma forma contra as arestas do modelo. O Sul ficou com Δx = −36,001, igual ao da planta, o que valida o método.
- **Registo vertical.** Os alçados desenham o **terreno inclinado**. Por isso o zero vertical foi confirmado no **Corte A (022)**, com a laje do piso 0 a y = 46,00 na folha. O alçado Poente fica cerca de 0,8 m acima e foi corrigido.

**Identificação das folhas**

| Ficheiro | Folha | Escala | Notas |
|---|---|---|---|
| 001 | Planta de localização | 1:500 | só envolvente |
| 002 / 003 / 004 | Demolições: piso 0 / cobertura / alçados | 1:100 | |
| **011** | **Planta do piso 0** | 1:100 | fonte principal da planta |
| **012** | **Planta do piso 1** | 1:100 | |
| **013** | **Planta de cobertura** | 1:100 | |
| 014 / 015 | Tetos do piso 0 / piso 1 | 1:100 | |
| **021** | **Alçados** (de baixo para cima na folha: Nascente, Norte, Poente, Sul) | 1:100 | |
| **022** | **Cortes A, B, C, D** (A e D longitudinais E-O, B e C transversais) | 1:100 | |
| 031 / 032 / 033 | Mapas de vãos (alumínio, madeira) e painéis | 1:50 | cotas em texto só em parte |
| 041 | Mapa de acabamentos | — | **model space vazio** (conteúdo só no layout); não lido |
| 051 / 052 | Corte construtivo e pormenores | 1:10 | `$INSUNITS` = 14 e extensão 8,4 × 5,9: escala incoerente, não usados |
| 101 | Pavimentos exteriores | 1:100 | |

### c.1 Tabela de diferenças

Valores em metros. A "diferença" é modelo − desenho.

| # | Elemento | Desenho | Modelo | Diferença | Confiança |
|---|---|---|---|---|---|
| 1 | **Janelas dos anexos, fachada nascente** (2 por anexo) | vão ≈ 1,05 L × 2,15 A, peitoril ≈ 0,85–1,0, verga ≈ 3,0–3,2; duas folhas + bandeira; moldura com "orelhas" até ≈ 3,35 | vidro 0,93 × 0,79, de 2,37 a 3,16 | **peitoril ≈ 1,4 m mais alto; janela ≈ 1,35 m mais baixa** | **Alta** (as fotos mostram janelas altas) |
| 2 | **Coberturas dos anexos N e S**: implantação | cobertura de 4 águas **por dentro das paredes**, atrás da cornija: N x 10,02…19,73 × y 21,09…25,80; S x 10,51…20,23 × y −25,11…−20,45 | 4 águas **até à face exterior das paredes** com beiral: N 9,65…21,05 × 20,10…26,75; S 9,90…21,25 × −26,05…−19,40 | +0,4 a +1,3 m por lado; o beiral tapa os cunhais | Média-alta |
| 3 | Coberturas dos anexos: cumeeira | ≈ 5,8–5,95 (alçado Nascente) | 6,30 | **+0,35 a +0,5** | Média |
| 4 | **Coruchéus dos cantos da nave/ala nascente** | um coruchéu por cunhal, base de 1,13 m de largura | **dois coruchéus por cunhal** (um extra deslocado ≈ 0,6 m para fora), base de 0,80–0,88 m | posição +0,6; largura −0,25 a −0,33; topo ≈ +0,3–0,5 | Média-alta (vê-se nos alçados Nascente/Norte/Sul e na planta de cobertura) |
| 5 | Torre/cunhal SE (topo do coruchéu) | 12,50 (Corte A) | 12,66 | +0,16 | Média |
| 6 | Coruchéus centrais da fachada sul (topo) | 10,65 (Corte A) | 10,86 | +0,21 | Média |
| 7 | **Pilares dos portões** (nascente, y ≈ −17,8 / −13,6 e 15,2 / 18,4) | corpo até ≈ 2,4–2,55, remate até ≈ 2,7–2,85 | corpo até 3,30, remate até 3,65 | **+0,8 a +0,95** | Média |
| 8 | **Muro entre o anexo sul e a nave** (alçado nascente, y −19,5…−14,8) | muro com topo ≈ 1,75 entre pilares | inexistente (só os pilares) | em falta | Média |
| 9 | **Pilastras da porta principal** (fachada nascente, y ≈ −1,8 e +2,4) | **base em talude** (alarga de ≈ 0,6 m em cima para ≈ 1,0 m em baixo, entre z 0,7 e 2,8) | prismas retos | forma diferente | Média-alta (foto confirma o talude) |
| 10 | Janela superior do corpo central (nascente) | 3 folhas, ≈ 2,55 L, z ≈ 5,85…8,0, **verga em arco abatido** | retangular 2,36 × 1,69 (6,14…7,83) | L −0,19; topo −0,17; arco em falta | Baixa-média (as fotos de outra fachada mostram janela retangular; ver §f) |
| 11 | Janelas do piso 0 das alas, fachada nascente (y ≈ ±11, ±7) | vão interior ≈ 1,0 × 0,95 (≈ 2,25…3,2) | vidro 0,87 × 0,79 (2,37…3,16) | L −0,13; A −0,16 | Baixa-média (a leitura automática pode confundir caixilho e moldura) |
| 12 | Platibanda do volume novo (poente) | 7,75 (Corte A) | 7,91 | +0,16 | Média |
| 13 | **Coroamento dos cunhais nascentes dos anexos** | pilastras sobem até ≈ 4,95 com remate piramidal até ≈ 5,25 | pilastras acabam à cota da cornija (≈ 4,8), sem remate | em falta | Média-alta |
| 14 | **Terreno** | inclinado: ≈ −0,7 junto à fachada poente, ≈ +0,25/+0,3 a nascente (Corte A); terreno de intervenção desenhado nos cortes | plano a −0,02 | até 0,7 m | Média |
| 15 | Terraço/pala norte (piso 1): limite poente | limite a x ≈ −8,2 entre y 13,6 e 20,3 | limite a x ≈ −3,0 | ≈ 5 m | Baixa-média (precisa de confirmação) |
| 16 | Colunas_Terraco (2 colunas em x −3,5…−2,9; y 20,1…23,35) | **não aparecem** nas plantas 011/012 | existem | elemento a mais? | Baixa-média |
| 17 | Plataforma da casa giratória | círculo com o retângulo rodado (planta coincide) | disco Ø12 × 0,12 m | as fotos mostram um soco de betão visivelmente mais alto (≈ 0,4–0,6) | Baixa (só pela foto) |
| 18 | Janelas do volume novo, fachada poente (pequenas) | 0,92 × 0,83 (2,42…3,25) | 0,80 × 1,16 (1,87…3,03) | peitoril −0,55; A +0,33 | Baixa (depende da correção de −0,8 do Poente) |
| 19 | Janelas altas do volume novo, fachada poente | 1,20 × 3,38 (0,96…4,34) | 1,06 × 3,26 (0,97…4,23) | L −0,14 | Média |
| 20 | Cornija do corpo principal / topo das paredes da nave | 9,36 | 9,40 | +0,04 | Alta: **OK** |
| 21 | Piso 1 | 4,50 | 4,45–4,50 | 0 | Alta: **OK** |
| 22 | Planta: paredes do edifício existente, pilares e paredes interiores | — | mediana 1,0 cm; p90 1,3–1,5 cm | — | Alta: **OK** |
| 23 | Vãos do corpo central (porta em arco, janelas laterais trapezoidais, janelas do piso 0) | — | posições a ±5 cm; porta: arco a 4,15–4,17 | — | Média: **OK** |

**Não consegui ler ou interpretar (não adivinhei):**
- **Cotas escritas.** Os textos das cotas foram explodidos em linhas na conversão de PDF para DWG. Só sobreviveram etiquetas soltas ("2,10", "2,70" na 004; "1,72", "3,49" na 032), sem posição associável. Todas as medidas acima foram tiradas da geometria.
- **Alçado Poente.** O ajuste vertical automático tem um erro de ≈ 0,8 m, causado pelo terreno. Os valores do Poente (#18, #19) estão corrigidos com −0,80, mas podem ter ±0,2 m de erro.
- **Folha 041** vazia no model space; **051/052** com unidades incoerentes.
- **Interiores** (escada, elevador, salão): não auditados em detalhe. As distâncias grandes nas estatísticas da planta devem-se a camadas (`Escadas`) que deixei de fora de propósito.

### c.2 Imagens de comparação

- **Sobreposições em planta:** `sobreposicao_planta_piso0.png`, `sobreposicao_planta_piso1.png`, `sobreposicao_planta_cobertura.png` (cinza/preto = DXF, vermelho = modelo).
- **Sobreposições nos alçados:** `sobreposicao_alcado_{nascente,poente,norte,sul}.png` (render Workbench do modelo com as linhas do DXF a vermelho).
- **Pormenores:** `detalhes/nascente_anexo_sul_zoom.png`, `detalhes/nascente_corpo_central_zoom.png`, `detalhes/dxf_022_corte_A_linhas.png`.

---

## (d) Elementos em falta (ou a mais)

Pelos DXF e pelas fotos. As fotos com nome (`ala_este(principal)`, `ala_sul`, `imagem_area*`) são **renders do vídeo do projeto**; as `WhatsApp …` são **fotos reais da obra** (novembro de 2026).

1. **Bases em talude das pilastras** da porta principal (DXF nascente + foto `…01.56 (3)`).
2. **Remates piramidais (coruchéus) nos cunhais nascentes dos anexos** N e S.
3. **Muro baixo (≈ 1,75 m) entre o anexo sul e a nave**, entre pilares de portão (alçado nascente). Na planta 011 há também uma linha dupla em x ≈ 20,5 de y −13,6 a −6 e de 15 a 20 (muro ou gradeamento?).
4. **Muros/limites a sudoeste** em volta da área da casa giratória: linhas da camada "Parede exterior" em x ≈ −21,0 (y −25,8…−13,3), y ≈ −25,8 (x −21…−8,2), x ≈ −8,2 e x ≈ −3,7…−0,6. A altura não se consegue ler na planta.
5. **Pequenos vãos ou placas quadradas (≈ 0,5 × 0,45)** nas pilastras ao lado da porta principal, a z ≈ 2,85–3,4.
6. **Arco abatido** na janela superior central da fachada nascente (só se confirmares, ver §f).
7. **Terreno inclinado** (e soco aparente mais alto a poente).
8. **A mais / duplicado:** coruchéus extra nos cunhais da nave (#4); duas peças de escada redundantes (Degraus + Espelhos sobre Escada_Exterior_Norte); Colunas_Terraco (por confirmar).
9. **Fora do âmbito por agora** (decorativos): emblemas/insígnias em relevo nas pilastras, gradeamento da rua, tubos de exaustão.

---

## (e) Plano de correção (passos pequenos)

Regras para cada passo:
- trabalhar numa cópia nova (`…_v1.2.blend`) e guardar antes de começar;
- um passo = uma fachada ou um elemento;
- no fim de cada passo, voltar a correr os testes de malha e de folgas e os renders, e comparar com as sobreposições;
- exportar o FBX só no fim de cada bloco.

**Bloco 1: falhas técnicas** (sem mudar a forma)
1. Capiteis_Pilares: *Recalculate Outside* (Shift+N) para corrigir as 28 bases invertidas.
2. Apagar faces duplicadas e de área zero: Paredes_Edificio_Existente (8), Molduras_Entrada (2) e, nos interiores, Asnas, Revestimento, Tetos e Pavimento_Betao (≈ 23).
3. Terreno: subir o topo para z = 0 (ou baixar ligeiramente o edifício). Elimina a folga de 2 cm.
4. Escada norte: ficar só com **uma** representação (Escada_Exterior_Norte **ou** Degraus + Espelhos), alinhar o topo a 4,50 m e encostar à parede (x = 2,31).
5. Encostar Soco_Fachada_Nascente e Molduras_Entrada à face da parede (−3 cm).
6. Fechar as folgas da Cobertura_Principal com as paredes (1,8 mm–9 cm) e das coberturas dos anexos com a cornija.
7. Encostar Terraco_Piso1, Colunas_Terraco e Paredes_Volume_Novo a Lajes_Estrutura (1–1,4 cm).
8. Colisões, no `ViannaModelSetup.cs` (num passo à parte e só com a tua decisão): `Vidros` exteriores e `Guarda_*` com colisão (ou colisores simples).

**Bloco 2: coberturas e remates** (maior impacto visual no exterior)

9. Cobertura do **anexo norte**: recuar a cobertura de 4 águas para dentro das paredes (x 10,02…19,73 × y 21,09…25,80), arranque na cornija (≈ 4,8) e cumeeira a ≈ 5,9.
10. O mesmo para o **anexo sul** (x 10,51…20,23 × y −25,11…−20,45).
11. Coruchéus dos **cunhais da nave e da ala nascente**: apagar o coruchéu duplicado e deslocado; deixar um por cunhal com base de 1,13 m, na posição do DXF.
12. Cunhais nascentes dos anexos: prolongar as pilastras até ≈ 4,95 e acrescentar o remate piramidal.
13. Torres e coruchéus centrais: baixar os topos 0,16–0,21 m (12,50 e 10,65).
14. Volume novo: platibanda a 7,75 m.

**Bloco 3: fachada nascente** (principal)

15. Pilastras da porta: base em talude.
16. Janelas dos anexos (4 vãos): peitoril ≈ 0,9, vão ≈ 1,05 × 2,15 com bandeira; refazer as molduras.
17. Pilares dos portões: baixar para ≈ 2,5 m mais o remate; acrescentar o muro baixo entre o anexo sul e a nave.
18. Pequenos vãos nas pilastras laterais da porta; arco da janela superior (se confirmado).
19. Janelas das alas: ajustar para ≈ 1,0 × 0,95.

**Bloco 4: outras fachadas**

20. Poente: janelas do volume novo (pequenas e altas), depois de confirmares a cota do terreno.
21. Norte e Sul: rever os coruchéus (mesmo padrão do passo 11) e as janelas dos anexos nas fachadas N/S.

**Bloco 5: envolvente**

22. Terreno inclinado (pelo menos dois planos: poente ≈ −0,7 e nascente ≈ +0,3) com soco visível.
23. Muros a sudoeste e a nascente (alturas por confirmar).
24. Terraço/pala norte e Colunas_Terraco (depois de confirmares).
25. Casa giratória: altura do soco de betão.

---

## (f) O que precisas de confirmar ou medir

1. **v1 = v1.1.** Os dois ficheiros são idênticos. Querias gravar alterações no v1.1 que não ficaram guardadas?
2. **Cotas.** Tens os **PDF originais** (ou DWG com cotas)? Nos DXF as cotas escritas perderam-se, por isso todas as medidas são geométricas.
3. **Terreno:** cota real do passeio ou terreno junto às fachadas **poente** e **nascente**, em relação ao piso 0 interior. O Corte A sugere −0,7 e +0,3.
4. **Janela superior do corpo central (nascente):** arco abatido, como no DXF, ou retangular, como nas fotos de outra fachada? Uma foto da fachada nascente resolvia.
5. **Pilares dos portões e muro nascente:** altura real dos pilares (o modelo dá 3,65 m, o desenho ≈ 2,7–2,85 m) e altura do muro entre o anexo sul e a nave.
6. **Muros a sudoeste** (em volta da casa giratória): existem? Que altura têm?
7. **Terraço/pala norte e as duas Colunas_Terraco:** o limite poente da pala fica a x ≈ −8,2 (DXF) ou a −3,0 (modelo)? As colunas existem?
8. **Casa giratória:** altura do soco circular de betão (a foto sugere ≈ 0,4–0,6 m).
9. **Colisões:** o jogador deve poder atravessar vidros, guardas, portas e caixilharia? Hoje atravessa todos.
10. **Exportação FBX:** posso, num passo futuro, exportar com *Apply Transform* para tirar os −90° em X de cada filho no Unity?

---

### Anexo: reprodutibilidade

- Os JSON intermédios estão em `Referencias/_auditoria/dados/`.
- `blender-launcher.exe` (alias da Store) arranca o Blender de forma assíncrona, por isso cada execução em background escreve um ficheiro `.done` no fim.
- Nenhum `.blend`, FBX ou ficheiro do Unity foi alterado. Os SHA-256 dos `.blend` antes e depois coincidem e não foi criado nenhum `.blend1`.

---

## (g) Estado depois das correções (2026-11-30)

Ficheiro: `Blender_Source/UNITY_Viana_STARTS.blend`.

**Feito:**
- **Bloco 1 (falhas técnicas):**
  - passos 1–5 na v1.2: capitéis, faces duplicadas, terreno, escada norte e soco;
  - passo 5 concluído na v1.3: Molduras_Entrada encostada à parede;
  - passo 7 na v1.3: folgas Terraco/Lajes/Colunas/Paredes_Volume_Novo.
  - O passo 6 (folgas da Cobertura_Principal e das coberturas dos anexos) **não** foi feito.
- **Passo 8 (colisões):** juntaram-se `AVAC_`, `Guarda_` e `Vidros` aos prefixos do `ViannaModelSetup.cs`. As `Guarda_*_FG15` passam a ter colisão.
- **Correções novas (v1.3):**
  - passagem VI.53 com 2,00 m de altura e porta VI.52 com 3,50 m;
  - terraço superior: pátio aberto, platibandas, pilares de remate, guarda e recinto técnico aberto com plataforma, escada de madeira e AVAC;
  - empena poente: sem as abas do beirado, janelas laterais 0,40 m mais abaixo.
- **Pilares (imagens em `Referencias/_auditoria/v1.3/pilares/`):**
  - **Modelo copiado:** o pilar de canto NW do anexo sul. Copiaram-se a geometria e os materiais do corpo (`Pilares`, 0,775 × 0,775, Pedra_Cinza), do capitel (`Capiteis_Pilares`, 65 vértices, Pedra_Cinza) e do soco (`Pilares_Soco`, Granito_Cinza).
  - **Anexo norte:** novo objeto `Pilares_Anexo_Norte` com os 4 cantos.
    - Tem corpo, capitel e soco. A cornija vai de 4,95 a 5,07 e a ponta chega a 5,35. Pelo alçado nascente (021), o corpo vai até cerca de 4,95, a cornija até cerca de 5,09 e a ponta até cerca de 5,47.
    - Em SE e NE, os blocos de cunhal de `Paredes_Edificio_Existente` (0,775) foram substituídos pelos pilares.
    - A folha 013 desenha pilar em SW, SE e NE, mas **não em NW**. O pilar NW foi feito a pedido.
  - **Terraço:** `Pilares_Remate_Terraco` refeito.
    - Passou a ter material Pedra_Cinza e o capitel copiado. O colar assenta no cunhal da ala, a 4,20; a cornija vai de 4,83 a 4,95 e a ponta chega a 5,23. No corte C: cornija a 4,85–5,00 e ponta a 5,37.
    - A guarda e a platibanda da banda foram ajustadas aos pilares novos.
- **Correção a esta auditoria:** as **Colunas_Terraco aparecem na folha 011** (duas colunas, x −3,5…−2,9). O #16 da tabela c.1 e o ponto 8 da secção (d) estavam errados.

**Pendentes da Fase 1, estado depois da Fase 2 (4/12/2026):**
1. ✅ **Corredor do piso 0:** o interior acaba em y = 11,30, com porta dupla envidraçada (folhas em `Portas`, sem colisão). De 11,30 a 20,10 o pavimento é exterior (`Lajetas_Betao`).
2. ✅ **Cobertura verde:** acabamento a 5,69 (corte D), laje entre 5,01 e 5,41.
3. ✅ **Pilares NW/SW da nave:** corpo até 8,38 e remate até 8,70. Não levam pinha (decisão D1), por isso não chegam a 8,88.
4. ✅ **Colunas_Terraco:** a coluna norte foi recuada 0,15 e fica à face da laje (y 22,60…23,20), como na foto `patio_da_frente_03`.
5. ⏸ **Nível do terraço:** mantém-se 4,50, para coincidir com a escada (fora da Fase 2).
6. ✅ **Passos do plano (e):** feitos na Fase 2, exceto o terreno inclinado, que fica plano por decisão.
7. ✅ **Cobertura do anexo norte:** já não sai da platibanda nem atravessa os pilares.
8. ✅ **Frinchas antigas:** os tetos e as lajes interiores encostam às paredes; a cobertura verde encosta à fachada poente e à sul.

## Fase 2 (4/12/2026): estrutura igual à obra

**Ficheiros**
- Plano e decisões D1–D9: `Referencias/_auditoria/fase2/antes/PLANO_Fase2.md`.
- Imagens: `Referencias/_auditoria/fase2/antes/` e `Referencias/_auditoria/fase2/depois/` (foto, antes e depois lado a lado; os 4 alçados; a vista de cima).
- Script: `Blender_Source/scripts/fix_fase2.py`. Corre uma só vez sobre o `.blend` do commit 949b186.
- Testes reescritos:
  - `teste_malha.py`: defeitos de malha por objeto;
  - `teste_frinchas.py`: folgas de 3 mm a 8 cm entre objetos;
  - `snapshot.py`: impressão digital de cada objeto, para comparar com o commit.

**Decisões aplicadas**
- Regra geral: onde a obra e o PDF diferem, segue-se a obra.
- **D1, remate único:** em todos os pilares, uma laje saliente de 8 cm com 12 cm de espessura e uma pirâmide baixa de 20 cm, sem pinha.
- **D2:** salas poente com paredes e vão largo.
- **D3:** ressalto com remate inclinado em todas as pilastras de fachada.
- **D4:** muros a 1,0 m; pilares dos portões até cerca de 2,9.
- **D5:** casa giratória em vidro.
- **D6:** pilares NW/SW subidos (8,38, mais o remate).
- **D7:** cobertura verde a 5,69.
- **D8:** porta envidraçada no corredor.
- **D9:** apagado o `.blend1` antigo, que era igual ao `.blend`.

**Objetos novos**
- **Com colisão:**
  - `Pilares_Anexo_Sul`;
  - `Pilares_Simbolos`, motivo das pilastras altas em relevo de 2 cm;
  - `Paredes_Muros_Exteriores`;
  - `Pavimento_Rampa_Casa_Giratoria`.
- **Sem colisão** (ficam por trás de um recorte):
  - `Detalhe_Cortica_Nave`;
  - `Detalhe_Canhamo_Sala_Norte`;
  - `Detalhe_Canhamo_Sala_Meio`;
  - `Detalhe_Canhamo_Exterior_Escadas`;
  - `Detalhe_Palha_Sala_Meio`;
  - `Detalhe_Palha_Sala_Sul`.

**Renomeado:** `Revestimento_Cortica_Nave` → `Revestimento_Madeira_Nave`. O objeto passa a ter material `Madeira_Painel`.

**Materiais novos** (só cor): `Madeira_Painel`, `Cortica`, `Canhamo`, `Palha`, `Granito` (socos), `Aco_Laranja` (estrado da casa giratória).

**Testes**
- Malha: zero defeitos antes e depois (fronteiras, não-manifold, faces nulas ou duplicadas, normais).
- Comparação com o commit: mudaram 30 objetos, todos de pontos aprovados; 39 ficaram iguais.
- Frinchas: 258 pares e 9057 vértices antes; 265 pares e 10354 vértices depois (ficheiros `teste_*_antes.json` e `teste_*_depois.json` em `fase2/depois/`).
  - O aumento vem de geometria nova que, por desenho, fica a menos de 8 cm de outra:
    - relevo dos símbolos (2 cm);
    - aba de 4 cm dos socos à volta dos ressaltos;
    - molduras salientes e fundo dos recortes `Detalhe_*` (1,5 cm);
    - peças encaixadas, que o teste mede sem sinal.
  - Ficaram resolvidas, entre outras: tetos e laje de madeira ↔ paredes, cobertura verde ↔ parede poente, forro poente das salas ↔ parede, pilares ↔ capitéis antigos.

**Pendente (depois da Fase 2):**
1. **Nível do terraço** (4,50 contra cerca de 4,70 no corte A): mantém-se.
2. **Terreno inclinado:** fica plano por decisão.
3. **Valores estimados a confirmar em obra:**
   - casa giratória: 9,0 × 5,0, beirado 3,15 e cumeeira 4,00, com a porta na empena nascente;
   - anel da casa giratória com 0,40 m de altura (+ 0,05 de estrado);
   - rampa de 1,5 × 5,5 m, a nascente do anel;
   - vão largo das salas: 3,0 × 2,6;
   - posição e tamanho dos painéis de cânhamo e de palha;
   - traçado dos muros a sudoeste.
4. **Material das pilastras:** as pilastras continuam com `Pedra_Cinza`, mas na obra são rebocadas a branco. Fica para a fase dos revestimentos.
5. **Portão norte:** o caixilho de vidro com 4,3 m, que vinha da v1.3, foi retirado do vão e do troço até ao anexo, porque na foto `barreiras…lateral_norte_01` o vão está aberto e ao lado só há o murete. Falta saber que portão a obra vai pôr ali.
