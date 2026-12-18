Shader "MyVrGame/LampRoomPrism"
{
    Properties { _BaseColor ("Glass tint", Color) = (.34,.60,.62,.84)
        [NoScaleOffset] _Wear ("Dust and hairlines", 2D) = "black" {}
        _Smoothness ("Polish", Range(0,1))=.98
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
            TEXTURE2D(_Wear); SAMPLER(sampler_Wear);
            CBUFFER_START(UnityPerMaterial)
              half4 _BaseColor;
              half _Smoothness;
              half _CoastalMoon;
            CBUFFER_END
            float4 _GalleryWick; // exact position, flame energy (0 when dark)
            struct Attr { float3 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Vary Vert(Attr a)
            {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(a.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=half3(TransformObjectToWorldNormal(a.n));
                // The spare rings lie in local YZ. Keep the marks fixed to the glass when picked up.
                o.uv=(a.p.yz + a.p.x*float2(.63,-.34))*5.0;
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n=normalize(i.n),v=half3(normalize(GetWorldSpaceViewDir(i.w)));
                half rim=pow(saturate(1.0h-dot(v,n)),2.6h);
                half wear=SAMPLE_TEXTURE2D(_Wear,sampler_Wear,i.uv).r;
                half3 r=reflect(-v,n);
                half roughness=saturate(1.0h-_Smoothness+wear*.48h);
                half3 sky=GlossyEnvironmentReflection(r,i.w,roughness,1.0h);
                half3 coolBias=lerp(half3(.067h,.124h,.128h),half3(.055h,.087h,.14h),_CoastalMoon);
                half3 reflectance=lerp(coolBias,sky,.46h+.14h*rim);
                Light sun=GetMainLight();
                half seam=pow(saturate(dot(r,sun.direction)),32.0h)*.09h;
                float3 delta=_GalleryWick.xyz-i.w;
                float d=dot(delta,delta);
                half3 fromWick=half3(delta*rsqrt(max(.008,d)));
                half prism=pow(saturate(abs(dot(n,fromWick))*.80h+
                    pow(saturate(dot(reflect(-fromWick,n),v)),8.0h)*.32h),4.0h);
                half warm=half(_GalleryWick.w/ max(.42,d+.26))*prism;
                // Keep the thickness visible over the sea without washing adjacent ribs into one bright band.
                half3 color=reflectance*.66h+seam*sun.color+_BaseColor.rgb*.12h
                    +half3(.72h,.96h,1.0h)*(rim*.19h+wear*.11h)
                    +half3(1.0h,.47h,.15h)*warm*.22h;
                half grip=saturate((_BaseColor.g-.60h)*3.3h);
                color+=half3(.15h,.163h,.161h)*grip;
                return half4(color,_BaseColor.a*saturate(.30h+.50h*rim+wear*.20h+seam*.27h+warm*.10h+grip*.10h));
            }
            ENDHLSL
        }
    }
}
