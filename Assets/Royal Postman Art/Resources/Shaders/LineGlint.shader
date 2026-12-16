// Brilho que atravessa o metal dourado do line cleaner de tempos em tempos (uma faixa inclinada de luz).
// Usado só na camada dos anéis; fora da passagem o desenho fica igual à textura.
Shader "RoyalAves/LineGlint"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
  _Period("Intervalo (s)", Float) = 4
  _Sweep("Duração da passagem (s)", Float) = 0.7
  _Strength("Força", Range(0,1)) = 0.75
  _T("Tempo fixo (menor que zero = relógio do jogo)", Float) = -1
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off Lighting Off
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Period, _Sweep, _Strength, _T;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   fixed4 frag(v2f i):SV_Target
   {
    fixed4 c = tex2D(_MainTex, i.uv) * i.color;
    float t = _T < 0 ? _Time.y : _T;
    float phase = frac(t / max(_Period, 0.1) + 0.5) * _Period / max(_Sweep, 0.05);   // passa no meio de cada intervalo
    if (phase < 1.0)
    {
     float along = i.uv.x*0.8 + (1.0 - i.uv.y)*0.6;
     float d = (along - lerp(-0.2, 1.6, phase)) / 0.07;
     float e = (along - lerp(-0.2, 1.6, phase) + 0.17) / 0.025;
     float band = exp(-d*d) + 0.6*exp(-e*e);
     c.rgb = lerp(c.rgb, fixed3(1.0, 0.99, 0.86), saturate(band * _Strength));
    }
    return c;
   }
   ENDCG
  }
 }
}
