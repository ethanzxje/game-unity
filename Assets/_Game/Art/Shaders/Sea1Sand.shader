Shader "MyVrGame/Sea1Sand"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Local sediment grain", 2D) = "gray" {}
        _BaseColor ("Land tint",Color) = (1,1,1,1)
        _CoastalMoon ("Night response", Range(0,1))=0
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = .5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "CoastalSand"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WaterWaves.hlsl"
            #include "Sea1Swell.hlsl"
            #include "Sea1Grade.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half _CoastalMoon;
                half4 _BaseColor;
                half _Cull;
                half _Cutoff;
            CBUFFER_END
            struct A
            {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 cs:SV_POSITION;
                float3 ws:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half fog:TEXCOORD2;
                float surfaceY:TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(a.vertex.xyz);
                o.cs=p.positionCS; o.ws=p.positionWS;
                o.normal=TransformObjectToWorldNormal(a.normal);
                o.fog=ComputeFogFactor(o.cs.z);
                o.surfaceY=_WorldToCoast._m33 > 0 ? -_WorldToCoast._m13 : Sea1SurfaceY(o.ws.xz,_WaterTime);
                return o;
            }
            half4 Frag(V v):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                float2 p=CoastPosition(v.ws).xz;
                // The same short and long visual surface that actually meets the sand; interpolated at beach
                // vertices rather than giving the whole beach a per-pixel swell loop.
                float above=v.ws.y-v.surfaceY;
                float bench=sin(dot(p,float2(.98,-1.18))+.7*sin(p.y*2.1));
                float wet=1.0-smoothstep(.012,.280+bench*.042,above);
                half3 grainSample=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p*1.42).rgb;
                half3 coarseSample=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,
                    float2(p.x*.78-p.y*.46,p.y*.82+p.x*.39)*.39).rgb;
                half grain=saturate((dot(grainSample,half3(.22h,.71h,.07h))-.065h)*4.55h);
                half coarse=saturate((dot(coarseSample,half3(.22h,.71h,.07h))-.045h)*3.17h);
                float basin=.5+.5*sin(dot(p,float2(-.58,.96))+.72*sin(p.x*1.3));
                half creek=half(smoothstep(.30,.74,.18+.43*coarse+.18*bench+.28*basin));
                half3 pale=lerp(half3(.58h,.463h,.317h),half3(.75h,.660h,.486h),coarse);
                half3 dry=pale*(.78h+.36h*grain)*(1.0h-.20h*creek);
                half3 sand=lerp(dry,dry*half3(.68h,.73h,.74h),half(wet));
                half3 n=normalize(v.normal);
                Light l=GetMainLight(TransformWorldToShadowCoord(v.ws));
                half sunlight=half(max(.0,dot(n,l.direction))*.71)*l.shadowAttenuation;
                half3 day=max(half3(SampleSH(n)),.21h);
                half3 moon=clamp(half3(SampleSH(n)),half3(.083h,.10h,.145h),half3(.136h,.164h,.236h));
                half3 irradiance=lerp(day,moon,_CoastalMoon)+l.color*sunlight;
                return half4(MixFog(sand*_BaseColor.rgb*irradiance,v.fog),1);
            }
            ENDHLSL
        }
    }
}
