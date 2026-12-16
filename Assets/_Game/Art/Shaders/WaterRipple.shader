Shader "MyVrGame/WaterRipple"
{
    // Expanding ring ripples on the water (paddle entry / pull, boat wake, props): one dynamic mesh of world-space
    // quads (WaterRipples), one draw call. uv = quad coords -1..1, uv2 = age, strength, blade breakup (each 0..1).
    // Alpha-blended, unlit, a thin light ring with a soft dark trough inside; fades out over the life (1.5 s).
    // Defaults toned down ~40 % (user feedback 2026-12-12); PaddleFeedbackBuilder sets the same values on M_WaterRipple.
    // No depth or opaque texture (04-art-direction.md: ripple decals instead of intersection effects).
    Properties
    {
        _Color ("Ring color", Color) = (0.74, 0.83, 0.79, 1)
        _Trough ("Trough color", Color) = (0.07, 0.24, 0.25, 1)
        _Shape ("x = ring width, y = max alpha, z = trough alpha", Vector) = (0.075, 0.33, 0.11, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WaterWaves.hlsl"
            #include "Sea1Swell.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Trough;
                half4 _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 life : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 life : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                if (_Sea1SwellActive > .5 && IN.life.y > 0.0)
                {
                    ws.y += Sea1SurfaceY(ws.xz,_WaterTime);
                }
                OUT.positionCS = TransformWorldToHClip(ws);
                OUT.uv = IN.uv;
                OUT.life = IN.life;
                OUT.fogFactor = half(ComputeFogFactor(OUT.positionCS.z));
                return OUT;
            }

            float SoftBand(float dist,float centre,float width)
            {
                float dx=abs(dist-centre);
                return 1.0-smoothstep(width*.32,width,dx);
            }

            half4 BladeTrace(float2 uv,float age,float energy,half shape,half fog)
            {
                float x=uv.x, y=uv.y;
                float aa=clamp(fwidth(x)+fwidth(y),.014,.105);
                float2 xy=float2(x,y);
                float live=smoothstep(.006,.115,age)*(1.0-smoothstep(.24,1.0,age));
                float rim=0, thin=0, trough=0;
                if (shape < 2.5)
                {
                    // A small, strongly unequal pressure fan. Its leading lobe fades through a low
                    // white edge, not through a whole circle centred on the shaft.
                    float ybend=y-.13*x-.12*x*x;
                    float d=length(float2((x-.14)*.86,ybend*1.23));
                    float fan=smoothstep(-.63,.34,x)*lerp(.27,1.0,smoothstep(-.27,.45,ybend));
                    float edge=SoftBand(d,.59,aa+.083);
                    float inner=exp2(-8.0*dot(xy-float2(.12,-.12),xy-float2(.12,-.12)));
                    rim=edge*fan*(.68+.32*sin(17*y+6*x-2*age));
                    thin=inner*.45;
                    trough=SoftBand(d,.43,aa+.13)*fan*.24;
                }
                else if (shape < 3.5)
                {
                    // The loaded blade leaves unequal, yawed return curls in its wake. Stretch the
                    // tail in the direction of motion and leave its other side largely open.
                    float a=y-.14-.22*x*x;
                    float b=y+.21+.13*(x+.2)*(x+.2);
                    float d1=length(float2((x+.25)*.91,a*1.58));
                    float d2=length(float2((x+.42)*1.40,b*2.07));
                    float open=smoothstep(-.86,-.42,x)*(1.0-smoothstep(-.06,.64,x));
                    float arc1=SoftBand(d1,.52,aa+.057)*open*smoothstep(-.15,.25,a+.23*x);
                    float arc2=SoftBand(d2,.43,aa+.051)*open*(1.0-smoothstep(-.04,.11,b-.14*x));
                    rim=(arc1+arc2*.63)*(.68+.32*sin(13*y-8*x+age*3));
                    trough=SoftBand(d1,.39,aa+.111)*open*.27;
                }
                else
                {
                    float d=length(float2((x+.18)*.87,(y+.13*x)*1.24));
                    float patch=(1.0-smoothstep(.05,.70,d))*smoothstep(-.63,.02,x);
                    thin=SoftBand(d,.38,aa+.077)*patch*.73;
                }
                float support=(1.0-smoothstep(.77,1.0,abs(x)))*(1.0-smoothstep(.74,1.0,abs(y)));
                half foam=half(saturate(rim+thin));
                half a=half(saturate(.65*foam+.12*trough)*support*live*energy);
                half3 waterTone=lerp(half3(.15h,.32h,.31h),half3(.72h,.83h,.79h),foam);
                return half4(MixFog(waterTone,fog),a);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                half d = half(length(IN.uv));            // 0 centre .. 1 ring radius (quad corner > 1)
                half age = half(IN.life.x);
                half strength = half(IN.life.y);
                half breakup = half(IN.life.z);
                if (breakup > 1.5h)
                {
                    return BladeTrace(IN.uv,age,strength,breakup,IN.fogFactor);
                }
                half x = half(IN.uv.x);
                half y = half(IN.uv.y);
                // Unequal lobes and small gaps make the blade disturbance read as an open wake, not an oval sticker.
                half shoulder = saturate(0.45h + 0.55h * (1.0h - x) + y * x);
                half gap = smoothstep(0.0h, 0.65h, abs(y + 0.27h * x));
                half mask = lerp(1.0h, shoulder * lerp(0.22h, 1.0h, gap), breakup);
                d += breakup * (x * y * 0.075h + (x * x - y * y) * 0.035h);
                half w = max(_Shape.x, half(fwidth(d)) * 0.65h * breakup);
                half ring = saturate(1.0h - abs(d - (1.0h - w)) / w);
                ring *= ring;
                half trough = saturate(1.0h - abs(d - (1.0h - 3.0h * w)) / (2.0h * w)) * _Shape.z;
                half fade = (1.0h - age) * (1.0h - age) * strength;
                half a = saturate(ring * _Shape.y + trough) * fade * mask;
                half3 color = lerp(_Trough.rgb, _Color.rgb, ring / max(ring + trough, 1e-3h));
                color = MixFog(color, IN.fogFactor);
                return half4(color, a);
            }
            ENDHLSL
        }
    }
}
