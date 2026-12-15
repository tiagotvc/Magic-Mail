// Raio do orbe cósmico (ver CosmicOrb.cs): faixa de luz somada (aditiva) pintada pela cor dos vértices, com o perfil
// da largura vindo do alfa da textura (cheio no meio, caindo para as bordas). Usado pelos LineRenderers dos arcos.
Shader "RoyalAves/CosmicArc"
{
    Properties
    {
        _MainTex ("Perfil da largura (alfa)", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off Blend One One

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
                // o miolo estoura para o branco: luz emissiva
                return fixed4(i.color.rgb * a * (1.0 + 0.9 * a), a);
            }
            ENDCG
        }
    }
}
