Shader "MyVrGame/GallerySea"
{
    Properties
    {
        _BaseColor ("Deep coastal water",Color)=(.114,.235,.294,1)
        _Night ("Nightfall", Range(0,1)) = 0
        [NoScaleOffset] _Bathymetry ("Sea1 depth and shore",2D)="white"{}
        _BathymetryRect ("Atlas minimum, inverse size, depth",Vector)=(-96,-96,.005208333,26)
        [NoScaleOffset] _RippleA ("Sea1 wide slopes", 2DArray)=""{}
        _RippleAParams ("Scale, slope, frames, Hz",Vector)=(.18868,.155,96,16)
        [NoScaleOffset] _ShowcaseSky ("Sea1 sunless sky", Cube)=""{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+21" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Sea1Grade.hlsl"
            TEXTURE2D(_Bathymetry);
            TEXTURECUBE(_ShowcaseSky); SAMPLER(sampler_ShowcaseSky);
            float _WaterTime;
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Night;
                float4 _BathymetryRect;
                float4 _RippleAParams;
            CBUFFER_END
            #include "Sea1Surface.hlsl"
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
                float2 p=CoastPosition(i.w).xz;
                float2 uv=(p-_BathymetryRect.xy)*_BathymetryRect.z;
                float2 atlas=SAMPLE_TEXTURE2D(_Bathymetry,sampler_LinearClamp,uv).rg;
                // Outside the surveyed square the water is deep. Clamping would stretch the last beach to infinity.
                float border=max(abs(uv.x-.5),abs(uv.y-.5));
                atlas=lerp(atlas,1.0,smoothstep(.48,.5,border));
                float depth=atlas.r*atlas.r*_BathymetryRect.w;
                float shore=atlas.g*atlas.g*30.0;
                float footprint=max(length(ddx(p)),length(ddy(p)));
                float keep=1.0-smoothstep(.12,.76,footprint);
                float group,crossGroup,phase;
                half2 wide=WideRipples(p,_WaterTime,group,crossGroup,phase);
                float2 slope=Rotate(wide,float2(WideDirection.x,-WideDirection.y))*keep;
                float3 n=normalize(float3(-slope.x,1,-slope.y));
                float3 v=normalize(CoastDirection(GetWorldSpaceViewDir(i.w)));
                half fresnel=half(min(SHOWCASE_FRESNEL_CAP,ShowcaseFresnel(dot(v,n),.0097-.0024*keep*keep)));
                float3 ray=reflect(-v,n);
                ray.y=max(.015,ray.y);
                half3 env=SAMPLE_TEXTURECUBE_LOD(_ShowcaseSky,sampler_ShowcaseSky,ray,4.5-keep).rgb;
                half shelf=half(1.0-smoothstep(.7,9.0,depth));
                half3 body=lerp(_BaseColor.rgb,half3(.044h,.146h,.148h),shelf);
                body*=half(1.0+keep*(.07*group+.045*crossGroup));
                Light sun=GetMainLight();
                half fleck=half(pow(saturate(dot(n,normalize(v+CoastDirection(sun.direction)))),90)
                    *(.042+.07*keep)*saturate(.57+.25*group+.18*crossGroup));
                half3 color=lerp(body,env,fresnel);
                half foam=half((1.0-smoothstep(.10,.89,shore))*(.27+.12*group)*keep);
                color=lerp(color,half3(.64h,.74h,.73h),foam);
                // The baked sky contains daylight. The moving glint already follows the main light.
                color*=lerp(half3(1,1,1),half3(.065h,.13h,.32h),_Night);
                color+=fleck*sun.color*(1.0h-foam);
                return half4(MixFog(Sea1Grade(color),i.fog),1);
            }
            ENDHLSL
        }
    }
}
