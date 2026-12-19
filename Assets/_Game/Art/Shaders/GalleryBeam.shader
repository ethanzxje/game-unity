Shader "MyVrGame/GalleryBeam"
{
    Properties
    {
        _BaseColor ("Scattered light", Color) = (1,.86,.57,.08)
        [NoScaleOffset] _BaseMap ("Distance fade", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One, Zero One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            float4 _GalleryWick;
            struct Attr { float3 p:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; float3 beam:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Vary Vert(Attr a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 lamp = TransformObjectToWorld(float3(0,0,0));
                float3 offset = TransformObjectToWorld(a.p) - lamp;
                // The beam stretches out to the sail. Keep the near ring fixed at the lens.
                offset *= lerp(length(a.p) / length(offset), 1.0, a.uv.y);
                o.p = TransformWorldToHClip(lamp + offset);

                float3 axis = TransformObjectToWorldDir(float3(0,0,1));
                float3 radial = TransformObjectToWorldDir(float3(a.p.xy,0));
                float3 eye = GetCameraPositionWS() - lamp;
                float along = dot(eye, axis);
                float across = length(eye - along * axis);
                // Both shells taper to a virtual apex one metre behind the wick.
                float spread = (along + 1.0) * length(a.p.xy) / (a.p.z + 1.0);
                float chord = (spread - dot(radial, eye)) / max(.001, across + abs(spread));
                o.beam = float3(chord, a.uv.y, dot(offset,axis));
                return o;
            }

            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half path = saturate(i.beam.x);
                half core = path * path;
                half fade = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,float2(.5,i.beam.y)).a;
                half lens = smoothstep(.18h,.78h,half(i.beam.z));
                half energy = lerp(.75h,1.0h,half(_GalleryWick.w));
                half scatter = core * (.55h + .95h * core) * lens * fade / (1.0h + 3.0h * half(i.beam.y));
                return half4(_BaseColor.rgb, _BaseColor.a * scatter * energy);
            }
            ENDHLSL
        }
    }
}
