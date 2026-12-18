Shader "MyVrGame/SoftSpot"
{
    // A soft round patch of light on a quad (UV 0..1): a disc, or a ring when _Inner > 0, optionally only an arc of it
    // (dwell progress). Alpha blended in a warm colour so it reads on the pale lens glass as well as on dark walls, no depth write: the mirror's light spot, the aim halo and the progress ring on the wick.
    Properties
    {
        _BaseColor ("Light colour (alpha = strength)", Color) = (1, 0.9, 0.65, 1)
        _Inner ("Ring inner radius (0 = disc)", Range(0, 0.95)) = 0
        _Soft ("Edge softness", Range(0.02, 1)) = 0.6
        _Turn ("Lens drag direction", Range(-1, 1)) = 0
        _Arc ("Arc shown, clockwise from the top (1 = all)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Light patch"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Inner;
                half _Soft;
                half _Arc;
                half _Turn;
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
                half2 centred : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.centred = half2(input.uv * 2.0 - 1.0);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half r = length(input.centred);
                half outer = 1.0h - smoothstep(1.0h - _Soft, 1.0h, r);
                half inner = _Inner <= 0.0h ? 1.0h : saturate((r - _Inner * (1.0h - _Soft)) / max(_Inner * _Soft, 0.0001h));
                // 0 at the top, growing clockwise to 1.
                half arc = 1.0h;
                if (_Arc < 0.999h)
                {
                    half turn = frac(atan2(input.centred.x, input.centred.y) * 0.15915494h + 1.0h);
                    arc = step(turn, _Arc);
                }
                if (_Turn != 0.0h)
                {
                    half2 p = input.centred * half2(_Turn, 1.0h);
                    half shaft = max(abs(p.y) - 0.067h, abs(p.x + 0.10h) - 0.31h);
                    half head = max(abs(p.y) + p.x - 0.42h, 0.075h - p.x);
                    half arrow = 1.0h - smoothstep(-0.018h, 0.018h, min(shaft, head));
                    half filled = smoothstep(0.69h, 0.73h, r) * arc;
                    half3 ink = lerp(half3(0.016h, 0.046h, 0.05h), _BaseColor.rgb, max(arrow, filled));
                    if (_Arc >= 1.0h) ink = lerp(half3(0.02h, 0.12h, 0.10h), half3(0.44h, 1.0h, 0.73h), filled);
                    return half4(ink, outer * 0.96h);
                }
                half core = _Inner <= 0.0h ? 1.0h - smoothstep(0.0h, 0.5h, r) : 0.0h;
                return half4(lerp(_BaseColor.rgb, half3(1, 0.97h, 0.8h), core), _BaseColor.a * outer * inner * arc);
            }
            ENDHLSL
        }
    }
}
