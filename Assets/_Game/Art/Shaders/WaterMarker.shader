Shader "MyVrGame/WaterMarker"
{
    // Upright billboard (cylindrical, around world Y) for the flow markers on the current lane: leaves and foam flecks.
    // Instanced quads, alpha-to-coverage edge, unlit; foreshortening-free cue that the water moves (07-comfort.md).
    Properties
    {
        _Color ("Color", Color) = (0.435, 0.561, 0.31, 1)
        _Shape ("Shape: x = edge softness, y = bottom shade", Vector) = (0.2, 0.25, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            AlphaToMask On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float4x4 m = UNITY_MATRIX_M;
                float3 center = float3(m._m03, m._m13, m._m23);
                float w = length(float3(m._m00, m._m10, m._m20));
                float h = length(float3(m._m01, m._m11, m._m21));
                float3 toCam = GetCameraPositionWS() - center;
                toCam.y = 0.0;
                toCam = toCam / max(length(toCam), 1e-3);
                float3 right = float3(toCam.z, 0.0, -toCam.x);
                // The quad's pivot is its centre; the marker stands on the surface (base at the centre point).
                float3 ws = center + right * (IN.positionOS.x * w) + float3(0.0, (IN.positionOS.y + 0.5) * h, 0.0);
                OUT.positionCS = TransformWorldToHClip(ws);
                OUT.uv = IN.uv;
                OUT.fogFactor = half(ComputeFogFactor(OUT.positionCS.z));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 e = (IN.uv - 0.5) * 2.0;
                half d = half(length(e));
                half alpha = saturate((1.0h - d) / max(_Shape.x, 0.02h));
                // Alpha-to-coverage needs MSAA; without it (PC / Editor renderer, MSAA off) the quad showed as a square.
                // Cutting at 0.5 keeps a round shape there; with MSAA the 0.5-1 band still gets the soft coverage edge.
                clip(alpha - 0.5h);
                half shade = lerp(1.0h - _Shape.y, 1.0h, half(IN.uv.y));
                half3 color = _Color.rgb * shade;
                color = MixFog(color, IN.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
