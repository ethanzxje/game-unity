// Calm lagoon water (Foundation, level 1): Gerstner vertex waves shared with the CPU WaveSampler (WaterWaves.hlsl),
// depth tint from a baked bed-height texture (no depth / opaque texture), two flow-scrolled normal maps, Fresnel with the
// sky / reflection probe, clamped sun glint, shore foam from a baked shore distance, foam streaks in currents (the foam
// texture is anisotropic, u = along the flow, so the streaks stretch with the current).
// Mobile / Quest: one alpha-blended surface, one forward pass, vertex work = 4 Gerstner terms, 4 texture fetches on still
// water (lagoon data, normal A, normal B, sky probe) and 8 inside currents.
// Keyword _WATER_OPAQUE = opaque fallback (alpha 1; the material also sets Blend One Zero, ZWrite On, queue 2490 =
// after the boat water mask, MyVrGame/BoatWaterMask).
//
// Lagoon data texture (T_WaterLagoon, RGBAHalf, bilinear): R = bed height (world Y, m), G = distance to the shore line
// (m), B/A = current velocity (world X / Z, m/s) - baked by WaterSurfaceBuilder from LagoonBed and CurrentField.
Shader "MyVrGame/Water"
{
    Properties
    {
        [Header(Color)]
        _ShallowColor ("Shallow color (depth <= range.x)", Color) = (0.373, 0.702, 0.631, 1)
        _DeepColor ("Deep color (depth >= range.y)", Color) = (0.122, 0.361, 0.369, 1)
        _DepthRange ("Tint depth range (m): shallow, deep", Vector) = (0.5, 3, 0, 0)
        _ClarityRange ("Clarity depth range (m): clear, opaque", Vector) = (0.3, 1.5, 0, 0)
        _AlphaShallow ("Alpha at the shallows", Range(0, 1)) = 0.45

        [Header(Surface)]
        [NoScaleOffset] _NormalA ("Normal map A", 2D) = "bump" {}
        [NoScaleOffset] _NormalB ("Normal map B", 2D) = "bump" {}
        _NormalAParams ("A: tiles per m, drift u, drift v (tiles/s, n/600), strength", Vector) = (0.45, 0.01, 0.005, 0.35)
        _NormalBParams ("B: tiles per m, drift u, drift v (tiles/s, n/600), strength", Vector) = (1.1, -0.005, 0.01, 0.2)
        _FlowPeriod ("Flow phase period (s, divides 600)", Float) = 3

        [Header(Light)]
        _FresnelF0 ("Fresnel F0", Range(0, 0.2)) = 0.02
        _ReflectionParams ("Reflection: probe weight, roughness", Vector) = (1, 0.1, 0, 0)
        _GlintParams ("Glint: shininess, strength, max", Vector) = (500, 6, 0.7, 0)

        [Header(Foam)]
        [NoScaleOffset] _FoamTex ("Foam noise (R)", 2D) = "gray" {}
        _FoamColor ("Foam color", Color) = (0.93, 0.95, 0.92, 1)
        _FoamParams ("Foam: tiles per m across the flow, along/across tile ratio, streak strength, shore noise", Vector) = (0.14, 0.15, 0.9, 0.25)
        _ShoreFoam ("Shore foam band (m): solid until, gone at; z = current speed of full lane tint", Vector) = (0.25, 0.5, 0.6, 0)

        [Header(Lagoon data)]
        [NoScaleOffset] _LagoonTex ("Lagoon data", 2D) = "black" {}
        _LagoonRect ("Lagoon rect: min x, min z, 1/size x, 1/size z", Vector) = (-64, -64, 0.0078125, 0.0078125)

        [Header(Opaque fallback)]
        [Toggle(_WATER_OPAQUE)] _Opaque ("Opaque fallback", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _WATER_OPAQUE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
            #include "WaterWaves.hlsl"

            TEXTURE2D(_NormalA);
            TEXTURE2D(_NormalB);
            TEXTURE2D(_FoamTex);
            TEXTURE2D(_LagoonTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float4 _DepthRange;
                float4 _ClarityRange;
                float4 _NormalAParams;
                float4 _NormalBParams;
                float4 _ReflectionParams;
                float4 _GlintParams;
                float4 _FoamParams;
                float4 _ShoreFoam;
                float4 _LagoonRect;
                float _AlphaShallow;
                float _FlowPeriod;
                float _FresnelF0;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // The mesh is a flat radial grid; its world x, z is the rest position the wave function displaces.
                float3 rest = TransformObjectToWorld(input.positionOS.xyz);
                float2 disp;
                float height;
                float3 normal;
                WaterWaves(rest.xz, _WaterTime, WaterWaveFade(rest.xz), disp, height, normal);
                float3 positionWS = float3(rest.x + disp.x, _WaterLevel + height, rest.z + disp.y);

                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = half3(normal);
                output.fogFactor = half(ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 positionWS = input.positionWS;
                float2 p = positionWS.xz;
                float3 viewDir = normalize(GetWorldSpaceViewDir(positionWS));

                // Baked lagoon data: bed height, shore distance, current.
                half4 lagoon = SAMPLE_TEXTURE2D(_LagoonTex, sampler_LinearClamp, (p - _LagoonRect.xy) * _LagoonRect.zw);
                float depth = max(_WaterLevel - lagoon.r, 0.0);
                float shoreDist = lagoon.g;
                float2 flow = lagoon.ba;

                // Two-phase flow scrolling: each phase advects the pattern at the current speed, crossfaded so the
                // reset of one phase is hidden by the other (period divides the 600 s water time wrap).
                float cycle = _WaterTime / _FlowPeriod;
                float f0 = frac(cycle);
                float f1 = frac(cycle + 0.5);
                half w0 = half(1.0 - abs(2.0 * f0 - 1.0));
                half w1 = half(1.0) - w0;
                float2 q0 = p - flow * (f0 * _FlowPeriod);
                float2 q1 = p - flow * (f1 * _FlowPeriod);

                float2 uvA0 = q0 * _NormalAParams.x + _NormalAParams.yz * _WaterTime;
                float2 uvA1 = q1 * _NormalAParams.x + _NormalAParams.yz * _WaterTime;
                float2 uvB0 = q0 * _NormalBParams.x + _NormalBParams.yz * _WaterTime;
                float2 uvB1 = q1 * _NormalBParams.x + _NormalBParams.yz * _WaterTime;
                // Still water (most of the lagoon): both phases are the same point, so one fetch is enough. The branch is
                // spatially coherent; derivatives are taken outside it so mip selection stays defined.
                float2 gA = ddx(uvA0), hA = ddy(uvA0), gB = ddx(uvB0), hB = ddy(uvB0);
                bool still = dot(flow, flow) < 1e-4;
                half4 nA;
                half4 nB;
                [branch] if (still)
                {
                    nA = SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_LinearRepeat, uvA0, gA, hA);
                    nB = SAMPLE_TEXTURE2D_GRAD(_NormalB, sampler_LinearRepeat, uvB0, gB, hB);
                }
                else
                {
                    nA = SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_LinearRepeat, uvA0, gA, hA) * w0 + SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_LinearRepeat, uvA1, gA, hA) * w1;
                    nB = SAMPLE_TEXTURE2D_GRAD(_NormalB, sampler_LinearRepeat, uvB0, gB, hB) * w0 + SAMPLE_TEXTURE2D_GRAD(_NormalB, sampler_LinearRepeat, uvB1, gB, hB) * w1;
                }
                half2 nAxy = UnpackNormal(nA).xy;
                half2 detail = nAxy * half(_NormalAParams.w) + UnpackNormal(nB).xy * half(_NormalBParams.w);
                // Far away the fine normals only shimmer: calm them with distance.
                float dist = distance(GetCameraPositionWS(), positionWS);
                detail *= half(lerp(1.0, 0.1, saturate((dist - 10.0) / 20.0)));
                half3 n = normalize(half3(input.normalWS.x + detail.x, input.normalWS.y, input.normalWS.z + detail.y));

                // Color: depth tint (shallow -> deep) from the baked depth.
                half depthT = half(smoothstep(_DepthRange.x, _DepthRange.y, depth));
                half3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                Light mainLight = GetMainLight();
                body *= lerp(half(0.85), half(1.1), saturate(half(mainLight.direction.y) * 2.0h));

                // Fresnel with the sky (probe, or the skybox outside every probe).
                half ndv = saturate(half(dot(n, viewDir)));
                half fresnel = half(_FresnelF0) + (1.0h - half(_FresnelF0)) * pow(1.0h - ndv, 5.0h);
                half3 reflDir = reflect(-half3(viewDir), n);
                // A tilted ripple must never reflect the ground half of the sky (dark / brown speckles): mirror it up.
                reflDir.y = abs(reflDir.y);
                half3 sky = GlossyEnvironmentReflection(reflDir, positionWS, half(_ReflectionParams.y), 1.0h) * half(_ReflectionParams.x);
                // Currents are rougher and less mirror-like: the lane stays readable at grazing angles, where the sky dominates.
                half laneMask = half(saturate(length(flow) / _ShoreFoam.z));
                fresnel *= 1.0h - 0.45h * laneMask;
                half3 color = lerp(body, sky, fresnel);

                // Sun glint, clamped so it never blinds.
                half3 halfVec = normalize(half3(mainLight.direction) + half3(viewDir));
                // Wider (softer) highlight near the camera, tighter far away: no tiny hard sparkle blobs close up.
                half shin = half(lerp(_GlintParams.x * 0.6, _GlintParams.x, saturate(dist / 25.0)));
                half glint = min(pow(saturate(dot(n, halfVec)), shin) * half(_GlintParams.y), half(_GlintParams.z));

                // Foam: shore band (solid up to _ShoreFoam.x, noisy fade to _ShoreFoam.y) + streaks inside currents.
                float speed = length(flow);
                float2 dir = flow / max(speed, 1e-4);
                float2 perp = float2(-dir.y, dir.x);
                float2 s0 = float2(dot(q0, dir) * _FoamParams.y, dot(q0, perp)) * _FoamParams.x;
                float2 s1 = float2(dot(q1, dir) * _FoamParams.y, dot(q1, perp)) * _FoamParams.x;
                // Linear in the current speed (not a step): the lane edges follow the 6 m ramp of the CurrentField.
                half inCurrent = half(saturate(speed / _ShoreFoam.z));
                // Gradients scaled down: the streaks stay crisp at grazing angles instead of mipping away before ~25 m.
                float2 gF = ddx(s0) * 0.3, hF = ddy(s0) * 0.3;
                half noise = 0.0h;
                half noise2 = 0.0h;
                [branch] if (!still)
                {
                    noise = SAMPLE_TEXTURE2D_GRAD(_FoamTex, sampler_LinearRepeat, s0, gF, hF).r * w0 + SAMPLE_TEXTURE2D_GRAD(_FoamTex, sampler_LinearRepeat, s1, gF, hF).r * w1;
                    // Second, larger scale with an offset breaks the visible tiling of the streaks.
                    float2 t0 = s0 * 0.43 + float2(0.31, 0.17);
                    float2 t1 = s1 * 0.43 + float2(0.31, 0.17);
                    noise2 = SAMPLE_TEXTURE2D_GRAD(_FoamTex, sampler_LinearRepeat, t0, gF * 0.43, hF * 0.43).r * w0 + SAMPLE_TEXTURE2D_GRAD(_FoamTex, sampler_LinearRepeat, t1, gF * 0.43, hF * 0.43).r * w1;
                }
                half streak = saturate(half(smoothstep(0.52, 0.68, noise)) + 0.5h * half(smoothstep(0.58, 0.74, noise2))) * inCurrent * half(_FoamParams.z);
                half shore = 1.0h - half(smoothstep(_ShoreFoam.x, _ShoreFoam.y, shoreDist + nAxy.x * 0.4h * _FoamParams.w));
                half foam = saturate(max(streak, shore));
                // Flowing water reads a little lighter even where no streak crosses (the current is visible from afar).
                color = lerp(color, _ShallowColor.rgb, inCurrent * 0.3h);
                color = lerp(color, _FoamColor.rgb, foam);
                color += half3(0.965h, 0.788h, 0.659h) * glint * (1.0h - foam); // warm peach #F6C9A8

                // Alpha: see the bed in the shallows, opaque in the deep; the Fresnel and the foam cover the bed.
                half clarity = half(smoothstep(_ClarityRange.x, _ClarityRange.y, depth));
                half alpha = saturate(lerp(half(_AlphaShallow), 1.0h, clarity) + fresnel * 0.5h);
                alpha = saturate(max(alpha, max(foam, glint)));
                #if defined(_WATER_OPAQUE)
                alpha = 1.0h;
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
