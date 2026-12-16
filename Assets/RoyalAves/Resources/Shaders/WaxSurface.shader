// Cera (preview Royal Magic > Blockers, Upper Layer > Cera): manto único de cera derretida por cima do tabuleiro.
// v11 (refeito do zero): FORMA primeiro, depois ALTURA por inflação, NORMAL dessa altura e cor por MATCAP.
// _MainTex = máscara (y para cima, uma casa de folga em volta):
//   R = distância com sinal até o contorno (0,5 = contorno; 0 e 1 = uma casa para fora / para dentro),
//   B = distância normalizada até a borda de cada escorrido (0 = fora, 1 = miolo), camada por cima do corpo.
// Altura = travesseiro (raiz da distância) + 2 ondas grandes e suaves (sem ruído) + tubo inflado dos escorridos.
// Cor = _Matcap (gerado em C#, Art/Obstacles/UpperLayer/Wax/wax_matcap.png) lido com normal.xy, oclusão âmbar
// nos vales e embaixo dos escorridos. Rachadura por casa (_CrackA) com CrackDepth, igual à v10.
// As cores são pensadas em sRGB e convertidas no fim quando o projeto é Linear.
Shader "RoyalAves/WaxSurface"
{
    Properties
    {
        _MainTex ("Máscara", 2D) = "black" {}
        _Matcap ("Matcap", 2D) = "white" {}
        _Crack ("Rachadura", 2D) = "black" {}
        _WaxHeight ("WaxHeight", Float) = 1
        _WaveScale ("WaveScale (casas por repetição)", Float) = 3.2
        _EdgeThickness ("EdgeThickness (casa)", Float) = 0.3
        _NormalStrength ("NormalStrength", Float) = 1
        _HighlightStrength ("HighlightStrength", Float) = 1.2
        _Smoothness ("Smoothness", Float) = 0.75
        _CrackDepth ("CrackDepth", Float) = 0.6
        _CrackScale ("Rachadura (x casa)", Float) = 0.95
        _Wobble ("Borda ondulada", Float) = 1
        _Glow ("Calor de dentro", Float) = 1
        _Light ("Luz", Float) = 1
        _Shade ("Âmbar na borda", Float) = 0.8
        _Alpha ("Alpha", Float) = 1
        _Straight ("Saída com alpha direto (Blit)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Matcap, _Crack;
            float4 _Grid;      // x, y = casas da máscara (com folga); z = linhas do tabuleiro; w = colunas do tabuleiro
            float _WaxHeight, _WaveScale, _EdgeThickness, _NormalStrength, _HighlightStrength, _Smoothness, _CrackDepth;
            float _CrackScale, _Wobble, _Glow, _Light, _Shade, _Alpha, _Straight;
            float _CrackA[64], _Flash[64];

            // paleta (sRGB) usada pela rachadura e pela oclusão
            static const float3 kHigh   = float3(1.00, 0.99, 0.92);
            // cor da vela (marfim/creme com sombra pêssego), antes era amarelo-âmbar
            static const float3 kTop    = float3(1.00, 0.96, 0.86);
            static const float3 kEdge   = float3(0.92, 0.76, 0.56);
            static const float3 kDeep   = float3(0.80, 0.58, 0.38);
            static const float3 kAO     = float3(0.97, 0.86, 0.74);   // multiplicador pêssego (nunca cinza)

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o;
            }

            // contorno recortado (vieiras): deslocamento de baixa frequência, só senos (sem ruído)
            float Dist(float r, float2 g, float calm)
            {
                float wob = 0.045 * sin(g.x * 8.2 + 1.7 * sin(g.y * 2.3 + 0.5)) + 0.045 * sin(g.y * 7.6 + 1.5 * sin(g.x * 2.1 + 1.9))
                          + 0.03 * sin(g.x * 3.1 + g.y * 2.7);
                return (r - 0.5) * 2.0 + wob * _Wobble * (1 - calm);
            }

            // 2 ondas grandes e lisas (0..1): faixas diagonais como na referência, com domínio entortado por senos
            float Waves(float2 g)
            {
                float2 q = g + 0.55 * float2(sin(g.y * 0.83 + 1.3), sin(g.x * 0.71 + 0.4));
                float sc = max(_WaveScale, 0.5);
                float s1 = 0.5 + 0.5 * sin(dot(q, float2(-0.45, 0.89)) * 6.2832 / (sc * 0.5));
                float s2 = 0.5 + 0.5 * sin(dot(q, float2(0.28, 0.96)) * 6.2832 / sc + 1.7);
                return 0.65 * pow(s1, 0.75) + 0.35 * pow(s2, 0.75);
            }

            // altura do corpo em casas: travesseiro (raiz da distância) + ondas
            float Height(float2 uv)
            {
                float2 g = uv * _Grid.xy;
                float3 m = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                float dist = Dist(m.r, g, m.g);
                float R = max(_EdgeThickness * 1.6, 0.05);
                float x = saturate(max(dist, m.b * 0.27) / R);   // silhueta = corpo unido aos escorridos (o rolo da borda entra no escorrido)
                float body = 0.36 * sqrt(saturate(x * (2 - x)));
                float inner = smoothstep(0.05, 0.75, dist);
                float waves = 0.6 * _WaxHeight * Waves(g) * inner;
                return body + waves;
            }

            // escorrido: camada própria por cima do corpo, com inflação própria (tubo gordo, ponta redonda)
            float DripHeight(float2 uv)
            {
                float bb = 1 - saturate(tex2Dlod(_MainTex, float4(uv, 0, 0)).b);
                return 0.16 * (1 - bb * bb);
            }

            float3 ToOut(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return GammaToLinearSpace(c);
                #endif
            }
            float3 ToGamma(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return LinearToGammaSpace(c);
                #endif
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 g = uv * _Grid.xy;
                float3 m = tex2D(_MainTex, uv).rgb;
                float dist = Dist(m.r, g, m.g);
                float distU = m.b > 0.001 ? max(dist, m.b * 0.27) : dist;   // silhueta = corpo unido aos escorridos
                float aBody = saturate(distU / max(fwidth(dist), 1e-4) + 0.5);
                float aDrip = saturate(m.b / max(fwidth(m.b), 1e-4));
                float a = max(aBody, aDrip);

                // sombra de contato macia no tabuleiro (embaixo/direita), do corpo e dos escorridos
                float2 us = uv + float2(-0.04, 0.07) / _Grid.xy;
                float3 ms = tex2D(_MainTex, us).rgb;
                float shadow = max(smoothstep(-0.2, 0.03, Dist(ms.r, us * _Grid.xy, ms.g)), smoothstep(0.0, 0.3, ms.b)) * 0.3;
                if (a <= 0) return float4(0, 0, 0, shadow * _Alpha);

                // normal lisa da altura (diferença central de 0,03 casa)
                const float st = 0.03;   // maior que um texel da máscara (1/48 casa): sem degraus do bilinear
                float2 d = st / _Grid.xy;
                float hx = (Height(uv + float2(d.x, 0)) - Height(uv - float2(d.x, 0))) * 0.5;
                float hy = (Height(uv + float2(0, d.y)) - Height(uv - float2(0, d.y))) * 0.5;
                float3 nBody = normalize(float3(-hx / st * _NormalStrength, -hy / st * _NormalStrength, 1));
                // escorrido por cima: normal só da inflação dele (o relevo do corpo embaixo não atravessa), com filete curto
                float dx2 = (DripHeight(uv + float2(d.x, 0)) - DripHeight(uv - float2(d.x, 0))) * 0.5;
                float dy2 = (DripHeight(uv + float2(0, d.y)) - DripHeight(uv - float2(0, d.y))) * 0.5;
                float3 nDrip = normalize(float3(-dx2 / st * _NormalStrength, -dy2 / st * _NormalStrength, 1));
                float3 n = normalize(lerp(nBody, nDrip, smoothstep(0.0, 0.12, m.b) * smoothstep(0.08, 0.32, dist)));   // na raiz manda o rolo da borda

                // matcap: âmbar na beirada, dourado no meio, creme de frente, brilho branco em cima/esquerda
                float3 col = ToGamma(tex2D(_Matcap, n.xy * 0.5 + 0.5).rgb);

                // oclusão âmbar: vales das ondas e sombra que cada escorrido faz na cera embaixo dele
                float inner = smoothstep(0.05, 0.75, dist);
                float trough = (1 - smoothstep(0.12, 0.5, Waves(g))) * inner;   // vale das ondas também tinge o escorrido (mesmo tom do corpo)
                col = lerp(col, col * kAO, trough * 0.45 * _Shade);
                float bUp = tex2D(_MainTex, uv + float2(-0.03, 0.05) / _Grid.xy).b;
                col = lerp(col, col * kAO, saturate((bUp - m.b) * 3) * (1 - aDrip) * 0.7);
                float x = saturate(dist / max(_EdgeThickness * 1.6, 0.05));

                // casa do tabuleiro (y para baixo) e rachadura dela
                int cx = (int)floor(g.x) - 1, cyUp = (int)floor(g.y) - 1;
                int row = (int)_Grid.z - 1 - cyUp;
                if (cx >= 0 && cyUp >= 0 && cx < (int)_Grid.w && cyUp < (int)_Grid.z)
                {
                    int idx = cx + row * 8;
                    float2 l = frac(g) - 0.5;
                    float crack = _CrackA[idx];
                    if (crack > 0)
                    {
                        // v10: cada casa tem a sua rachadura — ângulo livre, tamanho, esticada, espessura e às vezes um
                        // segundo galho (a mesma arte girada e menor), então nunca é a mesma estrela carimbada
                        float k = frac(sin(idx * 12.9898) * 43758.5453);
                        float k2 = frac(k * 13.17), k3 = frac(k * 5.71), k4 = frac(k * 3.33), k5 = frac(k * 9.91);
                        float ang = k * 6.2832, ca = cos(ang), sa = sin(ang);
                        float2 r = float2(l.x * ca - l.y * sa, l.x * sa + l.y * ca);
                        if (k5 > 0.5) r.x = -r.x;
                        r.x *= lerp(0.75, 1.3, k2);
                        float csc = _CrackScale * lerp(0.7, 1.1, k3);
                        float2 cu = r / csc + 0.5;
                        float2 r2 = float2(l.x * cos(ang + 2.3) - l.y * sin(ang + 2.3), l.x * sin(ang + 2.3) + l.y * cos(ang + 2.3));
                        float2 cu2 = (r2 - float2(0.12, -0.06)) / (csc * 0.6) + 0.5;
                        float useB = step(0.45, k4);
                        float thr = lerp(0.05, 0.45, k2 * k3);                  // espessura: corta a arte mais ou menos
                        // amostra a rachadura (união das duas) num ponto deslocado
                        #define CRK(o) max(saturate((tex2D(_Crack, saturate(cu + (o))).a * step(0, cu.x + (o).x) * step(cu.x + (o).x, 1) * step(0, cu.y + (o).y) * step(cu.y + (o).y, 1) - thr) / (1 - thr)), useB * saturate((tex2D(_Crack, saturate(cu2 + (o) * 1.6)).a * step(0, cu2.x) * step(cu2.x, 1) * step(0, cu2.y) * step(cu2.y, 1) - thr) / (1 - thr)))
                        float ca0 = CRK(float2(0, 0));
                        float caLit = CRK(float2(0.02, -0.026));                 // lábio do lado da luz
                        float caSh = CRK(float2(-0.02, 0.026));                  // lábio do lado da sombra
                        float reveal = saturate((crack * 0.75 - length(l)) * 14);
                        // lábios levantados: um lado acende, o outro escurece (chanfro), só em volta da fenda
                        float lipL = saturate(caLit - ca0), lipS = saturate(caSh - ca0);
                        col = lerp(col, kTop * 1.06, lipS * 0.7 * reveal * _CrackDepth);
                        col = lerp(col, kDeep * 0.8, lipL * 0.75 * reveal * _CrackDepth);
                        // fenda funda: borda âmbar escura, miolo quase marrom com um fio da camada de baixo
                        float core = smoothstep(0.35, 0.9, ca0);
                        float3 gap = lerp(kDeep * 0.75, float3(0.32, 0.17, 0.07), core * lerp(0.6, 1.0, _CrackDepth));
                        col = lerp(col, gap, ca0 * reveal);
                    }
                    col += _Flash[idx] * 0.4 * saturate(1 - length(l) * 1.4);
                }

                col = ToOut(saturate(col));
                float alpha = a * _Alpha;
                float total = alpha + shadow * (1 - a) * _Alpha;
                return _Straight > 0.5 ? float4(col * alpha / max(total, 1e-4), total) : float4(col * alpha, total);
            }
            ENDCG
        }
    }
}
