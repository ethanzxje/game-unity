Shader "MyVrGame/Sea1Dolphin"
{
    Properties
    {
        [PerRendererData] _DolphinTail ("Tail flex", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _DolphinTail;
            CBUFFER_END
            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half3 pigment : TEXCOORD1;
                half3 eye : TEXCOORD3;
                half fog : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=i.positionOS,n=i.normalOS;
                float tail=smoothstep(.36,1.42,-p.z);
                p.y+=_DolphinTail*tail;
                n.z+=n.y*_DolphinTail*tail*.25;
                o.positionCS=TransformObjectToHClip(p);
                o.normalWS=half3(TransformObjectToWorldNormal(n));
                o.pigment=i.color.rgb;
                o.eye=half3(normalize(GetWorldSpaceViewDir(TransformObjectToWorld(p))));
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Light sun=GetMainLight();
                half light=saturate(dot(normalize(i.normalWS),sun.direction));
                half3 n=normalize(i.normalWS);
                half3 eye=normalize(i.eye);
                half grazing=.025h+.18h*pow(saturate(1.0h-dot(n,eye)),5.0h);
                half gleam=pow(saturate(dot(n,normalize(eye+sun.direction))),22.0h)*.11h;
                half3 shade=i.pigment*(half3(.46h,.50h,.55h)+sun.color*.55h*light)+half3(.31h,.43h,.52h)*grazing+gleam*sun.color;
                return half4(MixFog(shade,i.fog),1);
            }
            ENDHLSL
        }
    }
}
