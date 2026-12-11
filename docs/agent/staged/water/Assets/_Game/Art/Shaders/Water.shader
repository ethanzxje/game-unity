// Calm lagoon water (Foundation, level 1): Gerstner vertex waves shared with the CPU WaveSampler (WaterWaves.hlsl),
// depth tint from a baked bed-height texture (no depth / opaque texture), two flow-scrolled normal maps + one large-scale
// "macro" normal (wind patches, breaks the tiling), sun-lit body with back-light scatter on crests, roughness that grows
// with distance (the detail normals fade out there, so their lost slope variance turns into roughness instead of a
// mirror), roughness-aware Fresnel with the sky / reflection probe, GGX sun glint with a soft shoulder (no flat white
// blobs), shore foam from a baked shore distance, foam streaks in currents (the foam texture is anisotropic, u = along
// the flow, so the streaks stretch with the current).
// Mobile / Quest: one alpha-blended surface, one forward pass, vertex work = 4 Gerstner terms, 5 texture fetches on still
// water (lagoon data, macro normal, normal A, normal B, sky probe) and 9 inside currents.
// Keyword _WATER_OPAQUE = opaque fallback (alpha 1; the material also sets Blend One Zero, ZWrite On, Geometry queue).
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
        _MacroParams ("Macro (normal A, large): tiles per m, strength, drift u, drift v (tiles/s, n/600)", Vector) = (0.06, 0.06, 0.0016667, -0.0033333)

        [Header(Light)]
        _FresnelF0 ("Fresnel F0", Range(0, 0.2)) = 0.02
        _ReflectionParams ("Reflection: probe weight", Vector) = (1, 0, 0, 0)
        _RoughnessParams ("Roughness (perceptual): near, far, far start m, far end m", Vector) = (0.12, 0.36, 6, 40)
        _RoughnessVar ("Roughness: wind-patch variation (+-), current lane add", Vector) = (0.35, 0.12, 0, 0)
        _SunSpec ("Sun specular: intensity, soft max (LDR), 0, 0", Vector) = (1, 0.75, 0, 0)
        _BodyLight ("Body light: wrap min, wrap max, crest scatter, back-light scatter", Vector) = (0.72, 1.18, 0.25, 0.6)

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
                float4 _RoughnessParams;
                float4 _RoughnessVar;
                float4 _SunSpec;
                float4 _BodyLight;
                float4 _MacroParams;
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
                half crest : TEXCOORD3; // wave height / local amplitude, 0 = trough, 1 = crest (shading only)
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
                float fade = WaterWaveFade(rest.xz);
                WaterWaves(rest.xz, _WaterTime, fade, disp, height, normal);
                float3 positionWS = float3(rest.x + disp.x, _WaterLevel + height, rest.z + disp.y);

                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = half3(normal);
                output.fogFactor = half(ComputeFogFactor(output.positionCS.z));
                // Shading-only crest factor: reads the displacement result, never changes it (C#/HLSL parity untouched).
                float ampSum = (_WaveB0.x + _WaveB1.x + _WaveB2.x + _WaveB3.x) * fade;
                output.crest = half(saturate(0.5 + 0.5 * height / max(ampSum, 1e-4)));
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
                // Macro normal: normal A again at a large, rotated scale (~17 m tile). Low frequency, so it never shimmers
                // and is not faded: far water keeps broad undulation instead of a uniform sheet. Its slope also drives the
                // wind patches (calm glassy vs rippled areas) below. Sampled in uniform control flow (implicit mips).
                float2 pr = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8);
                half2 macro = UnpackNormal(SAMPLE_TEXTURE2D(_NormalA, sampler_LinearRepeat, pr * _MacroParams.x + _MacroParams.zw * _WaterTime)).xy;
                // 0 = calm patch, 1 = rippled patch (cat's-paws). Smooth, ~5-10 m wide.
                half windPatch = saturate(0.5h + macro.x * 1.6h);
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
                // Rippled patches carry more fine detail than calm ones (one surface reads as wind-touched, not stamped).
                detail *= lerp(0.7h, 1.3h, windPatch);
                // Far away the fine normals only shimmer: calm them with distance (their slope goes into roughness below).
                float dist = distance(GetCameraPositionWS(), positionWS);
                detail *= half(lerp(1.0, 0.1, saturate((dist - 10.0) / 20.0)));
                detail += macro * half(_MacroParams.y);
                half3 n = normalize(half3(input.normalWS.x + detail.x, input.normalWS.y, input.normalWS.z + detail.y));

                // Roughness: smooth near (crisp sky detail in the ripples), rougher far (the faded micro-slopes still
                // exist, they are just sub-pixel: Toksvig / Crest "smoothness far"). Wind patches and currents vary it.
                float speed = length(flow);
                half laneMask = half(saturate(speed / _ShoreFoam.z));
                half rough = half(lerp(_RoughnessParams.x, _RoughnessParams.y, smoothstep(_RoughnessParams.z, _RoughnessParams.w, dist)));
                rough *= 1.0h + half(_RoughnessVar.x) * (2.0h * windPatch - 1.0h);
                rough = saturate(rough + half(_RoughnessVar.y) * laneMask);

                // Color: depth tint (shallow -> deep) from the baked depth.
                half depthT = half(smoothstep(_DepthRange.x, _DepthRange.y, depth));
                half3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                Light mainLight = GetMainLight();
                half3 L = half3(mainLight.direction);
                half3 V = half3(viewDir);
                // The water body is a lit medium, not a flat paint: wrapped sun term on the detailed normal (ripple faces
                // turned to the sun are lighter, the others darker; a flat surface at 40 deg sun gives ~1.07, the old value).
                half wrap = saturate((dot(n, L) + 0.5h) * (1.0h / 1.5h));
                body *= lerp(half(_BodyLight.x), half(_BodyLight.y), wrap);
                // Light scattered inside thin wave crests: a little lighter/greener on every crest, strongly when the sun
                // is behind the wave (looking towards the sun). Tinted with the shallow colour (palette, no new colour).
                half backLit = saturate(dot(V, -L) * 0.5h + 0.5h);
                backLit *= backLit; backLit *= backLit; // ^4
                half scatter = input.crest * input.crest * (half(_BodyLight.z) + half(_BodyLight.w) * backLit) * saturate(L.y * 4.0h);
                body = lerp(body, _ShallowColor.rgb * 1.1h, saturate(scatter));

                // Fresnel with the sky (probe, or the skybox outside every probe). Roughness-aware Schlick: a rough
                // surface never becomes a full mirror at grazing angles (kills the lacquered sheen towards the horizon).
                half ndv = saturate(dot(n, V));
                half fr0 = half(_FresnelF0); // (f0 is the flow phase above)
                half fresnel = fr0 + (max(1.0h - rough, fr0) - fr0) * pow(1.0h - ndv, 5.0h);
                half3 reflDir = reflect(-V, n);
                // A tilted ripple must never reflect the ground half of the sky (dark / brown speckles): mirror it up.
                reflDir.y = abs(reflDir.y);
                half3 sky = GlossyEnvironmentReflection(reflDir, positionWS, rough, 1.0h) * half(_ReflectionParams.x);
                // Currents are rougher and less mirror-like: the lane stays readable at grazing angles, where the sky dominates.
                fresnel *= 1.0h - 0.45h * laneMask;
                half3 color = lerp(body, sky, fresnel);

                // Sun glint: GGX with the same roughness as the reflection (URP minimalist Cook-Torrance), Fresnel at the
                // half vector (weak with a high sun, strong with a low sun, 04-art-direction "Specular"), then a soft
                // shoulder instead of min(): bright cores roll off smoothly, no flat-topped white blobs (V4).
                // n.h in float: the GGX core of smooth water is narrower than fp16 resolution near 1.
                float3 H = SafeNormalize(float3(L) + viewDir);
                float nh = saturate(dot(float3(n), H));
                half lh = half(saturate(dot(float3(L), H)));
                // float, not half: a^2 and dd^2 underflow fp16 for smooth water (Adreno runs half as fp16).
                float a = max(float(rough) * float(rough), 0.0064); // alpha >= 0.08^2: no single-pixel fireflies (VR shimmer)
                float a2 = a * a;
                float dd = nh * nh * (a2 - 1.0) + 1.00001;
                float spec = a2 / (dd * dd * max(0.1, float(lh) * float(lh)) * (4.0 * a + 2.0));
                half fh = fr0 + (1.0h - fr0) * pow(1.0h - lh, 5.0h);
                half glintRaw = half(min(spec * float(fh) * saturate(dot(n, L)) * _SunSpec.x, 64.0));
                half glintMax = half(_SunSpec.y);
                half glint = glintMax * (1.0h - exp2(-glintRaw / glintMax));

                // Foam: shore band (solid up to _ShoreFoam.x, noisy fade to _ShoreFoam.y) + streaks inside currents.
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
                // Sun colour (per mood preset) slightly warmed towards sky peach #F6C9A8; never pure white.
                half3 sunCol = half3(mainLight.color);
                sunCol /= max(1.0h, max(sunCol.r, max(sunCol.g, sunCol.b))); // hue only, the intensity is in _SunSpec
                color += lerp(sunCol, half3(0.965h, 0.788h, 0.659h), 0.35h) * glint * (1.0h - foam);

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
