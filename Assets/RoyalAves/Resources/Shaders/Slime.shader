// Slime mágico: gel verde, brilhante e inflado, desenhado como uma massa só sobre as casas cobertas.
// A forma vem de uma máscara feita pelo SlimeOverlay (uma vez a cada mudança do tabuleiro):
//   G = "altura" do gel (0,25 na borda, 1 no miolo, reta com a distância até a borda). O contorno é cortado nela.
//   B = grupo do pedaço de slime (casas ligadas pelos lados), para a onda não passar para um pedaço separado.
// O volume aparece só na beirada exposta: a inclinação da altura vira a normal usada no brilho.
// Sem luz de cena (unlit) e sem nada fora do contorno.
// Ondas: quando uma casa é destruída, o SlimeOverlay solta uma onda (_Waves) que sai dali e atravessa o pedaço ligado.
// Ela empurra a leitura da máscara para fora e para dentro (o contorno, os reflexos e as bolhas balançam juntos) e
// clareia a crista / escurece o vale, como gel tremendo.
Shader "RoyalAves/Slime"
{
    Properties
    {
        _Mask ("Máscara (feita em tempo de jogo)", 2D) = "black" {}
        _BubbleTex ("Bolha (RGBA)", 2D) = "black" {}
        _Body ("Corpo", Color) = (0.15, 0.78, 0.05, 1)
        _Deep ("Miolo", Color) = (0.09, 0.68, 0.04, 1)
        _Edge ("Sombra da beirada", Color) = (0.03, 0.42, 0.02, 1)
        _Rim ("Luz atravessando a beirada", Color) = (0.50, 0.96, 0.16, 1)
        _Sheen ("Faixa clara", Color) = (0.56, 0.96, 0.36, 1)
        _Gloss ("Reflexo", Color) = (0.96, 1.0, 0.86, 1)
        _Grid ("Casas da máscara (x, y) e casa inicial (z, w)", Vector) = (1, 1, 0, 0)
        _BubbleStrength ("Força das bolhas", Range(0, 1)) = 0.9
        _Alpha ("Opacidade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Mask, _BubbleTex;
            float4 _Mask_TexelSize, _Grid;
            fixed4 _Body, _Deep, _Edge, _Rim, _Sheen, _Gloss;
            float _BubbleStrength, _Alpha;
            float4 _Waves[4];          // x, y = origem (em casas do tabuleiro); z = idade em segundos; w = força (0 = sem onda)
            float4 _WaveParams;        // x = velocidade (casas/s), y = comprimento (casas), z = empurrão (casas), w = brilho da crista

            float4 _WaveReach;         // por onda: um bit por grupo que ela alcança

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            // Uma bolha por casa da grade "q" (algumas casas ficam sem). Devolve cor pré-pronta e alfa.
            float4 bubble(float2 q, float scale, float seed, float chance)
            {
                float2 cell = floor(q * scale), f = frac(q * scale);
                float pick = hash(cell + seed);
                float2 centre = 0.3 + 0.4 * float2(hash(cell + seed + 11.2), hash(cell + seed + 31.7));
                float radius = lerp(0.10, 0.24, hash(cell + seed + 5.1));
                float2 uv = (f - centre) / (radius * 2.0) + 0.5;
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                float4 b = tex2D(_BubbleTex, saturate(uv));
                b.a *= inside * step(1.0 - chance, pick);
                return b;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                const float cut = 0.25;                                                  // nível da borda na máscara
                float2 t = _Mask_TexelSize.xy * 1.5;
                // ondas: um pacote curto de ondulações atrás de uma frente que anda para fora da casa destruída
                float2 q0 = i.uv * _Grid.xy + _Grid.zw;
                float2 push = 0; float lift = 0;
                float groupBit = exp2(floor(tex2D(_Mask, i.uv).b + 0.5));
                for (int k = 0; k < 4; k++)
                {
                    float4 wave = _Waves[k];
                    float2 d = q0 - wave.xy; float dist = length(d) + 1e-4;
                    float len = max(_WaveParams.y, 0.05);
                    float phase = dist - wave.z * _WaveParams.x;                         // negativo = a frente já passou
                    float packet = exp(-pow((phase + len) / (len * 2.3), 2.0));
                    float ripple = sin(phase * 6.2832 / len) * packet * wave.w * smoothstep(0.0, 0.7, dist) / (1.0 + dist * 0.05);
                    ripple *= step(0.5, fmod(floor(_WaveReach[k] / groupBit + 0.001), 2.0));
                    push += d / dist * ripple; lift += ripple;
                }
                float2 uv = i.uv + push * _WaveParams.z / max(_Grid.xy, 1.0);
                float g = tex2D(_Mask, uv).g;
                // contorno nítido em qualquer tamanho de tela
                float alpha = saturate((g - cut) / max(fwidth(g), 1e-4) + 0.5);
                clip(alpha - 0.004);

                float e = saturate((g - cut) / (1.0 - cut));                             // 0 na borda, 1 no miolo
                float2 grad = float2(tex2D(_Mask, uv + float2(t.x, 0)).g - tex2D(_Mask, uv - float2(t.x, 0)).g,
                                     tex2D(_Mask, uv + float2(0, t.y)).g - tex2D(_Mask, uv - float2(0, t.y)).g);
                float2 n = -normalize(grad + float2(1e-6, 1e-6));                        // para fora da massa
                float2 q = uv * _Grid.xy + _Grid.zw;                                     // posição em casas do tabuleiro

                // de onde vem a luz (cima, à esquerda) e o lado oposto
                float lit = saturate(dot(n, normalize(float2(-0.6, 0.8))));
                float away = saturate(dot(n, normalize(float2(0.65, -0.76))));
                float spot = noise(q * 1.35 + 3.7);                                     // quebra os reflexos em manchas largas
                float spot2 = noise(q * 2.3 + 17.3);

                // corpo vivo, miolo um pouco mais fundo
                float3 c = lerp(_Body.rgb, _Deep.rgb, smoothstep(0.5, 1.0, e) * 0.85);
                c *= 0.96 + 0.08 * noise(q * 0.8 + 9.1);
                // luz espalhada por dentro do gel: manchas claras e macias no miolo
                c += float3(0.09, 0.11, 0.03) * smoothstep(0.45, 0.85, noise(q * 1.7 + 40.3)) * smoothstep(0.45, 1.0, e);
                // onda passando: crista mais clara e brilhante, vale mais fundo
                c *= 1.0 + 0.22 * lift * _WaveParams.w;
                c = lerp(c, _Sheen.rgb, smoothstep(0.30, 0.85, lift) * 0.45 * _WaveParams.w * smoothstep(0.25, 0.7, e));
                // dobra de sombra logo depois da parede, do lado sem luz: é ela que faz o gel parecer inflado
                float fold = exp(-pow((e - 0.50) / 0.16, 2.0));
                c = lerp(c, _Edge.rgb, fold * 0.30 * (1.0 - smoothstep(0.1, 0.8, lit)));

                // luz atravessando a parede: faixa clara em toda a volta, mais forte do lado oposto à luz
                float rim = exp(-pow((e - 0.15) / 0.085, 2.0));
                c = lerp(c, _Rim.rgb, rim * (0.42 + 0.45 * smoothstep(0.1, 0.9, away) + 0.13 * lit));

                // reflexo largo e macio acompanhando a beirada do lado da luz
                float s = exp(-pow((e - 0.36) / 0.13, 2.0)) * smoothstep(0.20, 0.85, lit) * (0.45 + 0.55 * smoothstep(0.25, 0.60, spot));
                c = lerp(c, _Sheen.rgb, smoothstep(0.15, 0.60, s) * 0.65);
                c = lerp(c, _Gloss.rgb, smoothstep(0.52, 0.80, s) * 0.95);
                // fio de reflexo junto do contorno, do lado da luz
                float thread = exp(-pow((e - 0.11) / 0.045, 2.0)) * smoothstep(0.55, 1.0, lit) * smoothstep(0.35, 0.6, spot2);
                c = lerp(c, _Gloss.rgb, thread * 0.55);
                // brilhos curtos do lado oposto
                float glint = exp(-pow((e - 0.24) / 0.07, 2.0)) * smoothstep(0.55, 1.0, away) * smoothstep(0.60, 0.80, spot);
                c = lerp(c, float3(0.88, 1.0, 0.55), smoothstep(0.30, 0.75, glint) * 0.9);

                // contorno: fio escuro fino, para a massa não derreter no tabuleiro
                c = lerp(c, _Edge.rgb, (1.0 - smoothstep(0.0, 0.07, e)) * 0.65);

                // bolhas: pequenas, de dois tamanhos, espalhadas pelo miolo
                float calm = smoothstep(0.50, 0.78, e);
                float4 big = bubble(q + 0.37, 1.7, 3.0, 0.50);
                float4 tiny = bubble(q + 5.21, 3.6, 41.0, 0.30);
                c = lerp(c, big.rgb, big.a * calm * _BubbleStrength);
                c = lerp(c, tiny.rgb, tiny.a * calm * _BubbleStrength);

                return fixed4(saturate(c), alpha * _Alpha);
            }
            ENDCG
        }
    }
}
