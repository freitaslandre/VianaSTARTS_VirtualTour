# Otimização — medição de base (antes)

Data: 2026-12-15 · Unity 6.3 URP · Editor em Play mode · cena `SampleScene`
Máquina: Intel i5-12450H + NVIDIA RTX 3050 Laptop (os valores de FPS do Editor são só indicativos)

## Como foi medido

- Batches, SetPass, triângulos e projetores de sombra: estatísticas do Game view (`UnityStats`) num frame,
  com o minimapa desligado (desenha 1 em cada 4 frames e baralharia os números). Resolução do Game view: 861×398.
- FPS: tempo médio de 40 renders da câmara principal para uma RenderTexture 1920×1080, com sincronização
  CPU+GPU (ReadPixels) depois de cada render → "FPS equivalente" = 1000 / ms.
- Qualidade "PC" = `PC_RPAsset` (Forward+, SSAO, 4 cascatas, sombras suaves, 50 m).
  Qualidade "Mobile" = `Mobile_RPAsset` (Forward, 1 cascata, render scale 0,8, 50 m) — é a predefinida em WebGL e Android.

| Vista | Posição da câmara | Qualidade | Triângulos | Batches | SetPass | Projetores de sombra | ms (1080p) | FPS eq. |
|---|---|---|---:|---:|---:|---:|---:|---:|
| Exterior (edifício todo) | (62; 23,6; −48) → centro | PC | 318 085 | 732 | 94 | 30 | 13,6 | 74 |
| Nave | (16; 1,6; −3) → −X | PC | 428 024 | 1 067 | 116 | 474 | 9,8 | 102 |
| Sala poente | (−10,5; 1,6; 5,2) → −X | PC | 186 190 | 379 | 115 | 206 | 8,1 | 124 |
| Exterior (edifício todo) | idem | Mobile | 162 047 | 391 | 66 | 14 | 9,1 | 110 |
| Nave | idem | Mobile | 173 800 | 492 | 74 | 166 | 10,8 | 93 |
| Sala poente | idem | Mobile | 66 476 | 168 | 73 | 58 | 9,5 | 105 |

## Dados da cena

- 154 MeshRenderers ativos, 74 Static; 66 940 triângulos no total (o edifício tem ~30 000).
- ~36 000 triângulos (54 %) são esferas de 768 triângulos dos POIs (22), das ligações do POI P08 (24) e do marcador
  da casa giratória — todas Unlit e a projetar sombra.
- 1 luz direcional Realtime, sombras suaves; sem lightmaps, sem Light Probes, sem Reflection Probes, sem LOD,
  sem dados de Occlusion Culling. Reflexos do ambiente = céu (daí o chão polido azul no interior).
- Os triângulos por frame (160 k–430 k) são 3 a 6 vezes os da cena: a diferença vem quase toda do mapa de sombras
  (cada cascata volta a desenhar o edifício inteiro).

---

# Depois da otimização

Mesmas vistas, mesmas posições de câmara, minimapa desligado, Occlusion Culling ligado (configuração final).

| Vista | Qualidade | Triângulos antes → depois | Batches antes → depois | SetPass antes → depois | Proj. sombra antes → depois | ms 1080p antes → depois* |
|---|---|---:|---:|---:|---:|---:|
| Exterior | PC | 318 085 → 97 076 (−69 %) | 732 → 382 (−48 %) | 94 → 80 | 30 → 0 | 13,6 → 3,5 |
| Nave | PC | 428 024 → 69 068 (−84 %) | 1 067 → 270 (−75 %) | 116 → 94 | 474 → 40 | 9,8 → 5,7 |
| Sala poente | PC | 186 190 → 29 724 (−84 %) | 379 → 108 (−72 %) | 115 → 78 | 206 → 0 | 8,1 → 3,6 |
| Exterior | Mobile | 162 047 → 96 558 (−40 %) | 391 → 330 (−16 %) | 66 → 40 | 14 → 0 | 9,1 → 1,9 |
| Nave | Mobile | 173 800 → 68 790 (−60 %) | 492 → 212 (−57 %) | 74 → 52 | 166 → 20 | 10,8 → 3,2 |
| Sala poente | Mobile | 66 476 → 29 686 (−55 %) | 168 → 70 (−58 %) | 73 → 40 | 58 → 0 | 9,5 → 1,9 |

\* Os tempos "depois" são a mediana de 5 rondas intercaladas de 30 renders; os "antes" foram uma única ronda,
que no Editor apanha aquecimento e ruído (repetida assim, a configuração nova dava 6–14 ms). Por isso o ganho em
FPS está sobrestimado: os números fiáveis para o relatório são triângulos, batches e projetores de sombra.
Os FPS reais têm de ser medidos no telemóvel e no browser.

## O que foi aplicado

