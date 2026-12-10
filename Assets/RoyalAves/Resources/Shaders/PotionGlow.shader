// Luz dos efeitos da poção de cores (ver ColorPotion.cs): textura clara pintada na cor _Color, com o miolo aceso.
// _Dst escolhe a mistura: 10 = cor por cima (não estoura sobre o tabuleiro claro), 1 = soma luz (halo emissivo).
Shader "RoyalAves/PotionGlow"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Color ("Cor (dada por desenho, pelo ColorPotion)", Color) = (1, 1, 1, 1)
        _Dst ("Mistura (10 por cima, 1 soma)", Float) = 10
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Blend One [_Dst]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * _Color.a;
                // cor já multiplicada pelo alfa, mais um tanto de luz no miolo (emissivo)
                float3 rgb = _Color.rgb * a * (1.0 + 0.9 * a);
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}
