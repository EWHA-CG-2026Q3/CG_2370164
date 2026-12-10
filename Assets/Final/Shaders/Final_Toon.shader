Shader "CG/Final_Toon"
{
    // [Final] Lighting 2: Half Lambert + toon steps (step count from a value) + shadow color for the dark side
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.55, 0.35, 0.2, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowColor ("Shadow Color", Color) = (0.25, 0.2, 0.45, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.35
        _Steps ("Steps", Range(2, 8)) = 3
        _SpecColor ("Highlight Color", Color) = (1, 0.9, 0.75, 1)
        _Shininess ("Shininess", Range(1, 256)) = 48
        _SpecSize ("Highlight Size", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _ShadowColor;
                float _Ambient;
                float _Steps;
                float4 _SpecColor;
                float _Shininess;
                float _SpecSize;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // one light: Half Lambert -> quantized into _Steps bands, plus a hard-edged highlight
            float3 ToonLight(Light light, float3 N, float3 V, float3 albedo)
            {
                float halfLambert = dot(N, light.direction) * 0.5 + 0.5;    // -1..1 -> 0..1, back side is not fully black
                float energy = saturate(halfLambert * halfLambert * light.distanceAttenuation);
                float band = floor(energy * _Steps) / (_Steps - 1);          // number of bands comes from _Steps
                band = saturate(band);

                float3 H = normalize(light.direction + V);
                float spec = pow(max(0, dot(N, H)), _Shininess);
                spec = step(1 - _SpecSize, spec) * step(0.001, band);        // toon highlight: on or off

                return (albedo * band + _SpecColor.rgb * spec) * light.color;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - input.positionWS);
                float3 albedo = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;

                // dark side gets its own color (shadow color), lit side gets the light
                float3 color = albedo * _ShadowColor.rgb * _Ambient;

                color += ToonLight(GetMainLight(), N, V, albedo);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    color += ToonLight(light, N, V, albedo);
                LIGHT_LOOP_END

                return float4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }
}
