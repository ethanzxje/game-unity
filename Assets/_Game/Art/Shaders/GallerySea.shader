Shader "MyVrGame/GallerySea"
{
    Properties { _BaseColor ("Deep coastal water",Color)=(.09,.22,.29,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+21" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attr{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 p:SV_POSITION;float3 w:TEXCOORD0;half fog:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            Vary Vert(Attr a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=i.w.xz;
                float t=_Time.y;
                float footprint=max(length(ddx(p)),length(ddy(p)));
                float memory=1-smoothstep(.45,7.3,footprint);
                float packet=sin(dot(p,float2(.091,.168))-.21*t)*1.84+
                    sin(dot(p,float2(-.183,.071))+.17*t)*1.64;
                float a=dot(p,float2(.76,.35))+sin(dot(p,float2(-.27,.48))+.42*t)*1.18+packet-1.09*t;
                float b=dot(p,float2(-.59,.91))+sin(dot(p,float2(.22,.042))-.29*t)*1.26-packet*.74+1.50*t;
                float c=dot(p,float2(.21,-.31))-.62*t;
                float gain=.63+.28*sin(packet+c);
                float2 slope = gain*(.057*cos(a)*float2(.83,.56)+.049*cos(b)*float2(-.61,.68)+.031*cos(c)*float2(.27,-.91));
                float3 n=normalize(float3(slope.x*memory,1,slope.y*memory));
                float3 v=normalize(GetWorldSpaceViewDir(i.w));
                float graze=1-saturate(dot(v,n));
                half fresnel=half(.026+.62*pow(graze,4.8));
                half3 env=GlossyEnvironmentReflection(reflect(-v,n),i.w,.32h+half((1-memory)*.18),1.0h);
                half3 body=_BaseColor.rgb*half(.78+.10*memory*(.45+.25*sin(a)*cos(b)+.14*cos(c)));
                Light sun=GetMainLight();
                half fleck = half(pow(saturate(dot(n,normalize(v+sun.direction))),35)*memory*.09
                    *saturate(.51+.28*sin(a+.8*cos(b))+.21*cos(c)));
                half3 color=lerp(body,env*.58h,fresnel)+fleck*sun.color;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
