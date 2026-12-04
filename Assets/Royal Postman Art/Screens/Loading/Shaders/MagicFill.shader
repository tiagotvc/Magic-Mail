// Preenchimento mágico da barra de carregamento. Desenha a arte do Fill até o progresso (a ponta direita autorada
// acompanha a frente, então o canto continua redondo) e acende magia por dentro: névoa que escorre, reflexo que passa,
// estrelinhas piscando e um clarão na frente. O tempo vem do script (_Anim), para a prévia no editor ser igual ao jogo.
Shader "Royal Aves/UI Magic Fill"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Progress ("Progresso", Range(0,1)) = 0.6
        _Anim ("Tempo", Float) = 1
        _Aspect ("Largura / altura", Float) = 8.6
        _Cap ("Ponta (fração da largura)", Range(0.01,0.2)) = 0.075
        _MistColor ("Névoa", Color) = (1.0, 0.55, 1.0, 1)
        _MistColor2 ("Névoa azulada", Color) = (0.42, 0.30, 1.0, 1)
        _GoldColor ("Brilho dourado", Color) = (1.0, 0.82, 0.38, 1)
        _Magic ("Intensidade", Range(0,2)) = 1

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Color, _MistColor, _MistColor2, _GoldColor;
            float _Progress, _Anim, _Aspect, _Cap, _Magic;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p) { return noise(p) * 0.55 + noise(p * 2.07 + 7.3) * 0.30 + noise(p * 4.11 + 3.1) * 0.15; }

            // Estrelinhas de quatro pontas numa grade: cada célula tem uma, com lugar, tamanho e piscada próprios.
            float stars(float2 p, float seed)
            {
                float2 cell = floor(p), f = frac(p) - 0.5;
                float r = hash(cell + seed);
                f -= (float2(hash(cell + seed + 3.1), hash(cell + seed + 9.7)) - 0.5) * 0.5;
                float blink = pow(saturate(sin(_Anim * (1.6 + r * 2.4) + r * 40.0)), 6.0);
                float size = 0.16 + 0.2 * hash(cell + seed + 5.5);
                float2 a = abs(f) / size;
                float ray = max(exp(-a.y * 16.0) * saturate(1.0 - a.x), exp(-a.x * 16.0) * saturate(1.0 - a.y));
                float core = exp(-dot(a, a) * 14.0);
                return saturate(ray + core) * blink * step(0.45, r);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.uv;
                float front = saturate(_Progress);
                if (front <= 0.001 || uv.x > front) return 0;

                // A ponta direita da arte anda junto com a frente.
                float cap = min(_Cap, front * 0.5);
                float left = front - cap;
                float sx = uv.x > left ? 1.0 - (front - uv.x) : uv.x;
                fixed4 art = tex2D(_MainTex, float2(sx, uv.y));

                // Só o miolo do preenchimento recebe magia; o contorno escuro da arte fica limpo.
                float2 pos = float2(uv.x * _Aspect, uv.y);
                float edge = min(min(uv.x * _Aspect, (front - uv.x) * _Aspect), min(uv.y, 1.0 - uv.y));
                float inside = smoothstep(0.07, 0.24, edge);

                float2 flow = float2(pos.x * 1.35 - _Anim * 0.85, pos.y * 2.2);
                float2 warp = float2(fbm(flow * 0.8 + _Anim * 0.17), fbm(flow * 0.8 + 11.0 - _Anim * 0.21)) - 0.5;
                float mist = fbm(flow + warp * 2.6);
                float deep = fbm(flow * 0.65 + float2(_Anim * 0.30, 4.0) - warp);
                float wisp = pow(saturate(1.0 - abs(mist - 0.52) * 7.5), 3.0);      // fios de luz na névoa

                float3 col = art.rgb;
                col = lerp(col, _MistColor2.rgb, smoothstep(0.48, 0.78, deep) * 0.55 * inside * _Magic);
                col += _MistColor.rgb * smoothstep(0.50, 0.82, mist) * 0.34 * inside * _Magic;
                col += float3(1.0, 0.78, 1.0) * wisp * 0.27 * inside * _Magic;

                // reflexo inclinado que atravessa a barra de tempos em tempos
                float sweep = frac(_Anim * 0.42) * (_Aspect + 5.0) - 2.0;
                float d = pos.x - sweep - (uv.y - 0.5) * 0.7;
                col += float3(1.0, 0.86, 1.0) * (exp(-d * d * 16.0) * 0.40 + exp(-d * d * 160.0) * 0.25) * inside * _Magic;

                float2 g = float2(pos.x - _Anim * 0.34, pos.y) * 3.1;
                float s1 = stars(g, 0.0);
                float s2 = stars(g * 1.73 + 0.4, 21.0);
                col += (lerp(_GoldColor.rgb, 1.0, s1) * s1 + float3(1.0, 0.75, 1.0) * s2 * 0.8) * inside * _Magic;

                // clarão na frente, com um pouco de dourado
                float ahead = (front - uv.x) * _Aspect;
                float pulse = 0.85 + 0.15 * sin(_Anim * 7.0);
                col += (float3(1.0, 0.72, 1.0) * exp(-ahead * 3.2) * 0.62 + _GoldColor.rgb * exp(-ahead * 9.0) * 0.5) * pulse * smoothstep(0.02, 0.16, min(uv.y, 1.0 - uv.y)) * _Magic;

                return fixed4(saturate(col), art.a) * IN.color;
            }
        ENDCG
        }
    }
}
