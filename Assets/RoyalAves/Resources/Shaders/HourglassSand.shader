// Areia da ampulheta de areias coloridas (por enquanto só na janela Royal Magic/Blockers, aba Special > Ampulheta).
// Desenha só a areia, no mesmo quadro das artes da ampulheta (Art/Obstacles/Special/Hourglass): por cima do vidro e por
// baixo da moldura e do reflexo. O sprite (_MainTex) é a máscara dos bulbos: R = bulbo de cima, G = bulbo de baixo.
//
// Em cima: até 5 camadas empilhadas a partir do gargalo (_TopEdge = alturas v das divisas, de baixo para cima, 6 valores;
// camada com altura zero não aparece). Embaixo: as listras na ordem em que as cores desceram (_BotEdge, a partir do fundo).
// Quem chama calcula as alturas pelo volume de cada bulbo. A camada que está descendo cai pelo gargalo num fio de grãos
// (_Stream = força do fio, _StreamColor = cor), com um funil no topo da pilha de cima (_Dip) e um monte na de baixo (_Mound).
// Grão: textura neutra tileável (_SandTex) tingida pela cor da camada, com brilhinhos que mudam com o tempo (_T, segundos).
// Premultiplicado, como os outros shaders do jogo. No jogo: SpriteRenderer com o sprite da máscara e este material, e os
// valores por MaterialPropertyBlock (os arrays precisam ir por material.SetFloatArray / SetColorArray).
Shader "RoyalAves/HourglassSand"
{
    Properties
    {
        [PerRendererData] _MainTex ("Máscara dos bulbos (R cima, G baixo)", 2D) = "black" {}
        _SandTex ("Areia neutra (tileável)", 2D) = "gray" {}
        _Tiling ("Repetições da areia na largura", Float) = 5
        _Aspect ("Altura / largura do quadro", Float) = 1.58
        _CenterU ("Centro do vidro (u)", Float) = 0.5
        _Neck ("Gargalo (v)", Float) = 0.5
        _T ("Tempo", Float) = 0
        _Alpha ("Opacidade", Float) = 1
        _Wave ("Ondinha das divisas de cima", Float) = 0.012
        _Dip ("Funil no topo de cima", Float) = 0
        _Mound ("Monte embaixo", Float) = 0.03
        _Stream ("Fio de areia (0..1)", Float) = 0
        _StreamColor ("Cor do fio", Color) = (1, 0.8, 0.2, 1)
        _StreamWidth ("Largura do fio (u)", Float) = 0.018
        _StreamTo ("Fim do fio (v)", Float) = 0.2
        _Sparkle ("Brilhinhos", Float) = 1
        _Gold ("Brilho dourado (fim)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _SandTex;
            float _Tiling, _Aspect, _CenterU, _Neck, _T, _Alpha, _Wave, _Dip, _Mound, _Stream, _StreamWidth, _StreamTo, _Sparkle, _Gold;
            float4 _StreamColor;
            float _TopEdge[6], _BotEdge[6];
            float4 _TopColor[5], _BotColor[5];

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            // grão tingido: textura neutra (média ~0,5) vira luz e sombra da cor; brilhinhos piscando por cima
            float3 Sand(float2 uv, float3 color)
            {
                float2 st = float2(uv.x, uv.y * _Aspect) * _Tiling;
                float g = tex2D(_SandTex, st).r;
                float3 c = color * (0.45 + 1.05 * g);
                float2 cellUv = float2(uv.x, uv.y * _Aspect) * 140.0;
                float2 cellId = floor(cellUv);
                float h = hash(cellId);
                float twinkle = 0.5 + 0.5 * sin(_T * (2.0 + 4.0 * h) + h * 40.0);
                float d = length(frac(cellUv) - 0.5);
                float glint = step(0.93, h) * twinkle * twinkle * smoothstep(0.45, 0.05, d);
                return c + glint * _Sparkle * (0.35 + 0.65 * color);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float4 m = tex2D(_MainTex, uv);
                float inside = saturate(m.r + m.g);
                if (inside <= 0.001) return 0;
                float dx = uv.x - _CenterU;
                float3 tint = 0; float shade = 1; float a = 0; float2 sandUv = uv;

                // ---- bulbo de cima: camadas a partir do gargalo
                if (m.r > 0.001)
                {
                    float tb[6];
                    tb[0] = _TopEdge[0] - 0.05;      // a de baixo começa abaixo do gargalo (enche o funil do vidro)
                    int topIndex = 0;
                    for (int k1 = 1; k1 < 6; k1++)
                        if (_TopEdge[k1] - _TopEdge[k1 - 1] > 0.0005) topIndex = k1;
                    for (int k2 = 1; k2 < 6; k2++)
                    {
                        float e = _TopEdge[k2] + _Wave * sin(dx * 13.0 + k2 * 1.9) * (k2 < topIndex ? 1.0 : 0.6);
                        if (k2 == topIndex) e -= _Dip * exp(-dx * dx / 0.006);      // funil no meio do topo
                        tb[k2] = max(e, tb[k2 - 1]);
                    }
                    for (int k3 = 0; k3 < 5; k3++)
                    {
                        if (uv.y >= tb[k3] && uv.y < tb[k3 + 1] && _TopEdge[k3 + 1] - _TopEdge[k3] > 0.0005)
                        {
                            tint = _TopColor[k3].rgb;
                            float edge = min(uv.y - tb[k3], tb[k3 + 1] - uv.y);
                            shade = 1.0 - 0.32 * exp(-edge / 0.006);      // escurece de leve nas divisas
                            if (k3 + 1 == topIndex) shade *= 1.0 + 0.25 * exp(-(tb[k3 + 1] - uv.y) / 0.01);      // a superfície pega luz
                            a = m.r;
                        }
                    }
                }

                // ---- fio de areia caindo pelo gargalo até o monte de baixo
                if (_Stream > 0.001 && a < 0.5)
                {
                    float w = _StreamWidth * (0.7 + 0.3 * _Stream);
                    float core = smoothstep(w, w * 0.35, abs(dx));
                    float along = step(_StreamTo, uv.y) * step(uv.y, _Neck + 0.02);
                    float grains = noise(float2(dx * 900.0, uv.y * 140.0 + _T * 22.0));
                    float body = saturate(core * (0.55 + 0.8 * grains)) * along * _Stream;
                    if (body > 0.01)
                    {
                        tint = _StreamColor.rgb; shade = 0.85 + 0.3 * grains; sandUv = float2(uv.x, uv.y + _T * 0.6);
                        a = body * inside;
                    }
                }

                // ---- bulbo de baixo: listras na ordem em que desceram, monte no topo
                if (m.g > 0.001)
                {
                    float bb[6];
                    bb[0] = _BotEdge[0];
                    for (int k4 = 1; k4 < 6; k4++)
                    {
                        float rise = saturate((_BotEdge[k4] - _BotEdge[0]) / 0.04);
                        float mound = _Mound * rise * saturate(1.0 - dx * dx / 0.06);
                        bb[k4] = max(_BotEdge[k4] + mound - _Mound * rise * 0.5, bb[k4 - 1]);
                    }
                    for (int k5 = 0; k5 < 5; k5++)
                    {
                        if (uv.y >= bb[k5] && uv.y < bb[k5 + 1] && _BotEdge[k5 + 1] - _BotEdge[k5] > 0.0005)
                        {
                            tint = _BotColor[k5].rgb; sandUv = uv;
                            float edge = min(uv.y - bb[k5], bb[k5 + 1] - uv.y);
                            shade = 1.0 - 0.28 * exp(-edge / 0.006);
                            a = m.g;
                        }
                    }
                }

                if (a <= 0.001) return 0;
                float3 col = Sand(sandUv, tint) * shade;      // uma amostra só da textura, fora dos laços
                col = lerp(col, col * 0.6 + float3(1.0, 0.85, 0.35) * 0.7, _Gold);      // brilho dourado do fim
                a *= _Alpha;
                return fixed4(col * a, a);
            }
            ENDCG
        }
    }
}
