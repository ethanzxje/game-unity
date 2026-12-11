// Depth-only lid over an open hull (bug: the water surface ran on through the boat and showed over its floor and the
// paddle in its holder). Drawn after the opaque scene (queue 2440: the boat, the paddle and the hands are already in the
// depth buffer, so they stay visible) and before the water (M_Water_Opaque 2490, M_Water 2990) and the flow markers
// (2450): it writes depth at the gunwale and no colour, so whatever lies on the water under the lid fails the depth test.
// Any view ray that crosses the lid from above ends on the inside of the hull, so nothing that should be seen is hidden.
// Limit: anything drawn after queue 2440 (transparent hands, particles, world-space UI) is hidden too when it lies
// inside the hull below the gunwale; give such things a queue below 2440.
// Cost: one small mesh, no colour write, no texture.
Shader "MyVrGame/BoatWaterMask"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+440" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            Name "BoatWaterMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return 0;
            }
            ENDHLSL
        }
    }
}
