Shader "MyVrGame/GalleryContact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-32" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attr{float3 p:POSITION; float2 uv:TEXCOORD0; half4 weight:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 p:SV_POSITION; half2 uv:TEXCOORD0; half weight:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
            Vary Vert(Attr a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=TransformObjectToHClip(a.p);o.uv=half2(a.uv);o.weight=a.weight.r;
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                half d=saturate(dot(i.uv,i.uv));
                half a=(1-d)*(1-d)*i.weight;
                return half4(.031h,.025h,.020h,a);
            }
            ENDHLSL
        }
    }
}
