Shader "NightShift/CafeToon"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.55, 0.48, 0.42, 1)
        _ShadowColor("Shadow Tint", Color) = (0.05, 0.07, 0.12, 1)
        _RimColor("Rim Color", Color) = (0.95, 0.55, 0.35, 0.22)
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 0)
        _BandMid("Mid Band Threshold", Range(0.0, 1.0)) = 0.55
        _BandLow("Low Band Threshold", Range(0.0, 1.0)) = 0.20
        _BandSmooth("Band Edge Smoothness", Range(0.005, 0.15)) = 0.05
        _RimPower("Rim Power", Range(1.0, 8.0)) = 3.2
        _GrainStrength("Surface Grain", Range(0.0, 0.15)) = 0.022
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _RimColor;
                half4 _EmissionColor;
                half  _BandMid;
                half  _BandLow;
                half  _BandSmooth;
                half  _RimPower;
                half  _GrainStrength;
            CBUFFER_END

            half Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Subtle world-space surface grit so walls/wood feel worn instead of flat plastic
                half grit = (Hash31(floor(IN.positionWS * 120.0)) - 0.5h) * _GrainStrength;
                half3 albedo = saturate(_BaseColor.rgb + grit);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndotl = saturate(dot(N, mainLight.direction));
                half litTerm = ndotl * lerp(0.18h, 1.0h, mainLight.shadowAttenuation);

                half band1 = smoothstep(_BandLow - _BandSmooth, _BandLow + _BandSmooth, litTerm);
                half band2 = smoothstep(_BandMid - _BandSmooth, _BandMid + _BandSmooth, litTerm);
                half toonRamp = band1 * 0.45h + band2 * 0.55h;

                half3 deepShadow = lerp(_ShadowColor.rgb, albedo * _ShadowColor.rgb * 1.15h, 0.5h);
                half3 litColor = lerp(deepShadow, albedo * mainLight.color, toonRamp * 0.65h);

                // Dramatic additional Spot & Point light pools (URP Forward & Forward+/Cluster compatible!)
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                    half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    half addNdotL = saturate(dot(N, addLight.direction));
                    half addBand = smoothstep(0.05h, 0.45h, addNdotL);
                    litColor += albedo * addLight.color * (addBand * atten * 0.62h);
                LIGHT_LOOP_END
                #endif

                // Low moody ambient so dark corners stay genuinely eerie
                half3 ambient = SampleSH(N) * albedo * 0.16h;
                litColor += ambient;

                // Subtle edge rim highlight
                half rim = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rimBand = smoothstep(0.45h, 0.60h, rim);
                litColor += _RimColor.rgb * (rimBand * _RimColor.a);

                litColor += _EmissionColor.rgb;
                litColor = MixFog(litColor, IN.fogFactor);

                return half4(litColor, _BaseColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToWorld(input.position.xyz).xyzz;
                output.positionCS = TransformWorldToHClip(input.position.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
