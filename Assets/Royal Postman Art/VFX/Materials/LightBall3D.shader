// Light Ball em 3D (modelo com cor por vértice), só para a janela "Royal Aves/VFX/Light Ball 3D": o preview e a
// geração dos quadros 2D do tabuleiro. Não entra no jogo.
// Luz estilizada (difusa suave + brilho + contorno) e as mesmas regiões de energia do shader 2D (RoyalAves/LightBall):
// núcleos coloridos e fissuras achados pela cor, com emissão própria, pulso e a esfera de energia da ativação.
Shader "RoyalAves/LightBall3D"
{
 Properties
 {
  _NoiseTex("Ruido", 2D) = "gray" {}
  _LightDir("Direcao da luz", Vector) = (-0.45, 0.65, -0.6, 0)
  _Ambient("Luz ambiente", Float) = 0.55
  _Diffuse("Luz direta", Float) = 0.6
  _Wrap("Suavidade da sombra", Float) = 0.5
  _Spec("Brilho", Float) = 0.25
  _Gloss("Tamanho do brilho", Float) = 24
  _Rim("Contorno de luz", Float) = 0.25
  _RimColor("Cor do contorno", Color) = (0.85, 0.55, 1, 1)
  _SelfLit("Nucleos e fissuras com luz propria", Range(0,1)) = 0.85
  _CoreEmission("Brilho dos nucleos", Float) = 1
  _CrackEmission("Brilho das fissuras", Float) = 1
  _Saturation("Saturacao dos nucleos", Float) = 1
  _PulseAmplitude("Forca do pulso", Float) = 0
  _PulseSpeed("Rapidez do pulso", Float) = 2.6
  _Clock("Relogio", Float) = 0
  _Charge("Cobertura de energia", Range(0,1)) = 0
  _Spin("Giro da energia", Float) = 0
  _Bands("Densidade das faixas", Float) = 2
  _Lines("Riscos de giro", Float) = 0.45
  _Glow("Brilho na ativacao", Float) = 1
  _Axis("Eixo do giro", Vector) = (0, 1, 0, 0)
  _AxisRight("Eixo: direita", Vector) = (1, 0, 0, 0)
  _AxisFront("Eixo: frente", Vector) = (0, 0, -1, 0)
 }
 SubShader
 {
  Tags {"RenderType"="Opaque"}
  Cull Off ZWrite On ZTest LEqual Lighting Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _NoiseTex;
   float4 _LightDir, _RimColor, _Axis, _AxisRight, _AxisFront;
   float _Ambient, _Diffuse, _Wrap, _Spec, _Gloss, _Rim, _SelfLit, _CoreEmission, _CrackEmission, _Saturation, _PulseAmplitude, _PulseSpeed, _Clock;
   float _Charge, _Spin, _Bands, _Lines, _Glow;
   struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
   struct v2f { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 wp:TEXCOORD1; fixed4 color:COLOR; };
   v2f vert(appdata v)
   {
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.n = UnityObjectToWorldNormal(v.normal);
    o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.color = v.color;
    return o;
   }

   half3 Hue(float h)
   {
    half3 k = abs(frac(h + half3(0.0, 0.6666667, 0.3333333)) * 6.0 - 3.0) - 1.0;
    return saturate(k);
   }

   // x = nucleo, y = fissura ou raio, z = halo das fissuras no roxo (a mesma conta do shader 2D)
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

   half4 frag(v2f i):SV_Target
   {
    float3 albedo = i.color.rgb;
    float3 m = Regions(albedo);
    float3 n = normalize(i.n);
    float3 toEye = float3(0.0, 0.0, -1.0);
    if (dot(n, toEye) < 0.0) n = -n;
    float3 toLight = normalize(_LightDir.xyz);
    float diffuse = saturate((dot(n, toLight) + _Wrap) / (1.0 + _Wrap));
    float spec = pow(saturate(dot(n, normalize(toLight + toEye))), _Gloss) * _Spec;
    float rim = pow(1.0 - saturate(dot(n, toEye)), 3.0) * _Rim;
    float emissive = saturate(m.x + m.y);
    float light = lerp(_Ambient + _Diffuse * diffuse, 1.0, emissive * _SelfLit);

    float u = albedo.r - albedo.g;
    float v = albedo.b - (albedo.r + albedo.g) * 0.5;
    float inv = 1.0 / (sqrt(u * u + v * v) + 0.0001);
    float coreGain = _CoreEmission * (1.0 + _PulseAmplitude * sin(_Clock * _PulseSpeed + u * inv * 3.0 + v * inv * 5.0));
    float crackGain = _CrackEmission * (1.0 + 0.5 * _PulseAmplitude * sin(_Clock * _PulseSpeed * 0.7 + 1.3));

    half3 col = albedo * light;
    half luma = dot(col, half3(0.3, 0.59, 0.11));
    col = lerp(col, lerp(half3(luma, luma, luma), col, _Saturation) * coreGain, m.x);
    col = lerp(col, col * crackGain, m.y);
    col = lerp(col, col * (1.0 + (crackGain - 1.0) * 0.5), m.z);
    col += spec * (1.0 - emissive) + _RimColor.rgb * rim;

    // ativacao: brilho na borda e no meio, e riscos brancos finos correndo em volta do eixo do giro
    float3 p = normalize(i.wp);
    float lat = dot(p, _Axis.xyz);
    float lon = atan2(dot(p, _AxisRight.xyz), dot(p, _AxisFront.xyz)) * 0.15915494;
    float facing = saturate(dot(n, toEye));
    float f1 = tex2D(_NoiseTex, float2(lon * 0.45 - _Spin, lat * _Bands * 0.9)).r;
    float f2 = tex2D(_NoiseTex, float2(lon * 0.3 - _Spin * 1.6 + 0.37, lat * _Bands * 1.5 + 0.21)).g;
    float thin = pow(1.0 - abs(f1 * 2.0 - 1.0), 10.0) + pow(1.0 - abs(f2 * 2.0 - 1.0), 12.0) * 0.7;
    col *= 1.0 + 0.15 * _Charge * _Glow;
    col += half3(1.0, 0.78, 1.0) * (pow(1.0 - facing, 2.5) * 0.45 * _Charge * _Glow);
    col += half3(1.0, 0.95, 0.85) * (pow(facing, 2.0) * 0.06 * _Charge * _Glow);
    col = lerp(col, half3(1.0, 1.0, 1.0), saturate(thin * 1.3) * _Charge * _Lines);

    return half4(col, 1.0);
   }
   ENDCG
  }
 }
}
