// Letra acesa da runa (ver RuneVisuals.cs): energia correndo dentro do sulco. A textura traz no alfa o recorte da letra
// e no vermelho a "fundura" (0 na borda do sulco, 1 no miolo): a borda fica na cor da magia e o miolo esquenta até quase
// branco. Uma parte da luz é somada por cima (emissivo), então a letra parece acesa e não pintada.
Shader "RoyalAves/RuneGlow"
{
    Properties
    {
        _MainTex ("Letra (A recorte, R fundura)", 2D) = "white" {}
        _Color ("Cor da magia (borda)", Color) = (0.62, 0.24, 1, 1)
        _Hot ("Cor do miolo", Color) = (1, 0.86, 1, 1)
        _Glow ("x força, y clarão, z tempo, w fase", Vector) = (1, 0, 0, 0)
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
            sampler2D _MainTex;
            fixed4 _Color, _Hot;
            float4 _Glow;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 m = tex2D(_MainTex, i.uv);
                float depth = m.r, mask = m.a;
                float t = _Glow.z, phase = _Glow.w * 6.2832;
                // ondas de energia subindo pelo sulco, com um veio cruzado para não ficar listrado
                float flow = sin(i.uv.y * 21.0 - t * 3.0 + phase + sin(i.uv.x * 16.0 + t * 1.3) * 1.6) * 0.5 + 0.5;
                float vein = sin((i.uv.x - i.uv.y) * 29.0 + t * 2.1 + phase) * 0.5 + 0.5;
                float energy = 0.62 + 0.38 * flow * (0.55 + 0.45 * vein);
                float heat = saturate(depth * depth * (0.40 + 0.60 * _Glow.x) * energy + _Glow.y * 0.75);
                // borda do sulco mais funda (roxo escuro), miolo aceso
                float3 colour = lerp(_Color.rgb * 0.50, _Color.rgb, smoothstep(0.0, 0.55, depth));
                colour = lerp(colour, _Hot.rgb, heat);
                float a = mask * saturate(0.86 + 0.14 * _Glow.x + _Glow.y);
                float emit = mask * (0.16 * _Glow.x * energy + 0.20 * depth * _Glow.x * energy + _Glow.y * 0.45);
                return fixed4(colour * (a + emit), a);
            }
            ENDCG
        }
    }
}
