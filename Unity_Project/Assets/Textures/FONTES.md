# Fontes das texturas

Todas as texturas desta pasta são usadas pelo shader `Assets/Shaders/Viana_Triplanar.shadergraph`
(projeção triplanar, escala em metros). Nas texturas de cor, o canal alfa guarda a **suavidade**
(1 − rugosidade). Nas texturas CC0 com oclusão ambiente, a oclusão foi multiplicada na cor.
O Plaster001 foi passado a cinzento claro (sem cor e com as manchas atenuadas) para dar o reboco branco.
A Wood095 substitui a Wood087 proposta antes (a Wood087 é o corte das lâminas, não a face do painel).

Foram geradas pelo script `gerar_texturas.py` (fora do projeto) a partir dos pacotes 1K-JPG do ambientCG
e das fotos do levantamento de 3/12/2026 (`Referencias/fotos/levantamento_2026-12-03/`, fora do Git).

## Texturas CC0 (ambientCG)

Licença: **CC0 1.0** (domínio público), https://docs.ambientcg.com/license/

| Pasta | Ficheiro(s) | Asset ambientCG | Página | Materiais que a usam |
|---|---|---|---|---|
| Reboco | Plaster001_Cor.png, Plaster001_Normal.png | Plaster001 | https://ambientcg.com/view?id=Plaster001 | Reboco_Branco (e pilastras, via remap de Pedra_Cinza), Parede_Interior, Teto_Branco, Moldura_Branca, Reboco_Cinza |
| Betao | Concrete034_Cor.png | Concrete034 | https://ambientcg.com/view?id=Concrete034 | Betao, Betao_Polido |
| Lajetas_Betao | Concrete010_Cor.png | Concrete010 | https://ambientcg.com/view?id=Concrete010 | Lajetas_Betao |
| Telha_Ceramica | RoofingTiles006_Cor.png, RoofingTiles006_Normal.png | RoofingTiles006 | https://ambientcg.com/view?id=RoofingTiles006 | Telha_Ceramica |
| Soalho_Madeira | WoodFloor051_Cor.png | WoodFloor051 | https://ambientcg.com/view?id=WoodFloor051 | Soalho_Madeira |
| Madeira | Wood095_Cor.png | Wood095 | https://ambientcg.com/view?id=Wood095 | Madeira_Painel, Viga_Madeira, Teto_Madeira, Painel_PR01, OSB |
| Pavimento_Exterior | PavingStones109_Cor.png | PavingStones109 | https://ambientcg.com/view?id=PavingStones109 | Terreno |
| Gravilha_Cobertura | Ground062S_Cor.png | Ground062S | https://ambientcg.com/view?id=Ground062S | Relva_Cobertura (brita com terra) |

## Texturas feitas a partir das fotos do levantamento

Fotos tiradas pela equipa do projeto na obra (uso no projeto). Tornadas repetíveis (tileable), com a
iluminação aplanada; as normais foram geradas a partir da luminância.

| Pasta | Ficheiro(s) | Foto de origem (em `levantamento_2026-12-03/`) | Notas | Materiais |
|---|---|---|---|---|
| Cortica | Cortica_Foto_Cor.png, Cortica_Foto_Normal.png | `interior_espaco_principal/WhatsApp Image 2026-12-04 at 14.28.55 (4).jpeg` | corte da placa entre as anilhas | Cortica, Cortica_ICB |
| Canhamo | Canhamo_Foto_Cor.png | `3_salas_exteriores/sala_mais_norte/WhatsApp Image 2026-12-04 at 14.28.01.jpeg` | 1 bloco × 2 fiadas, cortado pelas juntas; ≈ 0,6 m | Canhamo |
| Palha | Palha_Foto_Cor.png | `3_salas_exteriores/sala_do_meio/WhatsApp Image 2026-12-04 at 14.28.34.jpeg` | síntese aleatória de pedaços; brilhos do plástico cortados | Palha |
| Granito | Granito_Foto_Cor.png | `divisao_norte/fascada/WhatsApp Image 2026-12-04 at 14.29.12 (1).jpeg` | socos das pilastras junto à porta norte; tom clareado (a foto está à sombra); resolução de origem baixa | Granito, Granito_Cinza, Granito_Escuro |

## Orçamento

15 texturas: 12 de cor (9 × 1024 px, 3 × 512 px) e 3 normais (512 px).
Android: cor em ASTC 6×6, normais em ASTC 5×5, com mipmaps.
