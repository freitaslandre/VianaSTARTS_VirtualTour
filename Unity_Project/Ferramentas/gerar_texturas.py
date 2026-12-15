# Gera as texturas do projeto: CC0 (ambientCG) redimensionadas e texturas tileable das fotos.
# Uso: python -I gerar_texturas.py <pasta_fotos> <pasta_downloads> <pasta_Assets_Textures>
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage

FOT, DL, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
rng = np.random.default_rng(7)

def carregar(p):
    return np.asarray(Image.open(p).convert("RGB"), dtype=np.float32) / 255.0

def guardar(arr, pasta, nome, tamanho):
    os.makedirs(os.path.join(OUT, pasta), exist_ok=True)
    arr = np.clip(arr, 0, 1)
    modo = "RGBA" if arr.shape[2] == 4 else "RGB"
    im = Image.fromarray((arr * 255 + 0.5).astype(np.uint8), modo)
    if im.width != tamanho:
        im = im.resize((tamanho, tamanho), Image.LANCZOS)
    im.save(os.path.join(OUT, pasta, nome))
    print("ok", pasta, nome, tamanho)

def blur_wrap(a, s):
    return ndimage.gaussian_filter(a, sigma=(s, s, 0) if a.ndim == 3 else s, mode="wrap")

def aplanar_luz(a, s):
    # tira gradientes de iluminação: divide pela média local e repõe a média global
    media = a.reshape(-1, 3).mean(0)
    baixa = blur_wrap(a, s)
    return a / np.maximum(baixa, 1e-3) * media

