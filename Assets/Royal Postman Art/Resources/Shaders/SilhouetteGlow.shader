// Brilho emissivo em volta da silhueta de um sprite (a bomba parada usa). Mesma ideia do ArrowRim da Flecha Postal, mas
// sem precisar de margem transparente na arte nem de Mesh Type = Full Rect: o brilho é desenhado numa CÓPIA do sprite
// aumentada por _Scale em volta do pivô, e o shader desfaz esse aumento na hora de ler a textura. Assim a luz tem para
// onde vazar. Junto da peça a luz é quase branca (_Core) e vai virando a cor do sprite renderer conforme se afasta.
// A cópia fica ATRÁS da peça; o que cai por dentro da silhueta é coberto por ela.
Shader "RoyalAves/SilhouetteGlow"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
  _Core("Cor junto da peça", Color) = (1,0.96,0.78,1)
  _Pivot("Pivô do sprite (UV)", Vector) = (0.5,0.5,0,0)
  _Scale("Aumento da cópia", Float) = 1.3
  _Radius("Alcance do brilho (UV)", Float) = 0.09
  _Intensity("Intensidade", Float) = 2
  _Falloff("Queda (maior = brilho mais colado)", Float) = 1.5
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off ZTest Always Lighting Off
  Blend One One
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   fixed4 _Core;
   float4 _Pivot;
   float _Scale;
   float _Radius;
   float _Intensity;
   float _Falloff;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   float Cover(float2 p)
   {
    float inside = step(0.0, p.x) * step(p.x, 1.0) * step(0.0, p.y) * step(p.y, 1.0);
    return tex2Dlod(_MainTex, float4(p, 0, 0)).a * inside;
   }
   half4 frag(v2f i):SV_Target
   {
    float2 uv = _Pivot.xy + (i.uv - _Pivot.xy) * _Scale;
    float sum = 0;
    float weight = 0;
    // 3 anéis de 12 amostras: quanto mais perto da silhueta, mais forte
    for (int k = 1; k <= 3; k++)
    {
     float r = _Radius * k / 3.0;
     float w = 1.0 / k;
     for (int d = 0; d < 12; d++)
     {
      float a = d * 0.5235988 + k * 0.2617994;
      sum += Cover(uv + float2(cos(a), sin(a)) * r) * w;
      weight += w;
     }
    }
    float near = saturate(sum / weight * 1.7);
    float glow = pow(near, _Falloff);
    float3 tint = lerp(i.color.rgb, _Core.rgb, glow * glow);
    return half4(tint * glow * _Intensity * i.color.a, 1);
   }
   ENDCG
  }
 }
}
