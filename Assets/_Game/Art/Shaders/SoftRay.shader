Shader "MyVrGame/SoftRay"
{
    Properties
    {
        _BaseColor ("Scattering tint and strength", Color) = (1, 0.85, 0.5, 0.3)
        _LengthFade ("Fade toward the far end (0 = none)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Optical cue"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _LengthFade;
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
                half along : TEXCOORD2;
                half3 axisWS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.axisWS = half3(TransformObjectToWorldDir(float3(0, 1, 0)));
                output.along = half(input.uv.y);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 view = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));
                // Measure across the shaft so looking along the beam does not dim its core.
                half3 across = view - input.axisWS * dot(view, input.axisWS);
                half radial = saturate(dot(across, normalize(input.normalWS)) * rsqrt(max(dot(across, across), 0.01h)));
                half capsule = smoothstep(0.0h, 0.06h, input.along) * (1.0h - smoothstep(0.94h, 1.0h, input.along));
                half fade = 1.0h - _LengthFade * input.along;
                return half4(_BaseColor.rgb, _BaseColor.a * radial * radial * (1.0h + 0.55h * pow(radial, 8.0h)) * capsule * fade);
            }
            ENDHLSL
        }
    }
}
