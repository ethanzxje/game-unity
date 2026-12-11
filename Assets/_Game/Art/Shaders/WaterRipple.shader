Shader "MyVrGame/WaterRipple"
{
    // Expanding ring ripples on the water (paddle entry / pull, boat wake, props): one dynamic mesh of world-space
    // quads (WaterRipples), one draw call. uv = quad coords -1..1, uv2.x = age 0..1, uv2.y = strength 0..1.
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Trough;
                half4 _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 life : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 life : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(ws);
                OUT.uv = IN.uv;
                OUT.life = IN.life;
                OUT.fogFactor = half(ComputeFogFactor(OUT.positionCS.z));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                half d = half(length(IN.uv));            // 0 centre .. 1 ring radius (quad corner > 1)
                half age = half(IN.life.x);
                half strength = half(IN.life.y);
                half w = _Shape.x;
                half ring = saturate(1.0h - abs(d - (1.0h - w)) / w);
                ring *= ring;
                half trough = saturate(1.0h - abs(d - (1.0h - 3.0h * w)) / (2.0h * w)) * _Shape.z;
                half fade = (1.0h - age) * (1.0h - age) * strength;
                half a = saturate(ring * _Shape.y + trough) * fade;
                half3 color = lerp(_Trough.rgb, _Color.rgb, ring / max(ring + trough, 1e-3h));
                color = MixFog(color, IN.fogFactor);
                return half4(color, a);
            }
            ENDHLSL
        }
    }
}
