// ============================================================================
// Viana_Triplanar.hlsl
// Função usada pelo nó Custom Function do Viana_Triplanar.shadergraph.
//
// Projeta a textura a partir dos três eixos (X, Y, Z) em vez de usar UVs, porque
// a maior parte das malhas do modelo não tem UVs. A escala está em METROS:
// Escala = 2 quer dizer que a textura se repete de 2 em 2 metros.
//
// Para ser leve em Android:
//  - a mistura entre eixos é estreita (Nitidez alta): em paredes, chãos e tetos
//    (quase tudo no edifício é ortogonal) só um eixo conta;
//  - os eixos com peso quase nulo não são lidos (if com derivadas calculadas antes,
//    para os mipmaps continuarem certos).
//
// EspacoObjeto = verdadeiro: projeta no espaço do objeto (para peças que se mexem,
// como a casa giratória e o elevador, senão a textura "escorrega" na peça).
// ============================================================================

#ifndef VIANA_TRIPLANAR_INCLUDED
#define VIANA_TRIPLANAR_INCLUDED

void ViaTriplanar_float(
    float3 PosWS, float3 NormalWS, float3 PosOS, float3 NormalOS,
    UnityTexture2D BaseMap, UnityTexture2D BumpMap,
    float4 BaseColor, float Escala, float Nitidez, float ForcaNormal, float Suavidade,
    bool EspacoObjeto,
    out float3 Cor, out float Smooth, out float3 NormalOut)
{
    // Posição e normal no espaço escolhido
    float3 p = EspacoObjeto ? PosOS : PosWS;
    float3 n = normalize(EspacoObjeto ? NormalOS : NormalWS);
    p /= max(Escala, 0.001);

    // Pesos de cada eixo: potência alta = mistura estreita
    float3 w = pow(abs(n), max(Nitidez, 1.0));
    w /= (w.x + w.y + w.z);

    // Sinal da normal, para a textura não aparecer espelhada nas faces opostas
    float3 s = n < 0 ? -1.0 : 1.0;

    // Coordenadas de cada plano (a direção "para cima" da textura é o eixo Y nas paredes)
    float2 uvX = float2(p.z * s.x, p.y);
    float2 uvY = float2(p.x * s.y, p.z);
    float2 uvZ = float2(-p.x * s.z, p.y);

    // Derivadas calculadas fora dos if (necessárias para os mipmaps)
    float3 dpx = ddx(p), dpy = ddy(p);
    float2 dxX = float2(dpx.z * s.x, dpx.y), dyX = float2(dpy.z * s.x, dpy.y);
    float2 dxY = float2(dpx.x * s.y, dpx.z), dyY = float2(dpy.x * s.y, dpy.z);
    float2 dxZ = float2(-dpx.x * s.z, dpx.y), dyZ = float2(-dpy.x * s.z, dpy.y);

    const float minimo = 0.01;  // abaixo deste peso o eixo não é lido
    float4 c = 0;
    float3 tnX = float3(0, 0, 1), tnY = float3(0, 0, 1), tnZ = float3(0, 0, 1);

    [branch] if (w.x > minimo)
    {
        c += SAMPLE_TEXTURE2D_GRAD(BaseMap.tex, BaseMap.samplerstate, uvX, dxX, dyX) * w.x;
        tnX = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(BumpMap.tex, BumpMap.samplerstate, uvX, dxX, dyX));
    }
    [branch] if (w.y > minimo)
    {
        c += SAMPLE_TEXTURE2D_GRAD(BaseMap.tex, BaseMap.samplerstate, uvY, dxY, dyY) * w.y;
        tnY = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(BumpMap.tex, BumpMap.samplerstate, uvY, dxY, dyY));
    }
    [branch] if (w.z > minimo)
    {
        c += SAMPLE_TEXTURE2D_GRAD(BaseMap.tex, BaseMap.samplerstate, uvZ, dxZ, dyZ) * w.z;
        tnZ = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(BumpMap.tex, BumpMap.samplerstate, uvZ, dxZ, dyZ));
    }
    // compensa os pesos ignorados
    float soma = (w.x > minimo ? w.x : 0) + (w.y > minimo ? w.y : 0) + (w.z > minimo ? w.z : 0);
    c /= max(soma, 1e-4);

    // Cor: textura x cor do material. Alfa da textura = suavidade.
    Cor = c.rgb * BaseColor.rgb;
    Smooth = saturate(c.a * Suavidade);

    // Normais: mistura "whiteout" (método de Ben Golus), com o sinal de cada eixo
    tnX.xy *= ForcaNormal; tnY.xy *= ForcaNormal; tnZ.xy *= ForcaNormal;
    tnX.x *= s.x; tnY.x *= s.y; tnZ.x *= -s.z;
    tnX = float3(tnX.xy + n.zy, abs(tnX.z) * n.x);
    tnY = float3(tnY.xy + n.xz, abs(tnY.z) * n.y);
    tnZ = float3(tnZ.xy + n.xy, abs(tnZ.z) * n.z);
    float3 nb = normalize(tnX.zyx * w.x + tnY.xzy * w.y + tnZ.xyz * w.z);

    // O nó devolve a normal em espaço do mundo
    NormalOut = EspacoObjeto ? TransformObjectToWorldNormal(nb) : nb;
}

// Versão de meia precisão (o Shader Graph pede-a se o grafo estiver em "half")
void ViaTriplanar_half(
    float3 PosWS, float3 NormalWS, float3 PosOS, float3 NormalOS,
    UnityTexture2D BaseMap, UnityTexture2D BumpMap,
    float4 BaseColor, float Escala, float Nitidez, float ForcaNormal, float Suavidade,
    bool EspacoObjeto,
    out float3 Cor, out float Smooth, out float3 NormalOut)
{
    ViaTriplanar_float(PosWS, NormalWS, PosOS, NormalOS, BaseMap, BumpMap, BaseColor,
        Escala, Nitidez, ForcaNormal, Suavidade, EspacoObjeto, Cor, Smooth, NormalOut);
}

#endif
