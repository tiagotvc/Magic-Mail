// Aura da poção de cores (ver ColorPotion.cs): labaredas mágicas subindo em volta do frasco (aura de energia), com as cores do
// arco-íris girando devagar. _Tint (a = quanto) puxa tudo para a cor da peça escolhida durante a carga.
// Um véu de cor translúcido com luz somada por cima (línguas acesas e brilho em volta do frasco). Usado num SpriteRenderer com um sprite quadrado qualquer.
Shader "RoyalAves/PotionAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _T ("Tempo", Float) = 0
        _Power ("Força", Float) = 0.6
        _Tint ("Cor da carga (a = quanto)", Color) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _T, _Power;
            float4 _Tint;

            fixed4 _RendererColor;      // a cor do SpriteRenderer chega por aqui, não pelos vértices
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _RendererColor; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0;
                for (int i = 0; i < 3; i++) { s += a * noise(p); p = p * 2.03 + 11.7; a *= 0.5; }
                return s / 0.875;
            }

            static const float3 pal[6] = {
                float3(1.00, 0.20, 0.26), float3(1.00, 0.74, 0.10), float3(0.24, 0.92, 0.22),
                float3(0.10, 0.88, 1.00), float3(0.30, 0.42, 1.00), float3(0.96, 0.28, 0.94) };

            float3 rainbow(float h)
            {
                h = h - 6 * floor(h / 6);
                int k = (int)floor(h); float f = h - k;
                int k1 = k + 1; if (k1 > 5) k1 = 0;
                return lerp(pal[k], pal[k1], smoothstep(0.0, 1.0, f));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                // o quadro é a casa do tabuleiro: a aura abraça o frasco e não sai dele. q: a partir do meio do corpo do frasco
                float2 q = p - float2(0.0, -0.144);
                float up = saturate(q.y * 0.8 + 0.35);
                // forma de chama: redonda embaixo e afinando para cima
                float rr = length(float2(q.x * (1.08 + 0.55 * max(q.y, 0)), q.y * (q.y > 0 ? 0.90 : 1.24)));
                // labaredas: ruído esticado na vertical que sobe depressa; quanto mais alto, mais recortado
                float tongues = fbm(float2(p.x * 5.2 + sin(p.y * 3.0 - _T * 2.0) * 0.40, p.y * 1.9 - _T * 2.6));
                float fine = fbm(float2(p.x * 9.0 + 3.0, p.y * 3.2 - _T * 3.8));
                float edge = rr * 1.13 + (tongues - 0.5) * (0.26 + 0.60 * up) + (fine - 0.5) * 0.24;
                float body = smoothstep(1.0, 0.84, edge);
                float core = smoothstep(0.95, 0.55, edge);
                // fogo de verdade falha: buracos que sobem rasgam a chama, mais nas pontas e por fora do que junto do frasco
                float gap = fbm(float2(p.x * 6.5 - 2.0, p.y * 2.6 - _T * 3.2));
                float torn = smoothstep(0.35, 0.57, gap + core * 0.22 - up * 0.10);
                body *= lerp(1.0, torn, 0.90);
                core *= lerp(1.0, torn, 0.55);
                float ang = atan2(q.y, q.x) / 6.2831853;
                float3 col = rainbow(ang * 6 + p.y * 1.6 - _T * 0.9 + tongues * 1.2);
                col = lerp(col, _Tint.rgb, _Tint.a);
                float border = smoothstep(1.0, 0.88, max(abs(p.x), abs(p.y)));
                // véu de cor translúcido...
                float a = saturate(body * (0.30 + 0.22 * core) * _Power) * border;
                // ...e luz somada por cima: as línguas acesas e um brilho redondo em volta do frasco
                float lick = body * smoothstep(0.45, 0.80, tongues) * (0.35 + 0.65 * up);
                float halo = smoothstep(1.05, 0.50, length(q));
                float3 light = col * (0.50 * core + 0.85 * lick) + lerp(col, float3(1, 1, 1), 0.55) * halo * halo * 0.30;
                return fixed4((col * a + light * _Power * border) * i.color.a, a * i.color.a);
            }
            ENDCG
        }
    }
}
