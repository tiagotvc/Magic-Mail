// Variante do CosmicArc com mistura por alfa (não aditiva): a cor do raio cobre o que está atrás em vez de somar.
// Para os raios azuis dentro do vidro vermelho do line cleaner, onde a soma viraria branco/rosa.
Shader "RoyalAves/CosmicArcAlpha"
{
    Properties
    {
        _MainTex ("Perfil da largura (alfa)", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * i.color.a;
                // o miolo clareia um pouco para o branco, sem somar com o fundo
                return fixed4(lerp(i.color.rgb, fixed3(1, 1, 1), 0.35 * a * a), a);
            }
            ENDCG
        }
    }
}
