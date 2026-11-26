Shader "ElectroLab/VR/FrostedGlassUI"
{
    Properties
    {
        _BaseColor ("Base Glass Color", Color) = (0.04, 0.09, 0.18, 0.88)
        _RimColor ("Rim Glow Color", Color) = (0.0, 0.92, 1.0, 1.0)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.5
        _RimIntensity ("Rim Intensity", Range(0.0, 3.0)) = 1.3
        _BorderGlowColor ("Border Glow Color", Color) = (0.0, 0.95, 1.0, 1.0)
        _BorderWidth ("Border Width", Range(0.001, 0.2)) = 0.03
        _BorderIntensity ("Border Intensity", Range(0.0, 4.0)) = 1.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _RimColor;
                float _RimPower;
                float _RimIntensity;
                float4 _BorderGlowColor;
                float _BorderWidth;
                float _BorderIntensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = input.uv;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);

                float NdotV = saturate(dot(normalWS, viewDirWS));
                float fresnel = pow(1.0 - NdotV, _RimPower) * _RimIntensity;
                half3 rimLight = _RimColor.rgb * fresnel;

                float2 uvDist = abs(input.uv - 0.5) * 2.0;
                float edgeDist = max(uvDist.x, uvDist.y);
                float borderFactor = smoothstep(1.0 - _BorderWidth, 1.0, edgeDist);
                half3 borderLight = _BorderGlowColor.rgb * borderFactor * _BorderIntensity;

                half3 baseCol = _BaseColor.rgb + rimLight + borderLight;
                float alpha = saturate(_BaseColor.a + fresnel * 0.4 + borderFactor * 0.5);

                return half4(baseCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}