- Sol Mixed em modo Shadowmask (nos dois níveis de qualidade): o estático tem luz, sombra e AO cozidos e saiu do
  mapa de sombras; só a casa giratória, a cabine do elevador e afins projetam sombra em tempo real.
- Lightmaps: GPU Progressive, 12 texels/m, máx. 2048, sem direcionalidade, compressão normal, AO cozido.
  Escala por objeto: Terreno 0,25; coberturas 0,5; pavimentos 1,5; resto 1. 27 peças pequenas/escondidas
  (AVAC, calhas, condutas, caixilharia, vidros, luminárias, portas, guardas…) recebem luz por Light Probes.
  Tetos e lajes com Lightmap Parameters próprios (`Tetos_Pushoff`) para tirar manchas no teto.
- 607 Light Probes (pontos de navegação a 0,5 m e 2,2 m, poço do elevador, à volta da casa giratória) e
  13 Reflection Probes cozidas de 128 px com box projection (exterior, nave, salas, átrio, piso 1, anexos).
- Qualidade PC: 2 cascatas, sombras a 35 m, sombras suaves médias, SSAO desligado (passa a AO cozido).
  Qualidade Mobile (WebGL/Android): sem HDR, sem pós-processamento, sombras duras a 25 m, render scale 0,75.
- Marcadores (POIs, ligações, marcador da casa giratória): esfera de 768 → 320 triângulos e sem sombra;
  os colliders (SphereCollider) não mudaram, por isso o clique é igual.
- LOD Group "LOD0 + Culled" (desaparece abaixo de 2 % da altura do ecrã) em 20 peças pequenas.
- Template WebGL `Viana_DPR`: limita o devicePixelRatio a 1,5.
- Lightmaps em WebGL codificados em "Normal" (DXT5) em vez de BC6H.

## Occlusion Culling

| Vista | Qualidade | Batches sem → com | Triângulos sem → com | ms sem → com |
|---|---|---:|---:|---:|
| Exterior | PC / Mobile | 382 → 382 / 330 → 330 | igual | igual |
| Nave | PC | 375 → 270 (−28 %) | 87 592 → 69 068 | 5,6 → 5,7 |
| Sala poente | PC | 118 → 108 (−8 %) | 31 492 → 29 724 | — |
| Nave | Mobile | 314 → 212 (−32 %) | 86 390 → 68 790 | 3,0 → 3,2 |
| Sala poente | Mobile | 80 → 70 (−12 %) | 31 454 → 29 686 | — |

Ficou ligado: reduz 8–32 % dos batches no interior (nada no exterior) e custa 180 KB. Na GPU do portátil o tempo
não muda (o custo aqui não está nas draw calls); o ganho esperado é no CPU de telemóveis e do WebGL, que é onde
as draw calls pesam — a confirmar no telemóvel. Para o retirar: Window ▸ Rendering ▸ Occlusion Culling ▸ Clear.

## Porque não usámos o Mesh LOD automático do Unity 6

O Mesh LOD do importador gera versões simplificadas de cada malha e escolhe-as pelo tamanho que a malha ocupa no ecrã.
Neste modelo isso quase não dá ganho, por duas razões. Primeiro, as malhas já são simples: o edifício inteiro tem
~30 000 triângulos e a maior peça tem 4 800, por isso o custo não está nos vértices. Segundo, os elementos repetitivos
(pilastras, coruchéus, caixilharia, estruturas metálicas) vêm do Blender juntos numa só malha que ocupa o edifício
todo; essa malha está sempre "perto" e grande no ecrã, logo nunca passaria a um LOD mais simples. Em vez disso,
usámos LOD Group só com "LOD0 + Culled" nas peças pequenas e soltas (AVAC, símbolos, detalhes, tubos, escada
técnica), que simplesmente deixam de ser desenhadas quando ficam pequenas no ecrã, e tirámos os elementos estáticos
do mapa de sombras, que era o verdadeiro custo (3 a 6 vezes os triângulos da cena por frame).

## Onde ficam os dados de iluminação

- `Assets/Scenes/SampleScene/`: lightmaps, shadowmask, Reflection Probes, `LightingData.asset` e
  `OcclusionCullingData.asset`. É a pasta que o Unity gera ao lado da cena e onde volta a escrever em cada cozedura.
- `Assets/Iluminacao/`: definições da cozedura (`Viana_Iluminacao.lighting`) e os Lightmap Parameters dos tetos
  (`Tetos_Pushoff.giparams`).

## Tamanho dos dados de iluminação

- Em disco: 7,9 MB (lightmaps e shadowmask 5,8 MB; Reflection Probes 1,6 MB; LightingData 0,4 MB; Occlusion 0,18 MB).
- Em memória de vídeo na build: ~3 MB de lightmaps (DXT5/ETC2: 2 × 1024² + 1 × 512²) + ~6 MB de shadowmask
  (sem compressão) + ~1 MB de Reflection Probes ≈ 10 MB.
