Shader "MyVrGame/LanternFlame"
{
    Properties
    {
        _BaseMap("Eight flame frames", 2D) = "white" {}
        _Intensity("Emission", Float) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half _Intensity;
            CBUFFER_END
            struct Attr { float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Vary Vert(Attr v)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float frame = floor(frac(_Time.y * 1.5) * 8);
                // LN_Flame_Mesh is 30 mm tall with its origin at the wick.
                float height = saturate(v.p.z / .03);
                o.uv = float2((frame + .5 + clamp(v.p.y * 90, -.46, .46)) / 8, height);
                v.p.y += .003 * sin(frame * 2.3562) * height * height;
                o.p = TransformObjectToHClip(v.p);
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(_Intensity * SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb,1);
            }
            ENDHLSL
        }
    }
}
