// Light Ball nova (esfera arcana, 48 quadros de giro): energia própria nos núcleos coloridos, nas fissuras e no raio
// da frente, e o giro da ativação: borrão de movimento em volta do eixo, brilho e riscos de velocidade (cartoon).
// As regiões são achadas pela própria cor de cada pixel, então acompanham os núcleos em todos os quadros do giro sem
// precisar de uma máscara por quadro:
//   núcleo  = cor viva que não é o roxo do corpo nem amarelo (azul, verde, rosa, laranja...)
//   fissura = amarelo claro (as linhas entre os gomos e o raio da frente)
//   halo    = a luz das fissuras derramada no roxo em volta
// Cada núcleo brilha na própria cor e pulsa em fase diferente dos outros. A pintura do roxo não muda.
// Quem anima os valores é o RoyalAves.Effects.ArcaneStone.
Shader "RoyalAves/LightBall"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
  _NoiseTex("Ruido", 2D) = "gray" {}
  _Color("Tint", Color) = (1,1,1,1)
  _Sphere("Esfera: centro x, centro y, raio (na textura)", Vector) = (0.5,0.5,0.46,0)
  _Clock("Relogio", Float) = 0
  _CoreEmission("CoreEmissionIntensity", Float) = 1.15
  _CrackEmission("CrackEmissionIntensity", Float) = 1.1
  _SymbolEmission("SymbolEmissionIntensity", Float) = 1.2
  _SymbolOn("Raio da frente visivel", Range(0,1)) = 1
  _SymbolPulse("Pulso do raio", Range(0,1)) = 0
  _PulseSpeed("PulseSpeed", Float) = 2.6
  _PulseAmplitude("PulseAmplitude", Float) = 0.22
  _GlowIntensity("GlowIntensity", Float) = 0.5
  _GlowRadius("GlowRadius (pixels da textura)", Float) = 5
  _Saturation("ColorSaturation", Float) = 1.15
  _Activation("ActivationIntensity", Range(0,1)) = 0
  _Charge("Ativacao (0 = parada, 1 = giro maximo)", Range(0,1)) = 0
  _Blur("Motion blur", Float) = 1
  _Lines("Riscos de giro", Float) = 0.45
  _Glow("Brilho na ativacao", Float) = 1
  _Spin("Giro da energia", Float) = 0
  _Bands("Densidade das faixas", Float) = 2
  _EnergyAxis("Eixo das faixas: cos e sen do giro no plano, cos e sen da inclinacao para a frente", Vector) = (1,0,1,0)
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
   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   sampler2D _NoiseTex;
   fixed4 _Color;
   float4 _Sphere;
   float4 _EnergyAxis;
   float _Clock, _CoreEmission, _CrackEmission, _SymbolEmission, _SymbolOn, _SymbolPulse, _PulseSpeed, _PulseAmplitude;
   float _GlowIntensity, _GlowRadius, _Saturation, _Activation, _Charge, _Spin, _Bands, _Blur, _Lines, _Glow;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o; }

   half3 Hue(float h)
   {
    half3 k = abs(frac(h + half3(0.0, 0.6666667, 0.3333333)) * 6.0 - 3.0) - 1.0;
    return saturate(k);
   }

   // x = nucleo, y = fissura ou raio, z = halo das fissuras no roxo
   float3 Regions(float3 c)
   {
    float u = c.r - c.g;
    float v = c.b - (c.r + c.g) * 0.5;
    float mag = sqrt(u * u + v * v) + 0.0001;
    float purple = (u * 0.757 + v * 0.653) / mag;
    float other = (1.0 - smoothstep(0.80, 0.93, purple)) * smoothstep(0.28, 0.45, mag);
    float mx = max(c.r, max(c.g, c.b));
    float mn = min(c.r, min(c.g, c.b));
    float sat = (mx - mn) / max(mx, 0.001);
    float ratio = c.g / max(c.r, 0.001);
    float yellow = smoothstep(0.66, 0.80, ratio) * (1.0 - smoothstep(1.02, 1.15, ratio)) * smoothstep(0.15, 0.35, min(c.r, c.g) - c.b) * smoothstep(0.55, 0.75, c.r);
    float core = other * (1.0 - yellow) * smoothstep(0.58, 0.72, sat) * smoothstep(0.45, 0.6, mx);
    float crack = other * yellow;
    return float3(core, crack, saturate(other - core - crack));
   }

   // luz que um pixel vizinho emite (para o brilho em volta dos nucleos e das fissuras)
   half3 Emitted(float2 uv, float coreGain, float crackGain)
   {
    half4 c = tex2D(_MainTex, uv);
    float3 m = Regions(c.rgb);
    return c.rgb * ((m.x * coreGain + m.y * crackGain) * c.a);
   }

   // borrao de movimento do giro: junta a cor de pontos vizinhos no mesmo paralelo da esfera (em volta do eixo do giro)
   half4 Blurred(float2 at)
   {
    half4 c0 = tex2D(_MainTex, at);
    float amount = _Charge * _Blur;
    if (amount <= 0.001) return c0;
    float2 d = (at - _Sphere.xy) / _Sphere.z;
    float2 e = float2(d.x * _EnergyAxis.x + d.y * _EnergyAxis.y, d.y * _EnergyAxis.x - d.x * _EnergyAxis.y);
    float w = sqrt(max(1.0 - e.y * e.y, 0.0001));
    float lon = asin(clamp(e.x / w, -1.0, 1.0));
    float4 sum = float4(0.0, 0.0, 0.0, 0.0);
    float total = 0.0;
    for (int k = -6; k <= 6; k++)
    {
     float a = clamp(lon + k * amount * 0.15, -1.5, 1.5);
     float2 e2 = float2(sin(a) * w, e.y);
     float2 d2 = float2(e2.x * _EnergyAxis.x - e2.y * _EnergyAxis.y, e2.y * _EnergyAxis.x + e2.x * _EnergyAxis.y);
     half4 c = tex2Dlod(_MainTex, float4(_Sphere.xy + d2 * _Sphere.z, 0.0, 0.0));
     float weight = 1.0 - abs(k) / 7.0;
     sum += float4(c.rgb * c.a, c.a) * weight;
     total += weight;
    }
    float4 avg = sum / total;
    avg.rgb /= max(avg.a, 0.001);
    float inside = 1.0 - smoothstep(0.86, 0.99, length(d));
    return half4(lerp(c0.rgb, avg.rgb, inside), c0.a);
   }

   half4 frag(v2f i):SV_Target
   {
    half4 tex = Blurred(i.uv);
    float3 m = Regions(tex.rgb);
    float2 d = (i.uv - _Sphere.xy) / _Sphere.z;
    float r = length(d);
    float t = _Clock;

    // cada nucleo pulsa na propria fase (a fase sai da cor dele)
    float u = tex.r - tex.g;
    float v = tex.b - (tex.r + tex.g) * 0.5;
    float inv = 1.0 / (sqrt(u * u + v * v) + 0.0001);
    float phase = u * inv * 3.0 + v * inv * 5.0;
    float boost = 1.0 + _Activation * 0.3;
    float coreGain = _CoreEmission * (1.0 + _PulseAmplitude * sin(t * _PulseSpeed + phase)) * boost;
    float symbol = _SymbolOn * (1.0 - smoothstep(0.30, 0.37, r));
    float crackGain = lerp(_CrackEmission * (1.0 + 0.5 * _PulseAmplitude * sin(t * _PulseSpeed * 0.7 + 1.3)), _SymbolEmission * (1.0 + 0.8 * _SymbolPulse), symbol) * boost;

    half3 col = tex.rgb;
    half luma = dot(col, half3(0.3, 0.59, 0.11));
    half3 vivid = lerp(half3(luma, luma, luma), col, _Saturation);
    col = lerp(col, vivid * coreGain, m.x);
    col = lerp(col, col * crackGain, m.y);
    col = lerp(col, col * (1.0 + (crackGain - 1.0) * 0.5), m.z);

    // brilho localizado: a luz dos nucleos e das fissuras vaza para o roxo em volta
    float2 o = _MainTex_TexelSize.xy * _GlowRadius;
    half3 glow = Emitted(i.uv + float2(o.x, o.y), coreGain, crackGain) + Emitted(i.uv + float2(-o.x, o.y), coreGain, crackGain)
               + Emitted(i.uv + float2(o.x, -o.y), coreGain, crackGain) + Emitted(i.uv + float2(-o.x, -o.y), coreGain, crackGain);
    col += glow * (0.25 * _GlowIntensity * (1.0 + _Activation) * (1.0 - max(m.x, m.y)));

    // ativacao: a bola continua aparecendo. Brilho na borda e no meio, e riscos brancos finos correndo em volta do eixo.
    float z = sqrt(saturate(1.0 - r * r));
    float2 e = float2(d.x * _EnergyAxis.x + d.y * _EnergyAxis.y, d.y * _EnergyAxis.x - d.x * _EnergyAxis.y);
    float lat = e.y * _EnergyAxis.z + z * _EnergyAxis.w;
    float lon = atan2(e.x, z * _EnergyAxis.z - e.y * _EnergyAxis.w) * 0.15915494;
    float inside = 1.0 - smoothstep(0.92, 1.04, r);
    float f1 = tex2D(_NoiseTex, float2(lon * 0.45 - _Spin, lat * _Bands * 0.9)).r;
    float f2 = tex2D(_NoiseTex, float2(lon * 0.3 - _Spin * 1.6 + 0.37, lat * _Bands * 1.5 + 0.21)).g;
    float thin = pow(1.0 - abs(f1 * 2.0 - 1.0), 10.0) + pow(1.0 - abs(f2 * 2.0 - 1.0), 12.0) * 0.7;
    col *= 1.0 + 0.15 * _Charge * _Glow;
    col += half3(1.0, 0.78, 1.0) * (pow(1.0 - z, 2.5) * 0.45 * _Charge * _Glow * inside);
    col += half3(1.0, 0.95, 0.85) * (pow(z, 2.0) * 0.06 * _Charge * _Glow);
    col = lerp(col, half3(1.0, 1.0, 1.0), saturate(thin * 1.3) * _Charge * _Lines * inside);

    half4 result = half4(col, tex.a);
    return result * i.color;
   }
   ENDCG
  }
 }
}
