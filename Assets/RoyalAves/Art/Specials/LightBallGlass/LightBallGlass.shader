Shader "RoyalAves/Light Ball Glass"
{
    Properties
    {
        _Pearl ("Pearl core", Color) = (1, 1, 0.99, 1)
        _Rose ("Rose", Color) = (1, 0.06, 0.55, 1)
        _Cyan ("Cyan", Color) = (0.01, 0.79, 0.91, 1)
        _Yellow ("Yellow", Color) = (1, 0.85, 0.06, 1)
        _Violet ("Violet glass", Color) = (0.31, 0.23, 0.82, 1)
        _KeyDirection ("Key light direction (world)", Vector) = (-0.58, 0.90, -0.53, 0)
        _Reflection ("Polished reflection", Range(0, 1)) = 0.93
        _CoreIntensity ("Core intensity", Range(0, 1)) = 0.92
        _RimStrength ("Glass rim", Range(0, 1)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            CBUFFER_START(UnityPerMaterial)
                float4 _Pearl, _Rose, _Cyan, _Yellow, _Violet, _KeyDirection;
                float _Reflection, _CoreIntensity, _RimStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 directionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.directionOS = input.positionOS.xyz;
                output.positionWS = mul(unity_ObjectToWorld, input.positionOS).xyz;
                output.normalWS = UnityObjectToWorldNormal(input.normalOS);
                return output;
            }

            float Lobe(float3 direction, float3 center, float sharpness)
            {
                return exp2(sharpness * (dot(direction, normalize(center)) - 1.0));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The pigment lives on the sphere in object space. The lobes continue across the back and have no UV seam.
                float3 direction = normalize(input.directionOS);
                float3 pigment = normalize(direction + 0.12 * float3(
                    sin(5.2 * direction.y + 2.1 * direction.z),
                    sin(4.3 * direction.z - 3.3 * direction.x),
                    sin(3.7 * direction.x - 2.9 * direction.y)));
                float rose = Lobe(pigment, float3(0.46, 0.56, -0.70), 5.6)
                           + Lobe(pigment, float3(-0.60, 0.30, 0.74), 5.5);
                float cyan = Lobe(pigment, float3(-0.67, -0.26, -0.70), 5.7)
                           + Lobe(pigment, float3(0.47, 0.49, 0.74), 5.5);
                float yellow = Lobe(pigment, float3(0.52, -0.47, -0.71), 6.3)
                             + Lobe(pigment, float3(0.20, -0.77, 0.61), 6.4);
                float3 pigments = pow(float3(rose, cyan, yellow), 1.65);
                float violet = 0.07 + 0.50 * Lobe(direction, float3(-0.06, -0.96, -0.28), 11.0);
                float3 color = (violet * _Violet.rgb + pigments.x * _Rose.rgb + pigments.y * _Cyan.rgb + pigments.z * _Yellow.rgb)
                             / (violet + pigments.x + pigments.y + pigments.z);

                // View-dependent shading suggests pigment under polished glass without a transparent pass.
                float3 normal = normalize(input.normalWS);
                float3 view = unity_OrthoParams.w > 0.5
                    ? normalize(UNITY_MATRIX_V[2].xyz)
                    : normalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float3 key = normalize(_KeyDirection.xyz + float3(0, 0, -0.0001));
                float facing = saturate(dot(normal, view));
                float keyFacing = dot(normal, key) * 0.5 + 0.5;
                color *= lerp(0.87, 1.07, keyFacing);

                float swirl = sin(12.0 * pigment.y + 5.0 * pigment.x * pigment.z + 2.0 * pigment.z);
                float depth = facing * facing;
                float vein = smoothstep(0.76, 1.0, swirl) * depth;
                float core = smoothstep(0.53, 1.0, facing);
                color = lerp(color, _Pearl.rgb, saturate((core * core * 0.94 + depth * 0.10 + vein * 0.08) * _CoreIntensity));

                float glassEdge = (1.0 - smoothstep(0.04, 0.71, facing)) * _RimStrength;
                float3 edgeColor = lerp(_Violet.rgb, float3(0.38, 0.56, 1.0), saturate(normal.x * -0.38 + normal.y * 0.25 + 0.28));
                color = lerp(color, edgeColor, glassEdge);
                float glint = smoothstep(0.02, 0.13, facing) * (1.0 - smoothstep(0.13, 0.39, facing));
                float bounce = smoothstep(0.32, 0.92, dot(normal.xy, float2(0.46, -0.89)));
                float edgeReflection = glint * (0.22 * smoothstep(0.36, 0.87, keyFacing) + 0.38 * bounce);
                color = lerp(color, float3(0.73, 0.83, 1.0), edgeReflection * _RimStrength);

                // The flattened key light gives a broad studio reflection across the upper-left shoulder.
                float3 halfVector = normalize(key + view + float3(0, 0.0001, 0));
                float3 tangentHint = float3(0.86, 0.51, 0.03);
                float3 tangent = tangentHint - halfVector * dot(halfVector, tangentHint);
                tangent *= rsqrt(max(dot(tangent, tangent), 0.0001));
                float3 bitangent = cross(halfVector, tangent);
                float tangentOffset = dot(normal, tangent) / 0.35;
                float bitangentOffset = dot(normal, bitangent) / 0.135;
                float ellipse = tangentOffset * tangentOffset + bitangentOffset * bitangentOffset;
                float reflection = (1.0 - smoothstep(0.48, 1.25, ellipse)) * smoothstep(0.35, 0.85, dot(normal, halfVector));
                reflection *= smoothstep(-0.98, -0.65, dot(key, view));
                color = lerp(color, float3(1.0, 0.98, 1.0), reflection * _Reflection);
                return half4(saturate(color), 1.0);
            }
            ENDCG
        }
    }
}
