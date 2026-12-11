// Aura do Rompe Tormenta (ver PowerUpVfxPlayerStormAxe.cs): labaredas de energia azul subindo em volta do machado, no mesmo
// desenho da aura da poção de cores (PotionAura), mas numa cor só: azul profundo por fora, ciano nas línguas, miolo quase branco.
// As chamas sobem no +y do quadro; quem quer que elas corram para trás no voo gira o quadro.
// Um véu de cor translúcido com luz somada por cima. Usado num SpriteRenderer com um sprite quadrado qualquer.
Shader "RoyalAves/StormAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _T ("Tempo", Float) = 0
        _Power ("Força", Float) = 1
        _Deep ("Azul de fora", Color) = (0.06, 0.24, 1, 1)
        _Mid ("Azul das línguas", Color) = (0.12, 0.62, 1, 1)
        _Hot ("Miolo", Color) = (0.70, 0.95, 1, 1)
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
            float4 _Deep, _Mid, _Hot;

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

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                // o machado fica um pouco abaixo do meio do quadro: sobra espaço em cima para as línguas
                float2 q = p - float2(0.0, -0.16);
                float up = saturate(q.y * 0.8 + 0.35);
                // forma de chama: redonda embaixo e afinando para cima
                float rr = length(float2(q.x * (1.12 + 0.60 * max(q.y, 0)), q.y * (q.y > 0 ? 0.88 : 1.30)));
                // labaredas: ruído esticado na vertical que sobe depressa; quanto mais alto, mais recortado
                float tongues = fbm(float2(p.x * 5.2 + sin(p.y * 3.0 - _T * 2.6) * 0.40, p.y * 1.9 - _T * 3.4));
                float fine = fbm(float2(p.x * 9.0 + 3.0, p.y * 3.2 - _T * 5.0));
                float edge = rr * 1.16 + (tongues - 0.5) * (0.26 + 0.62 * up) + (fine - 0.5) * 0.24;
                float body = smoothstep(1.0, 0.84, edge);
                float core = smoothstep(0.95, 0.50, edge);
                // a chama falha: buracos que sobem rasgam as pontas
                float gap = fbm(float2(p.x * 6.5 - 2.0, p.y * 2.6 - _T * 4.2));
                // falhas grandes que andam devagar (a aura some em pedaços inteiros) e rasgos miúdos por cima
                float patch = fbm(float2(p.x * 2.4 + _T * 0.7, p.y * 1.5 - _T * 1.9));
                float torn = smoothstep(0.40, 0.60, gap + core * 0.14 - up * 0.12) * smoothstep(0.30, 0.52, patch + core * 0.10);
                body *= torn;
                core *= lerp(1.0, torn, 0.85);
                float lick = body * smoothstep(0.45, 0.80, tongues) * (0.35 + 0.65 * up);
                float3 col = lerp(_Deep.rgb, _Mid.rgb, saturate(core * 0.8 + lick));
                float border = smoothstep(1.0, 0.88, max(abs(p.x), abs(p.y)));
                // véu de cor translúcido...
                float a = saturate(body * (0.34 + 0.30 * core) * _Power) * border;
                // ...e luz somada por cima: línguas acesas, miolo quase branco e um brilho redondo em volta
                float halo = smoothstep(1.05, 0.40, length(q));
                float inner = smoothstep(0.62, 0.10, rr);
                float3 light = col * (0.40 * core + 0.80 * lick) + _Hot.rgb * (inner * inner * 0.28 + halo * halo * 0.10);
                return fixed4((col * a + light * _Power * border) * i.color.a, a * i.color.a);
            }
            ENDCG
        }
    }
}
