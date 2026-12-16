Shader "RoyalAves/RubyBomb"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Tube ("Tube mask",2D) = "black" {}
        _Button ("Button strip",2D) = "white" {}
        _Fill ("Liquid level", Range(0.32,0.77)) = 0.609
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
                // Eight camera-aligned crops of the plunger. UVs use the original 900 px canvas.
                float2 local = (uv - float2(.4,.68)) / float2(.4,.32);
                UNITY_BRANCH if (stroke > .5 && all(local > .008) && all(local < .992))
                {
                    float row = floor(stroke * .25);
                    float2 tile = float2(stroke - 4.*row, 1.-row);
                    c = tex2Dlod(_Button, float4((tile + local) * float2(.25,.5), 0, 0));
                }
                if (c.a < .001) return 0;
                float mask = tex2D(_Tube,uv).r;
                UNITY_BRANCH if (mask > .001)
                {
                    // Undo the signed camera offset and 18 degree roll before projecting
                    // the front of the tube (radius .689) at 31 degrees elevation.
                    float2 p = (uv-.5)*2.43 - float2(.037,.085);
                    float x = clamp(dot(p,float2(.951056516,-.309016994))/.689,-1.,1.);
                    float y = dot(p,float2(.309016994,.951056516));
                    float v = (y*1.1666334 + .689*.60086062*sqrt(saturate(1.-x*x))+.510)/.758;
                    float clock = (_Seconds<0. ? _Time.y : _Seconds);
                    float3 liquid = RubyTube(x, saturate(v), frac(clock*.25*_Speed), _Fill+.268*x, _Charge);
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
