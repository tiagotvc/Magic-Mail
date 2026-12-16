Shader "Magic Mail/Ruby Capsule"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Tube ("Tube mask",2D) = "black" {}
        _Button ("Button strip",2D) = "white" {}
        _Fill ("Liquid level", Range(0.32,0.77)) = 0.669
        _Speed ("Bubble speed", Range(0,3)) = 1
        _Press ("Button travel", Range(0,1)) = 0
        _Charge ("Internal glow", Range(0,1)) = 0
        _Seconds ("Time override", Float) = -1
        _Color ("Tint",Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "RubyTube.cginc"
            sampler2D _MainTex, _Tube, _Button;
            float _Press, _Fill, _Charge, _Seconds, _Speed;
            half4 _Color;
            struct InVertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct OutVertex { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            OutVertex vert(InVertex v)
            {
                OutVertex o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            half4 frag(OutVertex i):SV_Target
            {
                float2 uv = i.uv;
                half4 c = tex2D(_MainTex,uv);
                float stroke = round(saturate(_Press)*7.);
                float2 key = float2(uv.x,(clamp((uv.y-.75)*4.,.004,.996)+7.-stroke)*.125);
                half4 cap = tex2D(_Button,key);
                if (uv.y > .756 && stroke > .5) c = cap;
                if (c.a < .001) return 0;
                float mask = tex2D(_Tube,uv).r;
                UNITY_BRANCH if (mask > .001)
                {
                    // Orthographic Blender camera, size 2.245, elevation atan(1.22/7).
                    float x = clamp((uv.x-.5)*2.245/.689,-1.,1.);
                    float v = ((uv.y-.5)*2.245*1.015075 + .689*.174285714*sqrt(saturate(1.-x*x))+.510)/.758;
                    float clock = (_Seconds<0. ? _Time.y : _Seconds);
                    float3 liquid = RubyTube(x, saturate(v), frac(clock*.25*_Speed), _Fill, _Charge);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        liquid = GammaToLinearSpace(liquid);
                    #endif
                    c.rgb = lerp(c.rgb, liquid, mask);
                }
                return c*i.color;
            }
            ENDCG
        }
    }
}
