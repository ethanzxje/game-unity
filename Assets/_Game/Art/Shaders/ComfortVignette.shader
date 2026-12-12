// Eye-locked comfort vignette for XR (single-pass instanced / multiview). The ring mesh carries only directions
// (position.xy) and a ring index (uv.x: 0 clear edge, 1 dark edge, 2 outside the view); the vertex stage builds the
// point in each eye's own view space at the ring's angle from the view axis and projects it with that eye's matrix,
// so the transform of the carrier object is ignored. Only the periphery is drawn (no full-screen pass).
Shader "MyVrGame/ComfortVignette"
{
    Properties
    {
        _Color ("Color", Color) = (0, 0, 0, 1)
        _Strength ("Strength", Range(0, 1)) = 0
        _ClearDegrees ("Clear up to (deg)", Float) = 40
        _DarkDegrees ("Dark from (deg)", Float) = 55
    }
    SubShader
    {
        // Below the screen fade (Overlay+100) so a fade always covers the vignette.
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay+50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ComfortVignette"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Strength;
                float _ClearDegrees;
                float _DarkDegrees;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half alpha : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float ring = input.uv.x;
                float degrees = ring < 0.5 ? _ClearDegrees : (ring < 1.5 ? _DarkDegrees : 85.0);
                float r = tan(radians(degrees));
                // Unity view space looks down -Z.
                float3 positionVS = float3(input.positionOS.xy * r, -1.0);
                output.positionCS = TransformWViewToHClip(positionVS);
                output.alpha = ring < 0.5 ? 0.0 : 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(_Color.rgb, _Color.a * input.alpha * _Strength);
            }
            ENDHLSL
        }
    }
}
