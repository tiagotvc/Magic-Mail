// Cobertura conectada (musgo e o que vier): várias casas vizinhas desenhadas como uma massa só.
// Cada casa é um quadrado do tamanho exato da casa. O contorno NÃO vem de textura: é calculado aqui a partir de
// quais das 8 vizinhas também estão cobertas, então casas coladas não têm borda entre elas, os cantos de fora
// são arredondados e os cantos de dentro fazem a curva certa. A textura do interior usa a posição no tabuleiro
// (não reinicia a cada casa) e repete espelhada, para não aparecer emenda.
//
// Dados por vértice (montados por ConnectedOverlay.cs):
//   TEXCOORD0.xy = posição no tabuleiro, em casas     TEXCOORD0.zw = posição dentro da casa (-0,5 a 0,5; y para cima)
//   TEXCOORD1.x  = vizinhas cobertas (N=1 L=2 S=4 O=8 NE=16 SE=32 SO=64 NO=128)
//   TEXCOORD1.y  = quanto da casa ainda existe (1 = inteira; cai até 0 enquanto ela some)
Shader "RoyalAves/ConnectedOverlay"
{
    Properties
    {
        _MainTex ("Textura do interior", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _CellsPerTile ("Casas por repetição da textura", Float) = 2
        _Inset ("Recuo da borda (em casas)", Range(0, 0.2)) = 0.03
        _Corner ("Raio do canto de fora (em casas)", Range(0.01, 0.5)) = 0.24
        _Wobble ("Ondulação da borda (em casas)", Range(0, 0.1)) = 0.025
        _WobbleScale ("Ondas por casa", Float) = 3
        _RimColor ("Cor da beirada (multiplica)", Color) = (0.62, 0.78, 0.5, 1)
        _RimWidth ("Largura da beirada (em casas)", Range(0, 0.4)) = 0.14
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                float2 data : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _RimColor;
            float _CellsPerTile, _Inset, _Corner, _Wobble, _WobbleScale, _RimWidth;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv0 = v.uv0;
                o.data = v.uv1.xy;
                return o;
            }

            // 1 se o bit está ligado na máscara de vizinhas.
            float bit(float mask, float value)
            {
                return step(0.5, fmod(floor(mask / value), 2.0));
            }

            // Distância até o vazio num canto da casa. a e b: distância até as duas bordas do canto;
            // openA/openB: 1 se daquele lado não há cobertura; diagonal: 1 se a diagonal está coberta.
            float cornerDistance(float a, float b, float openA, float openB, float diagonal)
            {
                const float far = 10.0;
                float da = lerp(far, a, openA);
                float db = lerp(far, b, openB);
                // Dois lados abertos: canto de fora arredondado.
                float rounded = _Corner - length(max(float2(_Corner - da, _Corner - db), 0.0));
                float d = lerp(min(da, db), rounded, openA * openB);
                // Dois lados cobertos e a diagonal vazia: canto de dentro, medido até a quina.
                float inner = lerp(length(float2(a, b)), far, saturate(openA + openB + diagonal));
                return min(d, inner);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 board = i.uv0.xy;
                float2 q = i.uv0.zw;
                float mask = floor(i.data.x + 0.5);

                float n = 1.0 - bit(mask, 1.0), e = 1.0 - bit(mask, 2.0);
                float s = 1.0 - bit(mask, 4.0), w = 1.0 - bit(mask, 8.0);
                float toN = 0.5 - q.y, toE = 0.5 - q.x, toS = 0.5 + q.y, toW = 0.5 + q.x;

                float d = cornerDistance(toN, toE, n, e, bit(mask, 16.0));
                d = min(d, cornerDistance(toS, toE, s, e, bit(mask, 32.0)));
                d = min(d, cornerDistance(toS, toW, s, w, bit(mask, 64.0)));
                d = min(d, cornerDistance(toN, toW, n, w, bit(mask, 128.0)));

                // Ondulação leve do contorno, presa ao tabuleiro: é a mesma dos dois lados de uma emenda.
                float2 p = board * _WobbleScale * 6.2831853;
                float wave = 0.5 + 0.25 * (sin(p.x + 1.7 * sin(p.y * 0.61)) + sin(p.y * 1.13 + 1.3 * sin(p.x * 0.47)));

                // Casa sumindo: o contorno recua e a casa apaga.
                float gone = 1.0 - saturate(i.data.y);
                float edge = d - _Inset - _Wobble * wave - gone * 0.3;
                float soft = max(fwidth(d), 0.0005);
                float coverage = smoothstep(-soft, soft, edge);

                // Textura contínua no tabuleiro, repetida espelhada.
                float2 uv = 1.0 - abs(frac(board / max(_CellsPerTile, 0.01) * 0.5) * 2.0 - 1.0);
                fixed4 color = tex2D(_MainTex, uv) * _Color;
                // Beirada um pouco mais escura, para a massa ter volume na borda.
                color.rgb *= lerp(_RimColor.rgb, fixed3(1, 1, 1), smoothstep(0.0, max(_RimWidth, 0.0001), edge));
                color.a *= coverage * (1.0 - gone * gone);
                return color;
            }
            ENDCG
        }
    }
}
