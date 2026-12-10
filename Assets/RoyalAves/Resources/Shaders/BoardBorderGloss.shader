// Borda dourada do tabuleiro com cara de metal polido de desenho: fio de luz na beirada de fora da faixa, um
// brilho opcional no meio (desligado por padrão: esbranquiçava a faixa) e, de vez em quando, um reflexo que atravessa a borda.
//
// Não usa UV: as curvas e a reta são artes soltas, cada uma com o seu recorte. O que diz "onde estou na largura
// da faixa" é a própria arte, que vai de escuro (beirada) a claro (meio). Esse perfil vira 0 na beirada e 1 no meio.
Shader "RoyalAves/BoardBorderGloss"
{
    Properties
    {
        [PerRendererData] _MainTex ("Arte da borda", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Toggle] _VertexTint ("Usar a cor do sprite (desligado só na janela do editor)", Float) = 1
        _ProfileDark ("Verde da arte na beirada (0-1)", Range(0, 1)) = 0.39
        _ProfileLight ("Verde da arte no meio (0-1)", Range(0, 1)) = 0.765

        [Header(Lado de fora)]
        [Toggle] _OuterOnly ("Fio de luz só na beirada de fora", Float) = 1
        _ArcCentre ("Curva: centro do arco, em pixels da arte", Float) = 20
        _ArcMid ("Curva: raio do meio da faixa, em pixels da arte", Float) = 15
        // Postos por peça (MaterialPropertyBlock): x = 0 reta / 1 curva; y, z = de que lado fica o arco (+1 esquerda / +1 em cima);
        // w = 1 quando a curva é um canto interno do tabuleiro (aí o lado de fora é o raio menor).
        [HideInInspector] _Shape ("Forma da peça", Vector) = (0, 1, 1, 0)
        // Reta: "quanto para fora" = uv.x * x + uv.y * y + z (o padrão serve à reta em pé com o lado de fora em u = 0).
        [HideInInspector] _Across ("Eixo para fora da reta", Vector) = (-1, 0, 1, 0)

        [Header(Corpo)]
        _ShadeColor ("Cor da beirada (sombra)", Color) = (0.80, 0.42, 0.02, 1)
        _BodyColor ("Cor do corpo", Color) = (1.00, 0.72, 0.16, 1)
        _BodyMix ("Quanto troca a cor da arte", Range(0, 1)) = 0.25

        [Header(Fio de luz nas beiradas)]
        _EdgeColor ("Cor", Color) = (1.00, 1.00, 0.94, 1)
        _EdgePos ("Posição (0 beirada, 1 meio)", Range(0, 1)) = 0.45
        _EdgeWidth ("Largura", Range(0.01, 0.5)) = 0.30
        _EdgeStrength ("Força", Range(0, 1)) = 0.45

        [Header(Brilho do meio)]
        _GlossColor ("Cor", Color) = (1.00, 0.98, 0.84, 1)
        _GlossStart ("Onde começa (0 beirada, 1 meio)", Range(0, 1)) = 0.78
        _GlossSoft ("Maciez da borda do brilho", Range(0.005, 0.4)) = 0.06
        _GlossStrength ("Força", Range(0, 1)) = 0.0

        [Header(Reflexo que atravessa)]
        _SheenColor ("Cor", Color) = (1, 1, 1, 1)
        _SheenStrength ("Força", Range(0, 1)) = 0.3
        _SheenWidth ("Largura (em unidades do mundo)", Range(0.05, 3)) = 0.7
        _SheenSpeed ("Velocidade (unidades por segundo)", Float) = 9
        _SheenEvery ("Distância entre um reflexo e outro", Float) = 40
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color, _ShadeColor, _BodyColor, _EdgeColor, _GlossColor, _SheenColor;
            float _ProfileDark, _ProfileLight, _BodyMix, _VertexTint;
            float _EdgePos, _EdgeWidth, _EdgeStrength;
            float _GlossStart, _GlossSoft, _GlossStrength;
            float _SheenStrength, _SheenWidth, _SheenSpeed, _SheenEvery;
            float4 _MainTex_TexelSize, _Shape, _Across;
            float _OuterOnly, _ArcCentre, _ArcMid;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = lerp(fixed4(1,1,1,1), v.color, _VertexTint) * _Color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 art = tex2D(_MainTex, i.uv);
                // 0 na beirada da faixa, 1 no meio
                float t = saturate((art.g - _ProfileDark) / max(0.001, _ProfileLight - _ProfileDark));

                // corpo: da sombra da beirada ao dourado cheio, em degrau suave (cartoon, não degradê longo)
                float3 body = lerp(_ShadeColor.rgb, _BodyColor.rgb, smoothstep(0.05, 0.45, t));
                float3 rgb = lerp(art.rgb, body, _BodyMix);

                // fio de luz perto de cada beirada
                float edge = 1.0 - saturate(abs(t - _EdgePos) / _EdgeWidth);
                // de que lado do meio da faixa está este ponto: 1 = lado de fora do tabuleiro
                float outer;
                if (_Shape.x < 0.5) outer = step(0.5, dot(i.uv, _Across.xy) + _Across.z);
                else
                {
                    float2 size = _MainTex_TexelSize.zw;
                    float2 p = i.uv * size;
                    float2 c = float2(_Shape.y > 0 ? _ArcCentre : size.x - _ArcCentre, _Shape.z > 0 ? size.y - _ArcCentre : _ArcCentre);
                    float2 q = float2((c.x - p.x) * _Shape.y, (p.y - c.y) * _Shape.z);
                    float r = (q.x > 0 && q.y > 0) ? length(q) : max(q.x, q.y);
                    outer = step(_ArcMid, r);
                    outer = lerp(outer, 1.0 - outer, _Shape.w);
                }
                edge *= lerp(1.0, outer, _OuterOnly);
                rgb = lerp(rgb, _EdgeColor.rgb, smoothstep(0.0, 1.0, edge) * _EdgeStrength);

                // brilho firme no meio
                float gloss = smoothstep(_GlossStart - _GlossSoft, _GlossStart, t);
                rgb = lerp(rgb, _GlossColor.rgb, gloss * _GlossStrength);

                // reflexo em diagonal que atravessa a borda de tempos em tempos
                float along = i.world.x + i.world.y - _Time.y * _SheenSpeed;
                float period = max(0.001, _SheenEvery);
                float d = abs(frac(along / period) - 0.5) * period;
                float sheen = (1.0 - smoothstep(_SheenWidth * 0.5, _SheenWidth, d)) * _SheenStrength * (0.35 + 0.65 * t);
                rgb = lerp(rgb, _SheenColor.rgb, sheen);

                fixed4 c = fixed4(rgb, art.a) * i.color;
                return c;
            }
            ENDCG
        }
    }
}
