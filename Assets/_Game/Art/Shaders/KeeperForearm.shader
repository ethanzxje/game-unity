Shader "MyVrGame/KeeperForearm"
{
    SubShader
    {
        // Draw over the hull before its depth-only water mask at 2440 hides wrists below the gunwale.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+400" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attr { float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; half4 color:COLOR; float3 localMM:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Vary Vert(Attr v)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToHClip(v.p);
                o.localMM = v.p * 1000;
                half3 n = TransformObjectToWorldNormal(v.n);
                Light sun = GetMainLight();
                half3 direct = sun.color * saturate(dot(n,sun.direction));
                half3 light = max(SampleSH(n), .16h) + direct;
                // Keep exposed skin in the same shadow as the adjoining wrist in the desk interior.
                if (v.uv.x < .15) light = max(SampleSH(n), .046h) + .22h * direct;
                half3 pigment = v.uv.x < .15 ? half3(.33,.18,.124) : v.uv.x < .5 ? half3(.018,.029,.039) :
                    v.uv.x < .85 ? half3(.103,.158,.172) : half3(.036,.069,.085);
                o.color = half4(pigment * light, v.uv.y);
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // Keep the fade fixed to the fabric in both eyes. Gaps leave depth clear for sky and water.
                if (i.color.a > .77h)
                {
                    float coverage = frac(dot(floor(i.localMM), float3(.754878, .569840, .381966)));
                    clip(coverage - smoothstep(.77h, 1.0h, i.color.a));
                }
                return half4(i.color.rgb, 1);
            }
            ENDHLSL
        }
    }
}
