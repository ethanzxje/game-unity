// Test-only: evaluates WaterWaves.hlsl at points read from a float texture (one point per pixel: x, z, t) and writes
// the result as float RGBA, so WaveParityTests can compare the GPU result with the C# WaveSampler.
// _Mode 0 -> (displacement x, displacement z, height, 0); _Mode 1 -> (normal x, y, z, 0).
Shader "Hidden/MyVrGame/WaterParityProbe"
{
    Properties
    {
        _Inputs ("Points (x, z, t)", 2D) = "black" {}
        _Mode ("Mode", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WaterWaves.hlsl"

            TEXTURE2D_FLOAT(_Inputs);
            CBUFFER_START(UnityPerMaterial)
                float _Mode;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = float4(input.uv * 2.0 - 1.0, 0.0, 1.0);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 pt = LOAD_TEXTURE2D(_Inputs, int2(input.positionCS.x, 0)).xyz;
                float2 disp;
                float height;
                float3 normal;
                WaterWaves(pt.xy, pt.z, 1.0, disp, height, normal);
                return _Mode < 0.5 ? float4(disp, height, 0) : float4(normal, 0);
            }
            ENDHLSL
        }
    }
}
