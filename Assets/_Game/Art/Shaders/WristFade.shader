Shader "MyVrGame/WristFade"
{
    Properties { _BaseColor ("Wool", Color) = (.245,.37,.395,1) }
    SubShader
    {
        // Draw over the hull before its depth-only water mask at 2440 hides wrists below the gunwale.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+400" "RenderType"="Opaque" }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attr { float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; half3 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Vary Vert(Attr v)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                half3 n = TransformObjectToWorldNormal(v.n);
                Light sun = GetMainLight();
                // A woven selvedge on the rolled edge. Shade the closed end without cutting holes in it.
                half depth = v.uv.y;
                half seam = saturate(1.0h - abs(depth - .24h) * 12.0h);
                half3 wool = lerp(_BaseColor.rgb, half3(.34h,.235h,.118h), seam);
                half fold = smoothstep(.62h, 1.0h, depth);
                half3 direct = sun.color * saturate(dot(n, sun.direction) * .78h + .12h);
                o.color = wool * (max(SampleSH(n), .23h) + direct * (1.0h - fold)) * (1.0h - .52h * fold);
                o.p = TransformObjectToHClip(v.p);
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(i.color, 1.0h);
            }
            ENDHLSL
        }
    }
}