def tornar_tileable(a, borda=0.25):
    # mistura a imagem com uma cópia deslocada a meio; perto das margens usa a cópia,
    # que é contínua através da junta, por isso o resultado repete sem costura
    h, w, _ = a.shape
    r = np.roll(a, (h // 2, w // 2), (0, 1))
    y = np.minimum(np.arange(h), h - 1 - np.arange(h)) / (h * borda)
    x = np.minimum(np.arange(w), w - 1 - np.arange(w)) / (w * borda)
    m = np.clip(np.minimum.outer(y, x), 0, 1)
    m = m * m * (3 - 2 * m)
    return a * m[..., None] + r * (1 - m[..., None])

def quilting(fontes, tam, patch, n):
    # síntese estocástica: espalha pedaços das fontes num quadro que dá a volta (tileable)
    acc = np.zeros((tam, tam, 3), np.float32); pw = np.zeros((tam, tam), np.float32)
    g = np.hanning(patch)[:, None] * np.hanning(patch)[None, :] + 1e-4
    for _ in range(n):
        f = fontes[rng.integers(len(fontes))]
        y0 = rng.integers(0, f.shape[0] - patch + 1); x0 = rng.integers(0, f.shape[1] - patch + 1)
        p = f[y0:y0 + patch, x0:x0 + patch]
        if rng.random() < 0.5: p = p[:, ::-1]
        ty, tx = rng.integers(tam), rng.integers(tam)
        ys = (np.arange(patch) + ty) % tam; xs = (np.arange(patch) + tx) % tam
        acc[np.ix_(ys, xs)] += p * g[..., None]; pw[np.ix_(ys, xs)] += g
    return acc / pw[..., None]

def normal_de_altura(alt, forca):
    # normal em convenção OpenGL (+Y para cima), como o Unity espera
    gx = ndimage.sobel(alt, 1, mode="wrap"); gy = ndimage.sobel(alt, 0, mode="wrap")
    n = np.dstack([-gx * forca, gy * forca, np.ones_like(alt)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

def lum(a):
    return a @ np.array([0.299, 0.587, 0.114], np.float32)

def com_suavidade(rgb, suav):
    s = suav if np.ndim(suav) == 2 else np.full(rgb.shape[:2], suav, np.float32)
    return np.dstack([rgb, s])

# ---------------- CC0 (ambientCG) ----------------
cc0 = [  # (id, pasta, tamanho cor, tamanho normal ou None)
    ("Plaster001", "Reboco", 1024, 512),
    ("Concrete034", "Betao", 1024, None),
    ("Concrete010", "Lajetas_Betao", 1024, None),
    ("RoofingTiles006", "Telha_Ceramica", 1024, 512),
    ("WoodFloor051", "Soalho_Madeira", 1024, None),
    ("Wood095", "Madeira", 1024, None),
    ("PavingStones109", "Pavimento_Exterior", 1024, None),
    ("Ground062S", "Gravilha_Cobertura", 512, None),
]
for aid, pasta, tc, tn in cc0:
    base = os.path.join(DL, aid, aid + "_1K-JPG_")
    cor = carregar(base + "Color.jpg")
    rough = carregar(base + "Roughness.jpg")[..., 0]
    ao_p = base + "AmbientOcclusion.jpg"
    if os.path.exists(ao_p):  # junta a oclusão à cor (poupa uma textura)
        cor = cor * (0.35 + 0.65 * carregar(ao_p)[..., :1])
    if aid == "Plaster001":
        # reboco pintado de branco: tira a cor e as manchas fortes, fica claro e só com o grão
        l = lum(cor); v = l - l.mean()
        cor = np.repeat((0.93 + v * 0.45)[..., None], 3, axis=2)
    guardar(com_suavidade(cor, 1.0 - rough), pasta, aid + "_Cor.png", tc)
    if tn:
        guardar(carregar(base + "NormalGL.jpg"), pasta, aid + "_Normal.png", tn)

# ---------------- Fotos do levantamento ----------------
P = lambda r: carregar(os.path.join(FOT, r))

# Cortiça: placa à direita da junta, entre as duas anilhas
f = P("interior_espaco_principal/WhatsApp Image 2026-12-04 at 14.28.55 (4).jpeg")
c = f[800:1240, 690:1130]
c = aplanar_luz(c, 60)
c = tornar_tileable(c)
alt = lum(c); alt = alt - ndimage.gaussian_filter(alt, 8, mode="wrap")
guardar(com_suavidade(c, 0.12), "Cortica", "Cortica_Foto_Cor.png", 1024)
guardar(normal_de_altura(alt, 6.0), "Cortica", "Cortica_Foto_Normal.png", 512)

# Cânhamo: um período do aparelho (2 fiadas x 1 bloco), cortado pelas juntas
f = P("3_salas_exteriores/sala_mais_norte/WhatsApp Image 2026-12-04 at 14.28.01.jpeg")
# posições das juntas medidas na foto (px na resolução original)
y0, y1 = int(sys.argv[4]) if len(sys.argv) > 4 else 302, int(sys.argv[5]) if len(sys.argv) > 5 else 1002
x0, x1 = int(sys.argv[6]) if len(sys.argv) > 6 else 488, int(sys.argv[7]) if len(sys.argv) > 7 else 1202
c = f[y0:y1, x0:x1]
c = np.asarray(Image.fromarray((c * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS), np.float32) / 255
c = aplanar_luz(c, 120)
c = tornar_tileable(c, borda=0.03)
guardar(com_suavidade(c, 0.08), "Canhamo", "Canhamo_Foto_Cor.png", 1024)

# Palha: massa de palha ao centro, longe dos reflexos do plástico
f = P("3_salas_exteriores/sala_do_meio/WhatsApp Image 2026-12-04 at 14.28.34.jpeg")
c = f[280:800, 820:1340]
c = aplanar_luz(c, 70)
c = np.minimum(c, np.median(c.reshape(-1, 3), 0) * 1.6)  # corta os brilhos do plástico
c = quilting([c], 512, 160, 90)  # síntese aleatória: evita o padrão repetido
c = c / c.reshape(-1, 3).mean(0) * np.array([0.66, 0.54, 0.34], np.float32)  # tom dourado da palha seca
guardar(com_suavidade(c, 0.10), "Palha", "Palha_Foto_Cor.png", 512)

# Granito (socos): pedaços dos dois socos ao lado da porta norte, por síntese estocástica
f = P("divisao_norte/fascada/WhatsApp Image 2026-12-04 at 14.29.12 (1).jpeg")
fontes = [f[1413 + 78:1413 + 148, 835:1075], f[1413 + 52:1413 + 118, 25:215]]
fontes = [aplanar_luz(x, 20) for x in fontes]
c = quilting(fontes, 256, 48, 260)
# a foto está à sombra (fachada norte): repõe o tom claro do granito de Ponte de Lima,
# mantendo e reforçando a variação do grão
alvo = np.array([0.70, 0.69, 0.66], np.float32)
media = c.reshape(-1, 3).mean(0)
var = lum(c) - lum(c).mean()
c = alvo + (c - media).mean(2, keepdims=True) * 0.6 + var[..., None] * 1.6
guardar(com_suavidade(c, 0.18), "Granito", "Granito_Foto_Cor.png", 512)
