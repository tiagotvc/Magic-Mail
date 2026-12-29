// Efeitos da ativação da light ball (kit Resources/Boosters/ColorBombVfx, ver LightBallLaserV2.cs): textura colorida
// com alfa reto, somando luz. "_Solid" diz quanto o efeito também cobre o que está atrás (0 = só soma, 1 = cobre como
// transparência comum): com um pouco de cobertura o dourado continua dourado em cima do tabuleiro claro, em vez de
// estourar para o branco. A cor e o alfa dos vértices (ou do SpriteRenderer) multiplicam a textura.
Shader "RoyalAves/ColorBombVfx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Textura", 2D) = "white" {}
        _Gain ("Brilho", Float) = 1
        _Solid ("Cobertura (0 = so soma luz)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off ZWrite Off Lighting Off Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Gain, _Solid;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                float a = tex.a * i.color.a;
                return fixed4(tex.rgb * i.color.rgb * (a * _Gain), a * _Solid);
            }
            ENDCG
        }
    }
}
