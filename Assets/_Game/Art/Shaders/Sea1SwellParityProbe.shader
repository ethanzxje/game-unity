// Test-only: a typed load keeps world/time inputs at full float precision on Metal.
Shader "Hidden/MyVrGame/Sea1SwellParityProbe"
{
    Properties { _Inputs ("rest xz and time", 2D)="black" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Sea1Swell.hlsl"
            TEXTURE2D_FLOAT(_Inputs);
            CBUFFER_START(UnityPerMaterial)
                float4 _Inputs_TexelSize;
            CBUFFER_END
            struct Attributes { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; };
            Varyings Vert(Attributes a)
            {
                Varyings o;
                o.positionCS=float4(a.uv*2-1,0,1);
                return o;
            }
            float4 Frag(Varyings input):SV_Target
            {
                float3 p=LOAD_TEXTURE2D(_Inputs,int2(input.positionCS.x,0)).xyz;
                float y, vertical; float2 slope;
                Sea1Swell(p.xy,p.z,y,slope,vertical);
                return float4(y,slope,vertical)*Sea1RockAmplitude(p.xy);
            }
            ENDHLSL
        }
    }
}
