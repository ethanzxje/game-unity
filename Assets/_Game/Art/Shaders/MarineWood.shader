// Scene-local timber finishes. Geometry, original UV0 and collision do not move.
Shader "MyVrGame/MarineWood"
{
    Properties
    {
        _HistoricMap("Existing board colors / markings",2D)="white"{}
        [NoScaleOffset] _WoodColor("Longitudinal timber albedo",2D)="gray"{}
        [NoScaleOffset] _WoodData("Height, roughness and cracks (linear)",2D)="gray"{}
        _WoodMode("1 boat; 2 authored board UV; 3 allocated pier frame",Float)=2
        _WoodProfile("Original base, vertex pigment, wetness, relief",Vector)=(.30,.6,.3,.12)
        _FrameX("Object to timber frame X",Vector)=(1,0,0,0)
        _FrameY("Object to timber frame Y",Vector)=(0,1,0,0)
        _FrameZ("Object to timber frame Z",Vector)=(0,0,1,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
        Pass
        {
            Name "WeatheredTimber"
            Tags {"LightMode"="UniversalForward"}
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
            TEXTURE2D(_HistoricMap); SAMPLER(sampler_HistoricMap);
            TEXTURE2D(_WoodColor); SAMPLER(sampler_WoodColor);
            TEXTURE2D(_WoodData); SAMPLER(sampler_WoodData);
            CBUFFER_START(UnityPerMaterial)
                float4 _HistoricMap_ST, _FrameX, _FrameY, _FrameZ;
                half4 _WoodProfile;
                half _WoodMode;
            CBUFFER_END
            struct A
            {
                float3 p:POSITION; half3 n:NORMAL; float2 uv:TEXCOORD0; half4 paint:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1;
                float2 uv:TEXCOORD2; float3 timber:TEXCOORD3; half3 face:TEXCOORD4;
                half4 paint:TEXCOORD5; half fog:TEXCOORD6; UNITY_VERTEX_OUTPUT_STEREO
            };
            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(a.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(a.n);
                o.uv=a.uv;o.paint=a.paint;
                float4 local=float4(a.p,1.0);
                o.timber=float3(dot(local,_FrameX),dot(local,_FrameY),dot(local,_FrameZ));
                o.face=normalize(half3(dot(a.n,_FrameX.xyz),dot(a.n,_FrameY.xyz),dot(a.n,_FrameZ.xyz)));
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }

            half3 TimberNormal(float3 w,half3 n,float h)
            {
                float3 sx=ddx(w),sy=ddy(w);
                float3 r1=cross(sy,n),r2=cross(n,sx);
                float det=dot(sx,r1);
                float3 gradient=sign(det)*(ddx(h)*r1+ddy(h)*r2)/max(.00001,abs(det));
                gradient*=min(1.0,.37*rsqrt(max(.0001,dot(gradient,gradient))));
                return half3(normalize(float3(n)-gradient));
            }

            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.uv;
                half3 n=normalize(i.n);
                float3 p=i.timber;
                half3 face=abs(normalize(i.face));
                half endGrain=0;
                half gunwale=0;
                if(_WoodMode<1.5h)
                {
                    // Retain the old atlas for actual plank seams. Fine grain follows the built
                    // transverse foredeck/thwarts; lower boards, gunwales and sides run stem to stern.
                    // Width tapers at the bow and stern. Keep wood on the curved rail
                    // running fore-aft even where its upper bevel turns toward the sky.
                    float front=saturate(p.z/1.82),aft=saturate(-p.z/1.56);
                    float rim=.662-.54*front*front*front-.34*aft*aft;
                    gunwale=half(smoothstep(rim-.16,rim-.047,abs(p.x)));
                    bool transverse=((face.y>.66h && p.y>.25)
                        || (face.z>.83h && p.y>.27 && p.z>.60)) && gunwale<.38h;
                    if(transverse)
                    {
                        uv=float2((p.z+.13*p.y)*2.5,p.x*.5);
                        endGrain=face.x;
                    }
                    else
                    {
                        uv=float2((p.x+.71*p.y)*2.5,p.z*.5);
                        endGrain=face.z*.44h;
                    }
                }
                else if(_WoodMode>2.5h)
                {
                    // Actual jetty decking is cut across the traversed lane, the piles stand vertically.
                    if(face.y>.61h) uv=float2(p.z*2.5,p.x*.5);
                    else if(p.y<.46)
                        uv=float2((p.x+p.z*.91)*2.5,p.y*.5);
                    else
                        uv=float2(p.y*2.5,(p.x+1.36*p.z)*.5);
                }
                float board=(_WoodMode>1.5h && _WoodMode<2.5h)?0.0:.61*sin(p.z*2.47)+.26*sin(p.x*5.2);
                uv+=float2(.11*board,.37*board);
                half3 timber=SAMPLE_TEXTURE2D_BIAS(_WoodColor,sampler_WoodColor,uv,.28).rgb;
                half3 surface=SAMPLE_TEXTURE2D_BIAS(_WoodData,sampler_WoodData,uv,.64).rgb;
                half3 original=half3(0.48,0.34,0.23);
                [branch] if(_WoodProfile.x>.005h)
                    original=SAMPLE_TEXTURE2D(_HistoricMap,sampler_HistoricMap, i.uv*_HistoricMap_ST.xy+_HistoricMap_ST.zw).rgb;

                half recess=smoothstep(.06h,.49h,surface.b);
                half wet=_WoodProfile.z*(1.0h-half(smoothstep(.08,.54,i.w.y + .16*(float(surface.r)-.5))));
                half roughness=clamp(.42h+surface.g*.49h-wet*.17h+recess*.11h,.48h,.91h);
                half oldFinish=lerp(_WoodProfile.x,.79h,gunwale*.90h);
                half3 albedo=lerp(timber*half3(1.02h,.97h,.91h),original,oldFinish);
                // Apply the real per-piece colours only to the authored hamlet and boardwalk.
                half3 tint=clamp(i.paint.rgb*2.55h,half3(.18h,.18h,.17h),half3(1.32h,1.29h,1.27h));
                albedo*=lerp(half3(1,1,1),tint,_WoodProfile.y);
                albedo *= (1.0h-recess*.38h)*(1.0h-endGrain*.18h);
                albedo*=lerp(half3(1,1,1),half3(.55h,.64h,.69h),wet);
                float px=max(length(ddx(i.w)),length(ddy(i.w)));
                float bump=_WoodProfile.w*(1.0-smoothstep(.017,.105,px))*lerp(1.0,.32,float(gunwale))
                    *(float(surface.r)-.14*float(recess));
                n=TimberNormal(i.w,n,bump);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
                half lambert=saturate(dot(n,sun.direction));
                half3 sh=clamp(half3(SampleSH(n)),half3(.20h,.244h,.279h),half3(.54h,.59h,.63h));
                half3 result=albedo*(sh+sun.color*lambert*sun.shadowAttenuation*.89h);
                half3 v=normalize(GetWorldSpaceViewDir(i.w));
                half nv=saturate(dot(n,v));
                half nh=saturate(dot(n,normalize(v+sun.direction)));
                half soft=pow(nh,lerp(58.0h,10.0h,roughness));
                half grazing=(1.0h-nv);
                grazing*=grazing;
                result+=sun.color*soft*lambert*sun.shadowAttenuation*(.012h+(1.0h-roughness)*.023h+wet*.016h)*(.83h+.17h*grazing);
                return half4(MixFog(result,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
