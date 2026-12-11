// Upright current cues of a lane (04-art-direction.md "Water: Currents"): reed clumps, float rope, anchor posts and the
// white water at the upstream post, all in ONE static mesh (one draw). Vertex color RGB = albedo, A = sway weight
// (0 at roots / rigid parts, 1 at reed tips). The sway only ever adds to the downstream lean (never upstream): it
// pulses with the water time so the reeds read as pushed by the flow. Half-Lambert sun + ambient SH, fog, no shadows.
Shader "MyVrGame/LaneDressing"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _FlowDir ("Flow direction (world x, z)", Vector) = (1, 0, 0, 0)
        _Sway ("Sway: amplitude (m), frequency (Hz, n/600), phase per m, rest share", Vector) = (0.12, 0.5, 0.35, 0.4)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _WaterTime; // global, set by WaterShaderParams (frozen in captures)

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float4 _FlowDir;
                float4 _Sway;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : COLOR;
                half3 normalWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                float weight = IN.color.a;
                // Downstream-only pulse: rest share + (1 - rest share) * (0..1); phase travels with the flow so a gust
                // visibly moves downstream along the reed line.
                float2 dir = _FlowDir.xz;
                float phase = _Sway.y * _WaterTime - dot(ws.xz, dir) * _Sway.z;
                float pulse = _Sway.w + (1.0 - _Sway.w) * (0.5 + 0.5 * sin(6.28318530718 * phase));
                float bend = _Sway.x * weight * weight * pulse;
                ws.xz += dir * bend;
                ws.y -= bend * bend * 0.5 * weight; // keep the blade length roughly constant

                OUT.positionCS = TransformWorldToHClip(ws);
                OUT.positionWS = ws;
                OUT.normalWS = half3(TransformObjectToWorldNormal(IN.normalOS));
                OUT.color = IN.color.rgb * _Tint.rgb;
                OUT.fogFactor = half(ComputeFogFactor(OUT.positionCS.z));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                // Two-sided blades: light the side that faces the eye (independent of the triangle winding).
                half3 n = normalize(IN.normalWS);
                half3 v = half3(GetWorldSpaceNormalizeViewDir(IN.positionWS));
                n = dot(n, v) < 0.0h ? -n : n;
                Light sun = GetMainLight();
                half wrap = saturate(dot(n, half3(sun.direction)) * 0.5h + 0.5h);
                half3 light = sun.color * (wrap * wrap) + SampleSH(n);
                half3 color = IN.color * light;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
