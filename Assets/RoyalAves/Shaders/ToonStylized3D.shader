Shader "RoyalAves/Toon/Stylized3D"
{
    // Modelos 3D dos power-ups (martelo...). Cel-shading em 3 faixas com sombra puxada para o roxo, brilho de metal
    // desenhado (faixa de horizonte + ponto de luz duro) nas partes douradas, rim light, hachura leve na sombra e contorno
    // de tinta (casco invertido sobre as normais suavizadas do TEXCOORD3).
    // A luz é fixa no espaço da câmera: o modelo fica bem iluminado em qualquer cena 2D, sem depender de luz da Unity.
    // Cor por vértice: R = dourado (liga o metal), A = largura do contorno (0 = sem contorno, ex.: emblema em relevo).
    Properties
    {
        _MainTex ("Textura pintada", 2D) = "white" {}
        _Tint ("Tinta", Color) = (1,1,1,1)
        [Normal] _NormalMap ("Mapa de normal", 2D) = "bump" {}
        _NormalStrength ("Força do relevo", Range(0, 2)) = 1
        _MaskMap ("Máscara (R quinas, G cavidade, B brilho)", 2D) = "white" {}
        _EdgeLight ("Luz nas quinas", Range(0, 1.5)) = 0.45
        _CavityStrength ("Escurecer cavidades", Range(0, 1)) = 0.45
        [Header(Luz)]
        _LightDirVS ("Direção da luz (espaço da câmera)", Vector) = (-0.5, 0.65, 0.6, 0)
        _ShadowColor ("Cor da sombra", Color) = (0.50, 0.42, 0.72, 1)
        _MidTone ("Meio-tom", Range(0.5, 1)) = 0.84
        _LitBoost ("Lado iluminado", Range(0.8, 1.5)) = 1.08
        _ShadowStep ("Limite da sombra", Range(-1, 1)) = -0.05
        _MidStep ("Limite do meio-tom", Range(-1, 1)) = 0.38
        _BandSoftness ("Maciez das faixas", Range(0.001, 0.3)) = 0.035
        [Header(Rim)]
        _RimColor ("Cor do rim", Color) = (1.0, 0.86, 0.66, 1)
        _RimStep ("Início do rim", Range(0, 1)) = 0.62
        _RimStrength ("Força do rim", Range(0, 2)) = 0.55
        [Header(Metal dourado)]
        _MetalHighlight ("Brilho do metal", Color) = (1.0, 0.97, 0.82, 1)
        _MetalShade ("Reflexo escuro do metal", Color) = (0.62, 0.40, 0.22, 1)
        _HorizonTilt ("Inclinação do horizonte", Range(-1, 1)) = 0.25
        _SpecSize ("Tamanho do ponto de luz", Range(0.8, 0.999)) = 0.93
        _SpecStrength ("Força do ponto de luz", Range(0, 2)) = 1.0
        [Header(Hachura na sombra)]
        _HatchStrength ("Força da hachura", Range(0, 1)) = 0.14
        _HatchSpacing ("Espaçamento (px)", Range(2, 20)) = 6
        [Header(Contorno)]
        _OutlineColor ("Cor do contorno", Color) = (0.10, 0.06, 0.13, 1)
        _OutlineWidth ("Largura do contorno (px)", Range(0, 12)) = 3.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Tint;
            half _NormalStrength, _EdgeLight, _CavityStrength;
            float4 _LightDirVS;
            half4 _ShadowColor;
            half _MidTone, _LitBoost, _ShadowStep, _MidStep, _BandSoftness;
            half4 _RimColor;
            half _RimStep, _RimStrength;
            half4 _MetalHighlight, _MetalShade;
            half _HorizonTilt, _SpecSize, _SpecStrength;
            half _HatchStrength, _HatchSpacing;
            half4 _OutlineColor;
            half _OutlineWidth;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            float3 smoothNormal : TEXCOORD3;
        };
        ENDHLSL

        // Contorno: casco invertido, largura constante em pixels.
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 n = dot(v.smoothNormal, v.smoothNormal) > 0.01 ? v.smoothNormal : v.normalOS;
                float4 cs = TransformObjectToHClip(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(n);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = max(length(nCS), 1e-4);
                float2 pixel = 2.0 / _ScreenParams.xy;
                cs.xy += (nCS / len) * pixel * _OutlineWidth * v.color.a * cs.w;
                // empurra um pouco para trás: o contorno nunca cobre a frente do próprio modelo
                cs.z -= 0.0004 * cs.w * (UNITY_NEAR_CLIP_VALUE < 0 ? -1 : 1);
                o.positionCS = v.color.a > 0.001 ? cs : float4(0, 0, -10, 1);
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return half4(_OutlineColor.rgb, 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ToonBody"
            Tags { "LightMode"="Universal2D" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalVS : TEXCOORD1;
                float3 viewDirVS : TEXCOORD2;
                float3 tangentVS : TEXCOORD3;
                float3 bitangentVS : TEXCOORD4;
                half4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.normalVS = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(v.normalOS));
                o.tangentVS = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldDir(v.tangentOS.xyz));
                o.bitangentVS = cross(o.normalVS, o.tangentVS) * (v.tangentOS.w * GetOddNegativeScale());
                float3 posVS = TransformWorldToView(posWS);
                // câmera ortográfica: a direção de visão é constante
                o.viewDirVS = unity_OrthoParams.w > 0.5 ? float3(0, 0, 1) : normalize(-posVS);
                o.color = v.color;
                return o;
            }

            half band(half x, half edge) { return smoothstep(edge - _BandSoftness, edge + _BandSoftness, x); }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Tint.rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv), _NormalStrength);
                float3 n = normalize(nTS.x * i.tangentVS + nTS.y * i.bitangentVS + nTS.z * normalize(i.normalVS));
                albedo *= lerp(1.0h, mask.g, _CavityStrength);
                float3 v = normalize(i.viewDirVS);
                float3 l = normalize(_LightDirVS.xyz);
                half ndl = dot(n, l);
                half gold = i.color.r;

                // 3 faixas: sombra (tingida), meio-tom e luz
                half lit = band(ndl, _MidStep);
                half mid = band(ndl, _ShadowStep);
                half3 shade = lerp(_ShadowColor.rgb * 0.92, _MidTone.xxx, mid);
                shade = lerp(shade, _LitBoost.xxx, lit);
                half3 color = albedo * shade;

                // hachura diagonal só na sombra
                float2 px = i.positionCS.xy;
                half hatch = step(frac((px.x + px.y) / _HatchSpacing), 0.32);
                color *= 1 - hatch * (1 - mid) * _HatchStrength * (1 - gold * 0.5);

                // quinas gastas e claras (curvatura), mais fortes do lado da luz
                color += albedo * mask.r * _EdgeLight * lerp(0.35h, 1.0h, mid);

                // metal desenhado: horizonte claro/escuro + ponto de luz duro
                half horizon = smoothstep(-0.04, 0.04, n.y + n.x * _HorizonTilt - 0.05);
                half3 metal = lerp(albedo * _MetalShade.rgb * 1.25, albedo * 1.12 + _MetalHighlight.rgb * 0.10, horizon);
                metal *= lerp(_ShadowColor.rgb * 1.1, half3(1, 1, 1), mid);
                float3 h = normalize(l + v);
                half specEdge = lerp(0.97h, _SpecSize, mask.b);
                half spec = smoothstep(specEdge - 0.03, specEdge + 0.03, dot(n, h)) * mask.b;
                metal += _MetalHighlight.rgb * spec * _SpecStrength;
                metal += albedo * mask.r * _EdgeLight * 0.6;
                color = lerp(color, metal, gold);
                color += _MetalHighlight.rgb * spec * _SpecStrength * 0.3 * (1 - gold);   // brilho do esmalte e do couro

                // rim do lado da luz
                half fres = 1 - saturate(dot(n, v));
                half rim = smoothstep(_RimStep - 0.03, _RimStep + 0.03, fres) * saturate(dot(n.xy, l.xy) * 1.5 + 0.35);
                color += _RimColor.rgb * rim * _RimStrength * lerp(0.6, 1.0, gold);

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
