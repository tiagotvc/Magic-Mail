// Líquido mágico da poção (color potion; ver ColorPotion.cs). O tempo (_T) quem dá é o componente. Tudo procedural: faixas de cor que escorrem torcidas, fios de luz,
// bolhas subindo e faíscas. A textura só diz ONDE há líquido:
//   R = interior do frasco (vidro encolhido pela parede)   G = espessura (0 na beirada, 1 no miolo)
//   B = máscara do líquido (a superfície ondula)            A = a mesma máscara borrada (para o menisco)
Shader "RoyalAves/PotionLiquid"
{
    Properties
    {
        _MainTex ("Máscara", 2D) = "white" {}
        _T ("Tempo", Float) = 0
        _Body ("Corpo: centro (uv) e raio", Vector) = (0.4976, 0.386, 0.395, 0)
        _Glow ("Força do brilho", Float) = 1
        _BT ("Tempo das bolhas", Float) = 0
        _Boil ("Fervura (0 parado, 1 prestes a estourar)", Range(0, 1)) = 0
        _Sweep ("Brilho passando no vidro (posição na diagonal; fora de 0..1,4 = apagado)", Float) = 10
        _Hot ("Superaquecida (0 normal, 1 brasa vermelha)", Range(0, 1)) = 0
        _Duo ("Duas cores (0 normal, 1 o líquido nas cores do parceiro)", Range(0, 1)) = 0
        _DuoA ("Cor A do parceiro", Color) = (1, 0.2, 0.2, 1)
        _DuoB ("Cor B do parceiro", Color) = (1, 0.8, 0.1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _T, _Glow, _BT, _Boil, _Sweep, _Hot, _Duo;
            float4 _DuoA, _DuoB;
            float4 _Body;

            fixed4 _RendererColor;      // a cor do SpriteRenderer chega por aqui, não pelos vértices
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _RendererColor; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 hash2(float2 p) { return float2(hash(p), hash(p + 17.13)); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0;
                for (int i = 0; i < 4; i++) { s += a * noise(p); p = p * 2.03 + 11.7; a *= 0.5; }
                return s / 0.9375;
            }

            static const float3 pal[6] = {
                float3(1.00, 0.14, 0.20), float3(1.00, 0.74, 0.04), float3(0.16, 0.92, 0.14),
                float3(0.04, 0.88, 1.00), float3(0.22, 0.34, 1.00), float3(0.96, 0.20, 0.94) };

            float3 rainbow(float h)
            {
                h = h - 6 * floor(h / 6);
                int k = (int)floor(h); float f = h - k;
                int k1 = k + 1; if (k1 > 5) k1 = 0;
                return lerp(pal[k], pal[k1], smoothstep(0.30, 0.70, f));
            }

            // bolhas subindo: cada coluna tem a sua velocidade
            float bubbles(float2 uv, float scale, float t, float seed)
            {
                float2 g = uv * scale;
                float col = floor(g.x);
                float speed = 0.55 + 0.75 * hash(float2(col, seed));
                g.y -= t * speed;
                float2 cell = float2(col, floor(g.y));
                float h = hash(cell + seed);
                if (h < 0.66) return 0;
                float2 f = frac(g) - 0.5;
                float2 off = (hash2(cell + seed * 3.1) - 0.5) * 0.36;
                off.x += 0.07 * sin(t * 3.0 + h * 40.0);
                float rad = 0.14 + 0.19 * hash(cell + 7.7);
                float2 d = f - off; float dist = length(d);
                float body = smoothstep(rad, rad - 0.035, dist);
                float ring = body * (0.30 + 0.70 * smoothstep(rad - 0.09, rad, dist));
                float2 hd = d - float2(-0.38, 0.38) * rad;
                float spec = exp(-dot(hd, hd) / (rad * rad * 0.07));
                return ring * 0.75 + spec * body;
            }

            float sparkles(float2 uv, float t)
            {
                float2 g = uv * 23.0; float2 cell = floor(g); float h = hash(cell + 3.3);
                if (h < 0.80) return 0;
                float2 d = frac(g) - 0.5 - (hash2(cell) - 0.5) * 0.5;
                float tw = pow(0.5 + 0.5 * sin(t * 3.5 + h * 90.0), 5.0);
                float2 a = abs(d);
                float star = exp(-(a.x * 9.0 + a.y * 80.0)) + exp(-(a.x * 80.0 + a.y * 9.0)) + exp(-dot(d, d) * 500.0);
                return star * tw;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _T;
                float2 uv = i.uv;
                // superfície ondulando (só a máscara do líquido se mexe; a parede do frasco fica parada)
                float wave = 0.0050 * sin(uv.x * 21.0 + t * 2.3) + 0.0035 * sin(uv.x * 37.0 - t * 3.4);
                float2 suv = uv + float2(0, wave);
                float4 m = tex2D(_MainTex, uv);
                float liquid = tex2D(_MainTex, suv).b;
                float soft = tex2D(_MainTex, suv).a;
                float alpha = m.r * liquid;
                float thick = m.g;

                // o corpo é uma bola: o miolo aparece ampliado, como por uma lente
                float2 p = (uv - _Body.xy) / _Body.z;
                float z = sqrt(saturate(1 - dot(p, p) * 0.9));
                float2 q = p * (1.0 - 0.26 * z);

                // líquido grosso: o campo é torcido duas vezes por ele mesmo
                float2 w1 = float2(fbm(q * 1.5 + float2(0.0, -t * 0.11)), fbm(q * 1.5 + float2(5.2, 1.3 + t * 0.09)));
                float2 qa = q * 2.1 + 2.4 * w1;
                float2 w2 = float2(fbm(qa + float2(1.7, 9.2) + t * 0.07), fbm(qa + float2(8.3, 2.8) - t * 0.06));

                // faixas de cor na diagonal (vermelho em cima à esquerda, magenta embaixo à direita)
                float s = dot(q, float2(0.57, -0.82)) * 4.1 + (w2.x - 0.5) * 1.5 + (w1.y - 0.5) * 0.6 + 2.75 + t * 0.06;
                float3 col = rainbow(s);

                // fios de luz que escorrem com o líquido
                float r1 = 1 - abs(2 * fbm(q * 2.6 + 3.2 * w2 + float2(0, -t * 0.14)) - 1);
                float r2 = 1 - abs(2 * fbm(q * 4.4 + 2.2 * w2.yx + float2(t * 0.10, -t * 0.19)) - 1);
                float wisps = pow(r1, 5.0) * 0.38 + pow(r2, 9.0) * 0.10;
                float veil = smoothstep(0.35, 0.95, w2.y) * 0.22;

                // volume e emissão: miolo aceso, beirada mais funda e saturada
                col *= 0.74 + 0.30 * z;
                col *= lerp(0.55, 1.0, smoothstep(0.0, 0.55, thick));
                col += col * col * 0.12 * _Glow;
                col += veil * lerp(col, float3(1, 1, 1), 0.35);
                col += wisps * lerp(col, float3(1, 1, 1), 0.40) * _Glow;
                // luz que atravessa o fundo do frasco (embaixo, à direita)
                col += col * smoothstep(0.45, 1.0, dot(p, p)) * smoothstep(-0.2, 0.9, p.x * 0.6 - p.y * 0.8) * 0.30;

                // bolhas: mais perto da superfície
                float rise = lerp(0.45, 1.0, smoothstep(-0.9, 0.5, p.y));
                float b = bubbles(uv, 9.0, _BT * 1.0, 1.0) + bubbles(uv + 0.31, 15.0, _BT * 1.5, 5.0) * 0.9 + bubbles(uv + 0.67, 25.0, _BT * 2.0, 9.0) * 0.7;
                col += b * lerp(rise, 1.0, _Boil) * (0.85 + 0.55 * _Boil);
                col += sparkles(uv + w1 * 0.02, t) * 0.9;

                // menisco: fio claro só na superfície de cima
                float dy = 0.008;
                float up = tex2D(_MainTex, suv - float2(0, dy)).a - tex2D(_MainTex, suv + float2(0, dy)).a;
                float surf = exp(-pow((soft - 0.66) / 0.17, 2.0)) * saturate(up * 5.0);
                col += surf * 0.55;

                // fervendo: a cor satura e acende
                float lum = dot(col, float3(0.30, 0.59, 0.11));
                col = lerp(float3(lum, lum, lum), col, 1.0 + 0.7 * _Boil) * (1.0 + 0.30 * _Boil);

                // superaquecida (junção de duas poções): o líquido vira brasa, do vermelho fundo ao amarelo quase branco
                float heat = saturate(lum * 0.42 + wisps * 1.2 + b * 0.5 + 0.06 * sin(t * 11.0 + q.y * 7.0));
                float3 ember = lerp(float3(0.62, 0.0, 0.02), float3(1.0, 0.07, 0.03), smoothstep(0.05, 0.38, heat));
                ember = lerp(ember, float3(1.0, 0.42, 0.04), smoothstep(0.42, 0.72, heat));
                ember = lerp(ember, float3(1.0, 0.92, 0.55), smoothstep(0.80, 1.0, heat));
                col = lerp(col, ember * (1.0 + 0.15 * _Hot), _Hot);

                // combinação com outro power-up: o líquido fica nas duas cores dele, em faixas torcidas, com os fios e as bolhas claros por cima
                float mixAB = smoothstep(0.30, 0.70, 0.5 + 0.5 * sin(s * 2.1 + t * 2.0));
                float3 duo = lerp(_DuoA.rgb, _DuoB.rgb, mixAB) * (0.62 + 0.55 * z) * lerp(0.6, 1.0, smoothstep(0.0, 0.55, thick));
                duo += (wisps * 1.3 + veil) * lerp(duo, float3(1, 1, 1), 0.5) + b * (0.9 + 0.5 * _Boil) + surf * 0.5;
                col = lerp(col, duo * (1.0 + 0.25 * _Boil), _Duo);

                // brilho que passa no vidro (uma faixa larga e um fio atrás dela), em todo o interior do frasco
                float along = dot(uv, float2(0.8, 0.6));
                float band = saturate(exp(-pow((along - _Sweep) / 0.07, 2.0)) + 0.6 * exp(-pow((along - _Sweep + 0.17) / 0.028, 2.0)));
                col = lerp(lerp(float3(1, 1, 1), col, alpha), float3(1, 1, 1), band * 0.72);
                alpha = max(alpha, band * 0.60 * m.r);

                return fixed4(saturate(col), alpha * i.color.a);
            }
            ENDCG
        }
    }
}
