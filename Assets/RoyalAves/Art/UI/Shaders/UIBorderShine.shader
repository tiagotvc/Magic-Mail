// Brilho de luz passando por uma moldura de UI. O sprite é o desenho da moldura (só ela tem alpha) e o shader
// acende uma banda diagonal suave que anda pela imagem, somando luz (aditivo) em vez de pintar de branco.
// A posição da banda vem em espaço local do RectTransform (_Rect = xMin, yMin, largura, altura), não da UV,
// para funcionar também com sprite em atlas. Quem anima é RoyalAves.Effects.BorderShine.
Shader "Royal Magic/UI/Border Shine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Cor da luz", Color) = (1, 0.96, 0.86, 1)
        _Intensity ("Intensidade", Range(0, 3)) = 0.9
        _Pos ("Posição da banda (0..1)", Float) = -9
        _Width ("Largura da banda (fração da largura)", Range(0.01, 1)) = 0.22
        _Tilt ("Inclinação (deslocamento em x por altura)", Float) = 0.32
        _Rect ("Rect local (xMin, yMin, w, h)", Vector) = (0, 0, 1, 1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float2 local : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _Intensity;
            float _Pos;
            float _Width;
            float _Tilt;
            float4 _Rect;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.local = (v.vertex.xy - _Rect.xy) / max(_Rect.zw, 0.0001);
                OUT.color = v.color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half mask = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd).a * IN.color.a;

                // Coordenada diagonal: x local deslocado pela altura para inclinar a banda.
                float d = IN.local.x + (IN.local.y - 0.5) * _Tilt;
                float center = lerp(-_Width, 1.0 + _Width, _Pos);
                float x = (d - center) / max(_Width, 0.001);

                // Halo largo e núcleo fino, como um reflexo de luz deslizando sobre metal.
                float halo = exp(-x * x * 3.0);
                float core = exp(-x * x * 28.0);
                float glow = (halo * 0.45 + core * 0.75) * _Intensity;

                fixed4 color;
                color.rgb = _Color.rgb * IN.color.rgb;
                color.a = saturate(glow) * mask * _Color.a;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
