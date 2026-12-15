Shader "NightShift/CafeSkybox"
{
    Properties
    {
        _TopColor("Top Sky Color", Color) = (0.05, 0.08, 0.14, 1)
        _HorizonColor("Horizon Color", Color) = (0.11, 0.16, 0.25, 1)
        _BottomColor("Ground Bounce Color", Color) = (0.08, 0.06, 0.07, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirWS);
                half y = d.y;
                half3 upper = lerp(_HorizonColor.rgb, _TopColor.rgb, saturate(y * 1.6h));
                half3 lower = lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-y * 2.0h));
                half3 col = y >= 0.0h ? upper : lower;
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
