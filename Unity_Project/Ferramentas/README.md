# Ferramentas

Scripts Python usados para gerar as texturas e o shader triplanar do modelo. Estão fora de `Assets/`
para o Unity não os importar. Só é preciso voltar a corrê-los se quiseres refazer uma textura ou o grafo.

Requisitos: Python 3 com `numpy`, `scipy` e `Pillow` (`pip install numpy scipy pillow`).

## gerar_texturas.py

Gera as 15 texturas de `Assets/Textures/` (ver `Assets/Textures/FONTES.md`):
- **texturas CC0 do ambientCG:** redimensiona-as e põe a suavidade (1 − rugosidade) no canal alfa;
  junta a oclusão à cor e passa o reboco a branco;
- **texturas das fotos do levantamento** (cortiça, cânhamo, palha, granito): torna-as repetíveis
  (tileable) e aplana a luz; a normal da cortiça é gerada a partir da imagem.

Antes de correr:
1. Descarrega de https://ambientcg.com os pacotes **1K-JPG** de: Plaster001, Concrete034, Concrete010,
   RoofingTiles006, WoodFloor051, Wood095, PavingStones109, Ground062S.
2. Extrai cada um para uma pasta com o nome do asset (ex.: `downloads/Plaster001/Plaster001_1K-JPG_Color.jpg`).
3. Garante que tens as fotos em `Referencias/fotos/levantamento_2026-12-03/` (não estão no Git).

Correr (a partir da raiz do repositório):

```
python -I Unity_Project/Ferramentas/gerar_texturas.py Referencias/fotos/levantamento_2026-12-03 <pasta_downloads> Unity_Project/Assets/Textures
```

Os 4 argumentos opcionais no fim (`y0 y1 x0 x1`) são o corte do cânhamo na foto, em píxeis; por omissão
usa os valores medidos nas juntas (302 1002 488 1202). Os ficheiros são reescritos no mesmo sítio,
por isso as definições de importação do Unity (tamanho, ASTC no Android) mantêm-se.

## gerar_grafo.py

Gera `Assets/Shaders/Viana_Triplanar.shadergraph`: um Shader Graph URP Lit com um nó Custom Function
que chama `Viana_Triplanar.hlsl`. Só é preciso se mudares as propriedades do grafo (o código do
triplanar está no `.hlsl`, que se edita diretamente).

```
python -I Unity_Project/Ferramentas/gerar_grafo.py Unity_Project/Assets/Shaders/Viana_Triplanar.shadergraph 40258defebba4ace9fade3b748ea901e
```

O segundo argumento é o GUID do `Viana_Triplanar.hlsl` (está no `Viana_Triplanar.hlsl.meta`).
Mantém o `.shadergraph.meta` que já existe, para os materiais continuarem ligados ao shader.
