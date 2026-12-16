Shader "MyVrGame/LampRoomPrism"
{
    Properties { _BaseColor ("Clear green glass", Color) = (.64,.77,.73,1)
        _CoastalMoon ("Moonlit glass", Range(0,1))=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-18" "RenderType"="Transparent" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
            CBUFFER_START(UnityPerMaterial)
              half4 _BaseColor;
              half _CoastalMoon;
            CBUFFER_END
            float4 _GalleryWick; // exact position, flame energy (0 when dark)
            struct Attr { float3 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Vary Vert(Attr a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(a.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=half3(TransformObjectToWorldNormal(a.n));
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n=normalize(i.n),v=half3(normalize(GetWorldSpaceViewDir(i.w)));
                half rim=pow(saturate(1.0h-dot(v,n)),3.0h);
                half3 r=reflect(-v,n);
                half3 sky=GlossyEnvironmentReflection(r,i.w,.32h,1.0h);
                half3 coolBias=lerp(half3(.157h,.24h,.23h),half3(.075h,.111h,.176h),_CoastalMoon);
                half3 reflectance=lerp(coolBias,sky,.58h);
                Light sun=GetMainLight();
                half seam=pow(saturate(dot(r,sun.direction)),27.0h)*.17h;
                float3 delta=_GalleryWick.xyz-i.w;
                float d=dot(delta,delta);
                half3 fromWick=half3(delta*rsqrt(max(.008,d)));
                half prism=pow(saturate(abs(dot(n,fromWick))*.80h+
                    pow(saturate(dot(reflect(-fromWick,n),v)),8.0h)*.32h),4.0h);
                half warm=half(_GalleryWick.w/ max(.42,d+.26))*prism;
                half3 tint=lerp(half3(.24h,.34h,.31h),_BaseColor.rgb,.15h);
                half3 color=(reflectance+seam*sun.color)*(.76h+rim*.20h)+tint*.14h
                    +half3(1.0h,.47h,.15h)*warm*.46h;
                half grip=saturate((_BaseColor.g-.77h)*2.6h);
                color+=half3(.15h,.163h,.161h)*grip;
                return half4(color,saturate(.071h+.47h*rim+seam*.12h+warm*.16h+grip*.043h));
            }
            ENDHLSL
        }
    }
}
