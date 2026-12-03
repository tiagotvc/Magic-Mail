// Superfície mágica dos power-ups: uma cópia do sprite somada por cima dele, recortada pela silhueta, com quatro luzes:
//  - feixe: uma faixa inclinada que atravessa o desenho (_Phase anda de antes de 0 até depois de 1), com um fio fino atrás;
//  - iridescência: ondas de arco-íris correndo pelas partes claras (as facetas), como luz dentro de pedra lapidada;
//  - cintilação: estrelinhas de quatro pontas que acendem e apagam nas partes claras, cada uma no seu tempo;
//  - borda acesa: uma luz na cor do power-up por dentro do contorno, pulsando.
// Com _Flat = 1 vira um sprite somado comum (faíscas, poeira e névoa usam o mesmo material).
// _Clock é o relógio (segundos): vem do script, para funcionar também nas janelas de preview.
Shader "RoyalAves/JewelSheen"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
  _Rect("Área do sprite na textura (UV: x, y, largura, altura)", Vector) = (0,0,1,1)
  _Phase("Posição do feixe", Float) = -9
  _Width("Largura do feixe", Float) = 0.14
  _Slant("Inclinação do feixe", Float) = 0.6
  _Intensity("Intensidade do feixe", Float) = 1
  _Flat("Sprite inteiro (0 ou 1)", Float) = 0
  _Clock("Relógio", Float) = 0
  _Iris("Iridescência", Float) = 0
  _Glint("Cintilação", Float) = 0
  _Edge("Borda acesa", Float) = 0
  _EdgeColor("Cor da borda", Color) = (1,0.6,1,1)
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
   float4 _Rect;
   float _Phase;
   float _Width;
   float _Slant;
   float _Intensity;
   float _Flat;
   float _Clock;
   float _Iris;
   float _Glint;
   float _Edge;
   fixed4 _EdgeColor;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
   float Noise(float2 p)
   {
    float2 c = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = Hash(c);
    float b = Hash(c + float2(1, 0));
    float d = Hash(c + float2(0, 1));
    float e = Hash(c + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(d, e, f.x), f.y);
   }
   float3 Hue(float h) { return saturate(abs(frac(h + float3(0.0, 0.6666667, 0.3333333)) * 6.0 - 3.0) - 1.0); }
   float Alpha(float2 p) { return tex2Dlod(_MainTex, float4(p, 0, 0)).a; }
   half4 frag(v2f i):SV_Target
   {
    fixed4 tex = tex2D(_MainTex, i.uv);
    float2 n = (i.uv - _Rect.xy) / _Rect.zw;
    float lum = dot(tex.rgb, float3(0.299, 0.587, 0.114));

    // feixe
    float d = n.x + (n.y - 0.5) * _Slant - _Phase;
    float w = max(_Width, 0.001);
    float band = exp(-d * d / (w * w)) + 0.45 * exp(-(d + 2.3 * w) * (d + 2.3 * w) / (0.1 * w * w));
    float3 light = i.color.rgb * band * _Intensity;

    // iridescência: arco-íris correndo em diagonal, torcido por ruído, mais forte nas facetas claras
    float wave = n.x * 0.9 + n.y * 0.6 + _Clock * 0.22 + Noise(n * 4.0 + float2(_Clock * 0.3, 0.0)) * 0.4;
    float shimmer = 0.55 + 0.45 * sin(_Clock * 2.3 + n.y * 9.0 + n.x * 4.0);
    light += Hue(wave) * _Iris * (0.25 + 0.75 * lum * lum) * shimmer;

    // cintilação: uma grade de estrelinhas, cada casa com seu instante e sua posição
    float2 grid = n * 5.0;
    float2 cell = floor(grid);
    float r1 = Hash(cell);
    float r2 = Hash(cell + float2(17.0, 31.0));
    float2 f = frac(grid) - 0.5 - (float2(r1, r2) - 0.5) * 0.5;
    float twinkle = pow(saturate(sin(_Clock * (1.4 + 2.2 * r1) + r2 * 40.0)), 10.0);
    float star = saturate(1.0 - abs(f.x) * 16.0) * saturate(1.0 - abs(f.y) * 3.2) + saturate(1.0 - abs(f.y) * 16.0) * saturate(1.0 - abs(f.x) * 3.2);
    star += saturate(1.0 - length(f) * 7.0);
    light += float3(1.0, 0.98, 0.92) * star * twinkle * _Glint * smoothstep(0.35, 0.7, lum);

    // borda acesa: onde o desenho encosta no transparente
    float2 e = _Rect.zw * 0.035;
    float around = Alpha(i.uv + float2(e.x, 0)) * Alpha(i.uv - float2(e.x, 0)) * Alpha(i.uv + float2(0, e.y)) * Alpha(i.uv - float2(0, e.y));
    light += _EdgeColor.rgb * (1.0 - around) * _Edge * (0.7 + 0.3 * sin(_Clock * 3.1));

    float3 flat = tex.rgb * i.color.rgb * _Intensity;
    return half4(lerp(light, flat, saturate(_Flat)) * tex.a * i.color.a, 1);
   }
   ENDCG
  }
 }
}
