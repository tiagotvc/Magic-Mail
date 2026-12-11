// Mostrador do relógio da bomba enchendo de cor: um disco que aparece em fatia, a partir do meio-dia, no sentido
// horário, até _Fill (0 = nada, 1 = disco inteiro). Usado num SpriteRenderer com um sprite quadrado qualquer; a cor
// e a opacidade vêm da cor do SpriteRenderer. Sem luz de cena.
Shader "RoyalAves/ClockFill"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Fill ("Quanto já encheu", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Fill;

            fixed4 _RendererColor;      // a cor do SpriteRenderer chega por aqui, não pelos vértices
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _RendererColor; return o; }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float disc = saturate((1.0 - r) / max(fwidth(r), 1e-4));
                // ângulo a partir do meio-dia, no sentido horário, em voltas (0 a 1)
                float turn = frac(atan2(p.x, p.y) / 6.2831853 + 1.0);
                // borda da fatia macia, com a mesma largura em pixels perto e longe do centro
                float soft = max(fwidth(r), 1e-4) / max(r, 0.05) / 6.2831853;
                float full = step(0.999, _Fill);
                float lead = saturate((_Fill - turn) / soft + 0.5);
                float start = saturate(turn / soft + 0.5);
                float slice = lerp(lead * start, 1.0, full) * step(0.0005, _Fill);
                return fixed4(i.color.rgb, i.color.a * disc * slice);
            }
            ENDCG
        }
    }
}
