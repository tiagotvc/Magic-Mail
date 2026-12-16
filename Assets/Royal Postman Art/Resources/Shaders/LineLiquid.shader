// Líquido mágico no tubo de vidro do line cleaner. A textura é um mapa feito no Blender a partir do modelo:
// R = posição em volta do cilindro (0 = borda esquerda, 1 = direita), G = altura no tubo, A = onde há vidro.
// O líquido corre nessas coordenadas (acompanha a curva do cilindro) e os reflexos do vidro vêm por cima.
// Projeto em espaço de cor Gamma: as cores aqui são as da tela.
Shader "RoyalAves/LineLiquid"
{
 Properties
 {
  [PerRendererData] _MainTex("Mapa do vidro", 2D) = "white" {}
  _Deep("Fundo", Color) = (0.0,0.22,0.10,1)
  _Mid("Líquido", Color) = (0.02,0.58,0.20,1)
  _Bright("Veios", Color) = (0.30,0.98,0.22,1)
  _Shine("Luz dos veios", Color) = (0.82,1.0,0.50,1)
  _Speed("Velocidade", Float) = 1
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
   fixed4 _Deep, _Mid, _Bright, _Shine;
   float _Speed, _T;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }

   float Hash(float2 p){ return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453); }
   float Noise(float2 p)
   {
    float2 i = floor(p), f = frac(p); f = f*f*(3-2*f);
    return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x), lerp(Hash(i+float2(0,1)), Hash(i+float2(1,1)), f.x), f.y);
   }
   float Fbm(float2 p){ return Noise(p)*0.55 + Noise(p*2.03+7.1)*0.30 + Noise(p*4.01+3.7)*0.15; }
   float Gauss(float x, float w){ x /= w; return exp(-x*x); }

   fixed4 frag(v2f i):SV_Target
   {
    fixed4 map = tex2D(_MainTex, i.uv);
    float alpha = map.a * i.color.a;
    if (alpha <= 0.004) return 0;
    float u = map.r, v = map.g;
    float x = (u - 0.5) * 3.14159265;                 // ângulo em volta do tubo
    float t = (_T < 0 ? _Time.y : _T) * _Speed;
    float w = 1.5707963 * t;                          // uma volta a cada 4 s: a animação repete sem pulo
    float2 drift = float2(cos(w), sin(w)) * 0.45;

    float warp = Fbm(float2(x*1.1, v*1.8) + drift);
    float warp2 = Fbm(float2(x*2.3 + 5.0, v*2.6) - drift.yx);
    float3 col = lerp(_Deep.rgb, _Mid.rgb, saturate(warp2*1.5 - 0.15));
    // faixas largas em S que sobem em diagonal e correm em volta do tubo
    float bend = v - 0.20*sin(x*3.2 + w) - x*0.62 - (warp - 0.5)*0.30;
    float phase = bend*8.4 - w*2.0;
    float wave = 0.5 + 0.5*cos(phase);
    float streak = smoothstep(0.30, 1.0, wave);
    col = lerp(col, _Bright.rgb, streak * (0.65 + 0.35*warp2));
    float core = smoothstep(0.80, 1.0, 0.5 + 0.5*cos(phase - 0.45 + (warp2 - 0.5)*1.4));
    col = lerp(col, _Shine.rgb, core * 0.85);
    float vein = pow(0.5 + 0.5*cos(phase*2.0 + warp2*5.0 + w), 6.0);      // fios mais finos entre as faixas
    col = lerp(col, _Bright.rgb, vein * 0.35 * (1.0 - streak));

    // bolhas pequenas subindo
    float2 cell = float2(x*3.2, v*4.0 - t*1.0);
    float2 id = floor(cell); id.y = fmod(id.y + 400.0, 4.0);    // repete junto com o ciclo de 4 s
    float2 f = frac(cell) - 0.5 - (float2(Hash(id), Hash(id+3.3)) - 0.5) * 0.5;
    float bubble = smoothstep(0.10, 0.04, length(f)) * step(0.82, Hash(id+9.1));
    col = lerp(col, _Shine.rgb, bubble * 0.6);

    // vidro: bordas mais escuras e um filete de luz, reflexos em pé, sombra do anel de cima
    float side = abs(u - 0.5) * 2.0;
    col *= 1.0 - 0.45 * smoothstep(0.55, 1.0, side);
    col += float3(0.35, 0.95, 0.65) * Gauss(side - 0.93, 0.035) * 0.55;
    float fade = smoothstep(0.08, 0.26, v) * (1.0 - smoothstep(0.66, 0.86, v));
    float glass = (Gauss(u-0.15, 0.040)*0.55 + Gauss(u-0.24, 0.013)*0.38 + Gauss(u-0.89, 0.022)*0.32) * fade;
    col = lerp(col, float3(1,1,1), saturate(glass));
    col *= 1.0 - 0.42 * smoothstep(0.76, 1.0, v);
    col += float3(0.55, 1.0, 0.55) * Gauss(v - 0.07, 0.025) * 0.45 * (1.0 - side*side);
    return fixed4(saturate(col * i.color.rgb), alpha);
   }
   ENDCG
  }
 }
}
