// Lagoon bed (sand and pebbles under the water, and the bank around it): albedo texture lit by the main light (with
// its shadows) + ambient SH, plus texture caustics in the shallows: one tileable caustic texture sampled twice at
// different scales / drifts, combined with min() (the bright network only where both agree, so it shimmers instead
// of sliding), faded in over the first few cm of water and out with depth, scaled by the sun on the bed. Seen
// through the alpha-blended water (MyVrGame/Water), which adds the absorption on top. No depth / opaque texture.
// Texture fetches per fragment: 3 (albedo, caustics x2) + the main light shadow map.
// Caustic drifts are n/600 tiles per second: they loop at the 600 s _WaterTime wrap (WaterTime.WrapSeconds).
Shader "MyVrGame/LagoonBed"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _CausticTex ("Caustics (R)", 2D) = "black" {}
        _CausticParams ("Caustics: tiles per m A, tiles per m B, strength, fade-out depth m", Vector) = (0.55, 0.83, 1.2, 2.5)
        _CausticDrift ("Drift (tiles/s, n/600): A u, A v, B u, B v", Vector) = (0.0333333, 0.0166667, -0.025, 0.0283333)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            Name "LagoonBedForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_CausticTex);

            // Globals pushed by WaterShaderParams (same names as WaterWaves.hlsl; not included here: no wave math).
            float _WaterTime;
            float _WaterLevel;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _CausticParams;
                float4 _CausticDrift;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = half(ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 positionWS = input.positionWS;
                half3 normalWS = normalize(input.normalWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(positionWS));
                half ndl = saturate(dot(normalWS, half3(mainLight.direction)));
                half3 sun = half3(mainLight.color) * (ndl * mainLight.shadowAttenuation);
                half3 ambient = max(half3(SampleSH(normalWS)), 0.0h);

                // Caustics: only under water; fade in over the first 5 cm (no caustics on the wet line) and out with
                // depth (focusing weakens and the water absorbs the network). Uniform control flow: implicit mips.
                float depth = _WaterLevel - positionWS.y;
                half under = half(saturate(depth / 0.05) * saturate(1.0 - depth / _CausticParams.w));
                float2 p = positionWS.xz;
                float2 uvA = p * _CausticParams.x + _CausticDrift.xy * _WaterTime;
                float2 uvB = float2(p.x * 0.6 - p.y * 0.8, p.x * 0.8 + p.y * 0.6) * _CausticParams.y + _CausticDrift.zw * _WaterTime;
                half cA = SAMPLE_TEXTURE2D(_CausticTex, sampler_TrilinearRepeat, uvA).r;
                half cB = SAMPLE_TEXTURE2D(_CausticTex, sampler_TrilinearRepeat, uvB).r;
                half caustic = min(cA, cB) * half(_CausticParams.z) * under;

                half3 color = albedo * (sun * (1.0h + caustic) + ambient);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
