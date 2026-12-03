// Aura mágica dos power-ups: energia viva em volta da silhueta do sprite. A luz vaza da borda (como no SilhouetteGlow),
// mas é recortada por um ruído que sobe sem parar, então a aura ondula como chama mágica em vez de ser um contorno parado.
// Junto da peça é quase branca (_Core); longe, vira a cor do sprite renderer. _Rainbow mistura um arco-íris que gira em
// volta da peça (o talismã usa). É desenhada numa CÓPIA do sprite aumentada por _Scale em volta do pivô, atrás da peça.
// _Clock é o relógio (segundos): vem do script, para funcionar também nas janelas de preview.
Shader "RoyalAves/MagicAura"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
  _Core("Cor junto da peça", Color) = (1,0.96,0.85,1)
  _Pivot("Pivô do sprite (UV)", Vector) = (0.5,0.5,0,0)
  _Scale("Aumento da cópia", Float) = 1.7
  _Radius("Alcance da aura (UV)", Float) = 0.15
  _Intensity("Intensidade", Float) = 2.5
  _Falloff("Queda", Float) = 1.3
  _Clock("Relógio", Float) = 0
  _Flow("Ondulação da energia (0 = contorno parado)", Float) = 0.9
  _Rainbow("Arco-íris (0 a 1)", Float) = 0
  _Flame("Fogo mágico subindo (0 = sem)", Float) = 0
  _Up("Para cima da tela, no espaço do sprite", Vector) = (0,1,0,0)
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
   float _Clock;
   float _Flow;
   float _Rainbow;
   float _Flame;
   float4 _Up;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   float Cover(float2 p)
   {
    float inside = step(0.0, p.x) * step(p.x, 1.0) * step(0.0, p.y) * step(p.y, 1.0);
    return tex2Dlod(_MainTex, float4(p, 0, 0)).a * inside;
   }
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
   half4 frag(v2f i):SV_Target
   {
    float2 uv = _Pivot.xy + (i.uv - _Pivot.xy) * _Scale;
    float sum = 0;
    float weight = 0;
    for (int k = 1; k <= 4; k++)
    {
     float r = _Radius * k / 4.0;
     float w = 1.0 / k;
     for (int d = 0; d < 12; d++)
     {
      float a = d * 0.5235988 + k * 0.2617994;
      sum += Cover(uv + float2(cos(a), sin(a)) * r) * w;
      weight += w;
     }
    }
    float near = smoothstep(0.0, 1.0, saturate(sum / weight * 1.6));
    // energia subindo: duas camadas de ruído em velocidades diferentes
    float n = Noise(uv * 2.6 + float2(0.0, -_Clock * 0.45)) * 0.65 + Noise(uv * 5.0 + float2(_Clock * 0.2, -_Clock * 0.8)) * 0.35;
    float alive = lerp(1.0, 0.55 + 0.9 * n, saturate(_Flow));
    float glow = pow(saturate(near * alive), _Falloff);
    // fogo mágico em redemoinho: a silhueta é lida mais para dentro e um pouco girada para trás, então a luz sai da borda
    // em labaredas largas e macias, deitadas no sentido do giro. Nada de fios finos: o ruído é de manchas grandes.
    float2 out2 = uv - _Pivot.xy;
    float dist = length(out2);
    float spin = _Clock * 0.6;
    float2 wob = float2(out2.x * cos(spin) - out2.y * sin(spin), out2.x * sin(spin) + out2.y * cos(spin));
    float lift = (0.05 + 0.07 * Noise(wob * 3.2 + 3.7)) * (0.7 + 0.4 * _Flame);
    float twist = lift * 3.0;
    float2 turned = float2(out2.x * cos(twist) - out2.y * sin(twist), out2.x * sin(twist) + out2.y * cos(twist));
    float2 below = _Pivot.xy + turned * (max(dist - lift, 0.0) / max(dist, 0.0001));
    float fire = 0;
    for (int q = 0; q < 8; q++)
    {
     float fa = q * 0.7853982;
     fire += Cover(below + float2(cos(fa), sin(fa)) * _Radius * 0.9);
    }
    fire = smoothstep(0.05, 0.95, fire / 8.0);
    // labaredas: manchas grandes girando devagar em volta da peça (pouca torção, para não virar risco)
    float curl = dist * 2.2 - _Clock * 0.9;
    float2 spiral = float2(out2.x * cos(curl) - out2.y * sin(curl), out2.x * sin(curl) + out2.y * cos(curl));
    float tongues = smoothstep(0.32, 0.78, Noise(spiral * 4.2 + 5.3) * 0.7 + Noise(spiral * 8.0 - 2.1) * 0.3);
    float flame = saturate(fire * tongues * _Flame) * (1.0 - near * near);
    float2 away = uv - _Pivot.xy;
    float3 rainbow = Hue(atan2(away.y, away.x) * 0.1591549 + _Clock * 0.12);
    float3 tint = lerp(i.color.rgb, rainbow, saturate(_Rainbow));
    // a aura colada na peça clareia até quase branco; o fogo fica só na cor (sem branco), para não virar rabisco claro
    float3 light = lerp(tint, _Core.rgb, glow * glow * glow) * glow + tint * flame * 0.85;
    return half4(light * _Intensity * i.color.a, 1);
   }
   ENDCG
  }
 }
}
