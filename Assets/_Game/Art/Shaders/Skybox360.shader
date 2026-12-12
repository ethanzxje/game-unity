// 360° video / still skybox (15-video-360.md "Playback in the game"): one equirectangular 2:1 mono texture (the
// VideoPlayer's RT_Video360, or a placeholder still) mapped onto the sky for both eyes. _Exposure fades it to black for
// the cuts. Latitude-longitude lookup with an explicit LOD 0 fetch, so the u wrap at the back seam has no mip seam.
// Yaw 0 of the video (its centre column) is world +Z, rotated by _Rotation (deg).
// Cost: 1 texture fetch, an atan2 and an asin per pixel; no loops, no discard.
Shader "MyVrGame/Skybox360"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Equirect 2:1 (RT_Video360 or still)", 2D) = "black" {}
        _Exposure("Exposure", Range(0, 2)) = 1
        _Rotation("Rotation (deg)", Range(0, 360)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Sky360"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half _Exposure;
                float _Rotation;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float s, c;
                sincos(radians(_Rotation), s, c);
                float3 p = input.positionOS.xyz;
                output.dir = float3(c * p.x - s * p.z, p.y, s * p.x + c * p.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d = normalize(input.dir);
                float2 uv = float2(atan2(d.x, d.z) * (0.5 * INV_PI) + 0.5, asin(clamp(d.y, -1.0, 1.0)) * INV_PI + 0.5);
                half3 color = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb;
                return half4(color * _Exposure, 1.0h);
            }
            ENDHLSL
        }
    }
}
