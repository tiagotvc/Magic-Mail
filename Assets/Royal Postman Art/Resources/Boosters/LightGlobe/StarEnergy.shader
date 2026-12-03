// Energia mágica correndo no miolo colorido da estrela (color bomb). Desenhado por cima do sprite da peça, só onde a
// máscara deixa (o miolo; a moldura de bronze fica como está): as cores escorrem (giro de matiz guiado por ruído) e
// passam algumas fitas claras de luz. Quem alimenta _Rect, _Phase e _Params é o StarEnergy.cs.
// Fica em Resources para entrar no build (é carregado por nome).
Shader "RoyalAves/StarEnergy"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
  _MaskTex("Mascara do miolo (R)", 2D) = "black" {}
  _NoiseTex("Ruido (R, G: 5 oitavas; B: 2 oitavas)", 2D) = "gray" {}
  _Rect("Retangulo do quadro na textura (uv)", Vector) = (0,0,1,1)
  _Phase("Fase do ciclo (0..1)", Float) = 0
  _Params("Giro de matiz, fitas, forca", Vector) = (1.5,0.3,1,0)
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off ZTest Always Lighting Off
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex, _MaskTex, _NoiseTex;
   float4 _Rect, _Params;
   float _Phase;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   // gira a cor em volta do eixo do cinza
   half3 hueRotate(half3 c, half angle)
   {
    half cs = cos(angle), sn = sin(angle);
    half k1 = cs + (1.0 - cs) / 3.0, k2 = (1.0 - cs) / 3.0 - 0.57735 * sn, k3 = (1.0 - cs) / 3.0 + 0.57735 * sn;
    return half3(c.r * k1 + c.g * k2 + c.b * k3, c.r * k3 + c.g * k1 + c.b * k2, c.r * k2 + c.g * k3 + c.b * k1);
   }
   half4 frag(v2f i):SV_Target
   {
    half4 base = tex2D(_MainTex, i.uv);
    half mask = tex2D(_MaskTex, i.uv).r;
    float2 p = (i.uv - _Rect.xy) / _Rect.zw;          // posicao dentro do quadro, 0..1
    float a = _Phase * 6.2831853;
    float2 cs = float2(cos(a), sin(a)), sc = float2(-cs.y, cs.x);   // anda em circulo: o ciclo fecha sem salto
    half wu = tex2D(_NoiseTex, p * 1.3 + 0.11 * cs).g - 0.5;
    half wv = tex2D(_NoiseTex, p * 1.3 + float2(0.37, 0.71) + 0.11 * sc).g - 0.5;
    half n1 = tex2D(_NoiseTex, p * 1.1 + 0.35 * float2(wu, wv) + 0.16 * cs).r;
    half n2 = tex2D(_NoiseTex, p * 0.9 + 0.55 * float2(wv, wu) + 0.14 * sc + float2(0.5, 0.2)).b;
    half3 col = hueRotate(base.rgb, (n1 - 0.5) * 2.0 * _Params.x);
    half ridge = saturate(1.0 - abs(2.0 * n2 - 1.0) * 7.0); ridge *= ridge;
    col += ridge * _Params.y * half3(1.0, 0.96, 1.0);
    return half4(saturate(col) * i.color.rgb, base.a * mask * i.color.a * _Params.z);
   }
   ENDCG
  }
 }
}
