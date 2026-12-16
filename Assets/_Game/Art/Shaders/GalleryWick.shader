Shader "MyVrGame/GalleryWick"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+6" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _GalleryWick;
            struct Attr {float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary {float4 p:SV_POSITION;float3 w:TEXCOORD0;half3 n:TEXCOORD1;half y:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
            Vary Vert(Attr a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float y=a.uv.y;
                float tail=y*y;
                a.p.x += tail*(.0043*sin(_Time.y*16.4+y*1.1)+.0055*sin(_Time.y*7.1));
                a.p.z += tail*(.0043*sin(_Time.y*9.3+y*.8));
                a.p.y *= .84+.18*_GalleryWick.w+.023*sin(_Time.y*12.6);
                o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);
                o.n=half3(TransformObjectToWorldNormal(a.n));o.y=half(y);
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 d=half3(normalize(GetWorldSpaceViewDir(i.w)));
                half face=saturate(dot(normalize(i.n),d));
                half source=smoothstep(.07h,.28h,i.y)*(1.0h-smoothstep(.54h,.98h,i.y));
                half3 edge=lerp(half3(.26h,.28h,.66h),half3(.93h,.31h,.053h),smoothstep(.04h,.23h,i.y));
                half3 fire=lerp(edge,half3(1.1h,.87h,.51h),source*smoothstep(.19h,.89h,face));
                fire=lerp(fire,half3(1.17h,1.0h,.77h),source*smoothstep(.71h,.995h,face)*.72h);
                return half4(fire*max(.76h,half(_GalleryWick.w)),1);
            }
            ENDHLSL
        }
    }
}
