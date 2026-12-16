// Calm lagoon water (rebuild 2026-12-12, decision log): Gerstner vertex waves shared with the CPU WaveSampler
// (WaterWaves.hlsl, untouched); two looping ripple cascades baked from a capillary-gravity spectrum (each wave moves at
// its own phase speed, omega^2 = g k + sigma/rho k^3); slope-variance bookkeeping (what the pixel cannot resolve
// moves from the normal into roughness, the total stays at the Cox-Munk light-wind value); rough-surface Fresnel
// (Bruneton 2010) on the geometric + macro normal; a box-projected world cubemap (cliffs + sky) with a vertical smear
// of 3 taps along the view; a Beer-Lambert water body over the baked bed depth; GGX sun glint from the same statistics.
// No depth / opaque texture, no planar / SSR, no runtime FFT.
//
// Body light (no self-lit colour): the in-scatter, bed, lane and foam colours are all multiplied by the actual
// irradiance = main light colour * intensity * sin(sun elevation) + ambient SH (up), relative to the reference
// irradiance the palette was tuned at (_IrradianceRef.x). The body goes dark at night and warm at low sun.
// Not candy (user report 2026-12-12): the body is a volume - its colour depends on depth, view path and irradiance,
// never on the ripple normal; Fresnel weights use the geometric + macro normal only (2-10 % near the boat); the detail
// normal only bends the reflection direction and drives the sun glint; the only specular is the sun's (sky light comes
// through the Fresnel-weighted reflection, no extra sheen).
//
// Not plastic (user report 2026-12-12, "nhua nhua"): a uniform mid-bright body with a matt highlight reads as a
// painted sheet. The body is single scattering in a deep volume: sun part = mu0 / (mu0 + mu) * phase (brighter towards
// the sun, darker looking away and straight down), sky part = mu_d / (mu_d + mu), plus a look term that darkens steep
// views into the depth (_BodyScatter). The sun part and the glint take the main-light shadow (the boat's shadow lies
// in the water; the sky reflection is not shadowed). The glint keeps a soft shoulder but peaks near white with a small
// saturated area: bright small sparkles, not a grey patch.
//
// Mobile / Quest: one premultiplied-alpha surface (Blend One OneMinusSrcAlpha), one forward pass, vertex work = 4
// Gerstner terms. Texture fetches per fragment: still water 10 = lagoon data 1, macro 1, cascade A 2 (two frames),
// cascade B 2, main-light shadow map 1 (hard, when the pipeline has main-light shadows), reflection 3
// (_WATER_REFL_STRETCH; 1 without it = 8 on a Low tier). Inside current lanes +8 = 18
// (second flow phase of both cascades 4, foam streaks 4). The cascade arrays are ASTC 4x4: A 128^2 x 96, B 256^2 x 48.
// Keywords (shader_feature_local_fragment): _WATER_OPAQUE = opaque fallback (alpha 1, Blend One Zero, ZWrite On,
// queue 2490 after the boat water mask); _WATER_WORLD_REFL = a world cubemap is assigned (else the scene's
// environment reflection, GlossyEnvironmentReflection, as before); _WATER_REFL_STRETCH = 3-tap vertical smear.
//
// Lagoon data texture (T_WaterLagoon, RGBAHalf, bilinear): R = bed height (world Y, m), G = distance to the shore line
// (m), B/A = current velocity (world X / Z, m/s) - baked by WaterSurfaceBuilder from LagoonBed and CurrentField.
// Ripple arrays (T_WaterRippleA/B): RG = slope (dh/dx, dh/dz) in the cascade's rotated texture frame, 0.5 = flat,
// decoded with the cascade's slope range. Every period loops within the 600 s _WaterTime wrap.
Shader "MyVrGame/Water"
{
    Properties
    {
        [Header(Color)]
        _ShallowColor ("Shallow color (palette, at the reference depth)", Color) = (0.443, 0.737, 0.675, 1)
        _DeepColor ("Deep / in-scatter color (palette)", Color) = (0.149, 0.420, 0.427, 1)
        _Absorption ("Absorption k (1/m): r, g, b, 0", Vector) = (1.5, 0.6, 0.95, 0)
        _BedColor ("Lit bed term (linear rgb, from the shallow palette)", Vector) = (0.43, 0.69, 0.66, 0)
        _BedEstimate ("Real bed radiance at the reference light (linear rgb)", Vector) = (0.30, 0.26, 0.17, 0)
        _IrradianceRef ("Reference irradiance (luminance): body, world cubemap bake", Vector) = (1, 1, 0, 0)
        _BodyScatter ("Body scatter: phase base, forward gain, steep-view shade, 0", Vector) = (0.75, 1.6, 0.6, 0)

        [Header(Ripples)]
        [NoScaleOffset] _RippleA ("Ripple cascade A (slope array)", 2DArray) = "" {}
        [NoScaleOffset] _RippleB ("Ripple cascade B (slope array)", 2DArray) = "" {}
        _RippleAParams ("A: tiles per m, slope range, frames, frames per s", Vector) = (0.18868, 0.155, 96, 16)
        _RippleBParams ("B: tiles per m, slope range, frames, frames per s", Vector) = (0.72993, 0.174, 48, 32)
        _RippleRot ("Rotation: cos A, sin A, cos B, sin B", Vector) = (0.98163, 0.19081, 0.66913, 0.74314)
        _RippleBand ("log2 wavelength: A min, A max, B min, B max", Vector) = (-2, 1, -5.0589, -2)
        _SlopeVar ("Slope variance per axis: A, B, micro (< 3 cm), Gerstner", Vector) = (0.0015, 0.0019, 0.00075, 0.0011)
        _WindPatchVar ("Variance scale: calm patch, rippled patch; lane variance add; 0", Vector) = (0.5, 1.4, 0.002, 0)
        _FlowPeriod ("Flow phase period (s, divides 600)", Float) = 3
        _MacroParams ("Macro (cascade A frame 0, large): tiles per m, slope strength, drift u, drift v (tiles/s, n/600)", Vector) = (0.06, 0.3, 0.0016667, -0.0033333)

        [Header(Light)]
        _FresnelF0 ("Fresnel F0", Range(0, 0.2)) = 0.02
        _ReflectionParams ("Reflection: weight, tap spread (sigmas), min n.v for the mip, 0", Vector) = (1, 1.732, 0.1, 0)
        _SunSpec ("Sun specular: intensity, soft max (LDR), 0, 0", Vector) = (0.6, 0.5, 0, 0)

        [Header(World reflection)]
        [NoScaleOffset] _WorldReflection ("World cubemap (cliffs + sky)", Cube) = "" {}
        _WorldReflBoxMin ("Box min (world)", Vector) = (-120, -5, -120, 0)
        _WorldReflBoxMax ("Box max (world)", Vector) = (120, 150, 120, 0)
        _WorldReflCapture ("Capture position (world)", Vector) = (0, 0.05, 0, 0)
        [Toggle(_WATER_WORLD_REFL)] _WorldRefl ("World cubemap assigned", Float) = 0
        [Toggle(_WATER_REFL_STRETCH)] _ReflStretch ("Vertical reflection smear (3 taps)", Float) = 1

        [Header(Foam)]
        [NoScaleOffset] _FoamTex ("Foam noise (R)", 2D) = "gray" {}
        _FoamColor ("Foam color", Color) = (0.93, 0.95, 0.92, 1)
        _FoamParams ("Foam: tiles per m across the flow, along/across tile ratio, streak strength, shore noise", Vector) = (0.14, 0.15, 0.9, 0.25)
        _ShoreFoam ("Shore foam band (m): full until, gone at; z = current speed of full lane tint; w = band max opacity", Vector) = (0.25, 0.5, 0.6, 0.5)

        [Header(Lagoon data)]
        [NoScaleOffset] _LagoonTex ("Lagoon data", 2D) = "black" {}
        _LagoonRect ("Lagoon rect: min x, min z, 1/size x, 1/size z", Vector) = (-64, -64, 0.0078125, 0.0078125)

        [Header(Local coastline)]
        [Toggle(_WATER_COAST)] _CoastEnabled ("Scene coastline", Float) = 0
        [NoScaleOffset] _CoastTex ("Waterline distance", 2D) = "white" {}
        _CoastRect ("Minimum x,z; reciprocal size; band metres", Vector) = (-96, -96, 0.00520833, 1.15)

        [Header(Opaque fallback)]
        [Toggle(_WATER_OPAQUE)] _Opaque ("Opaque fallback", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 1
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
            // Main-light shadow map only (URP global keywords; transparents never use the screen-space variant).
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma shader_feature_local_fragment _WATER_OPAQUE
            #pragma shader_feature_local_fragment _WATER_WORLD_REFL
            #pragma shader_feature_local_fragment _WATER_REFL_STRETCH
            #pragma shader_feature_local_fragment _WATER_COAST
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
            #include "WaterWaves.hlsl"

            TEXTURE2D_ARRAY(_RippleA);
            TEXTURE2D_ARRAY(_RippleB);
            TEXTURE2D(_FoamTex);
            TEXTURE2D(_LagoonTex);
            TEXTURE2D(_CoastTex);
            TEXTURECUBE(_WorldReflection);
            SAMPLER(sampler_WorldReflection);
            // Global (WaterShaderParams.PushCurrent): 1 = this scene has the baked current, 0 = none. The lagoon texture
            // is shared, so without this the RowingPool lane showed as a pale stripe across Sea1's open sea.
            float _WaterCurrent;

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float4 _Absorption;
                float4 _BedColor;
                float4 _BedEstimate;
                float4 _IrradianceRef;
                float4 _BodyScatter;
                float4 _RippleAParams;
                float4 _RippleBParams;
                float4 _RippleRot;
                float4 _RippleBand;
                float4 _SlopeVar;
                float4 _WindPatchVar;
                float4 _MacroParams;
                float4 _ReflectionParams;
                float4 _SunSpec;
                float4 _WorldReflBoxMin;
                float4 _WorldReflBoxMax;
                float4 _WorldReflCapture;
                float4 _FoamParams;
                float4 _ShoreFoam;
                float4 _LagoonRect;
                float4 _CoastRect;
                float _FlowPeriod;
                float _FresnelF0;
            CBUFFER_END

            // Two frames of a looping slope array, interpolated in time (encoded 0..1, 0.5 = flat).
            #define WATER_CASCADE(tex, uv, gx, gy, i0, i1, w) lerp(SAMPLE_TEXTURE2D_ARRAY_GRAD(tex, sampler_TrilinearRepeat, uv, i0, gx, gy).rg, SAMPLE_TEXTURE2D_ARRAY_GRAD(tex, sampler_TrilinearRepeat, uv, i1, gx, gy).rg, w)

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
                half waveFade : TEXCOORD3; // 1 = Gerstner waves in the geometry, 0 = faded out (their slope goes to sigma)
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
                output.waveFade = half(fade);
                return output;
            }

            // Rotate a world (x, z) position into a cascade's texture frame.
            float2 WaterRotate(float2 p, float c, float s)
            {
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Slope from a cascade's texture frame back to world (x, z): the transpose of WaterRotate.
            half2 WaterSlopeToWorld(half2 st, half c, half s)
            {
                return half2(c * st.x + s * st.y, -s * st.x + c * st.y);
            }

            // Parallax correction of the world cubemap: intersect the reflected ray with the capture box (float: the box is
            // ~240 m wide, half loses the position).
            float3 WaterBoxProject(float3 dir, float3 positionWS)
            {
                // step / lerp, not vector ?: with a scalar operand (an error under DXC HLSL 2021).
                float3 planes = lerp(_WorldReflBoxMin.xyz, _WorldReflBoxMax.xyz, step(0.0, dir)) - positionWS;
                float3 tiny = step(abs(dir), 1e-4); // 1 where the direction is parallel to a plane pair
                float3 t3 = planes / (dir + tiny);
                t3 = lerp(t3, 1e8, saturate(tiny + step(t3, 0.0))); // parallel or behind: never hit
                float t = min(min(t3.x, t3.y), t3.z);
                return positionWS + dir * t - _WorldReflCapture.xyz;
            }

            half3 WaterReflection(half3 dir, float3 positionWS, half perceptual)
            {
                // A tilted ripple must never reflect the ground half of the environment (dark speckles): mirror it up.
                dir.y = abs(dir.y);
            #if defined(_WATER_WORLD_REFL)
                half mip = PerceptualRoughnessToMipmapLevel(perceptual);
                float3 sampleDir = WaterBoxProject(float3(dir), positionWS);
                return SAMPLE_TEXTURECUBE_LOD(_WorldReflection, sampler_WorldReflection, sampleDir, mip).rgb;
            #else
                return GlossyEnvironmentReflection(dir, positionWS, perceptual, 1.0h);
            #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 positionWS = input.positionWS;
                float2 p = positionWS.xz;
                float3 viewDir = normalize(GetWorldSpaceViewDir(positionWS));
                half3 V = half3(viewDir);

                // Baked lagoon data: bed height, shore distance, current.
                half4 lagoon = SAMPLE_TEXTURE2D(_LagoonTex, sampler_LinearClamp, (p - _LagoonRect.xy) * _LagoonRect.zw);
                float depth = max(_WaterLevel - lagoon.r, 0.0);
                float shoreDist = lagoon.g;
                float2 flow = lagoon.ba * _WaterCurrent;
                float speed = length(flow);
                half laneMask = half(saturate(speed / _ShoreFoam.z));
            #if defined(_WATER_COAST)
                shoreDist = SAMPLE_TEXTURE2D(_CoastTex, sampler_LinearClamp, (p - _CoastRect.xy) * _CoastRect.z).r * _CoastRect.w;
                // Keep near detail in the seated view; trade distant normal detail for roughness, not lake-wide bands.
                float viewMetres = length(p - _WorldSpaceCameraPos.xz);
                half distant = half(smoothstep(9.0, 67.0, viewMetres));
                half resolved = lerp(1.0h, 0.48h, distant);
                // Two broad, nonparallel fields; these only modulate the optics, never displace the surface.
                float wind1 = dot(p, float2(0.38, 0.21));
                float wind2 = dot(p, float2(-0.22, 0.51));
                half gust = half(sin(wind1 + 1.2 * sin(wind2 + _WaterTime * 0.094) + _WaterTime * 0.17));
            #else
                const half resolved = 1.0h;
            #endif

                // Macro layer: cascade A, frame 0, at a large scale rotated 37 deg (~17 m). It only adds its own small
                // slope and modulates ripple strength / roughness (wind patches); it never warps the ripple UVs (domain
                // warping smeared them into marble swirls, user report 2026-12-12). Uniform control flow (implicit mips).
                float2 pm = WaterRotate(p, 0.8, 0.6) * _MacroParams.x + _MacroParams.zw * _WaterTime;
                half2 macroEnc = SAMPLE_TEXTURE2D_ARRAY(_RippleA, sampler_TrilinearRepeat, pm, 0).rg * 2.0h - 1.0h;
                half2 macroSlope = WaterSlopeToWorld(macroEnc, 0.8h, 0.6h) * half(_RippleAParams.y * _MacroParams.y);
                // 0 = calm patch (glassy), 1 = rippled patch (cat's-paws), ~5-10 m wide; variance scale between them.
                half windPatch = saturate(0.5h + macroEnc.x * 3.2h);
                half varScale = lerp(half(_WindPatchVar.x), half(_WindPatchVar.y), windPatch);
                half ampScale = sqrt(varScale);

                // Two-phase flow advection of the ripple UVs (currents), crossfaded so the reset of one phase is hidden
                // by the other (period divides the 600 s water time wrap). Still water: one phase.
                float cycle = _WaterTime / _FlowPeriod;
                float f0 = frac(cycle);
                float f1 = frac(cycle + 0.5);
                half w0 = half(1.0 - abs(2.0 * f0 - 1.0));
                half w1 = half(1.0) - w0;
                float2 q0 = p - flow * (f0 * _FlowPeriod);
                float2 q1 = p - flow * (f1 * _FlowPeriod);

                float2 uvA0 = WaterRotate(q0, _RippleRot.x, _RippleRot.y) * _RippleAParams.x;
                float2 uvA1 = WaterRotate(q1, _RippleRot.x, _RippleRot.y) * _RippleAParams.x;
                float2 uvB0 = WaterRotate(q0, _RippleRot.z, _RippleRot.w) * _RippleBParams.x;
                float2 uvB1 = WaterRotate(q1, _RippleRot.z, _RippleRot.w) * _RippleBParams.x;
                // Anti-repetition (user report 2026-12-12: "the water has only one pattern"): each cascade is read a
                // second time on another rotation (A: 78 deg, B: 7 deg), another scale (x1.27 / x0.83, not a rational
                // ratio of the tile), a tile offset and half a loop later in time, and the two uncorrelated fields are
                // summed with weights 1/sqrt(2) each, so the slope variance (the bookkeeping below) is unchanged while the
                // 5.3 m / 1.37 m tiles no longer repeat. Cost: +2 fetches per cascade (still water 9 -> 13).
                float2 uvA20 = WaterRotate(q0, 0.20791, 0.97815) * (_RippleAParams.x * 1.27) + float2(0.37, 0.61);
                float2 uvA21 = WaterRotate(q1, 0.20791, 0.97815) * (_RippleAParams.x * 1.27) + float2(0.37, 0.61);
                float2 uvB20 = WaterRotate(q0, 0.99255, 0.12187) * (_RippleBParams.x * 0.83) + float2(0.53, 0.29);
                float2 uvB21 = WaterRotate(q1, 0.99255, 0.12187) * (_RippleBParams.x * 0.83) + float2(0.53, 0.29);

                // Animation frames: _WaterTime * frames per second wraps to a whole number of loops at 600 s.
                float frA = _WaterTime * _RippleAParams.w;
                float iA0 = fmod(floor(frA), _RippleAParams.z);
                float iA1 = fmod(iA0 + 1.0, _RippleAParams.z);
                half wA = half(frac(frA));
                float iA20 = fmod(iA0 + floor(_RippleAParams.z * 0.5), _RippleAParams.z);
                float iA21 = fmod(iA20 + 1.0, _RippleAParams.z);
                float frB = _WaterTime * _RippleBParams.w;
                float iB0 = fmod(floor(frB), _RippleBParams.z);
                float iB1 = fmod(iB0 + 1.0, _RippleBParams.z);
                half wB = half(frac(frB));
                float iB20 = fmod(iB0 + floor(_RippleBParams.z * 0.5), _RippleBParams.z);
                float iB21 = fmod(iB20 + 1.0, _RippleBParams.z);

                // Derivatives outside the branch so mip selection stays defined; the branch is spatially coherent.
                float2 gA = ddx(uvA0), hA = ddy(uvA0), gB = ddx(uvB0), hB = ddy(uvB0);
                float2 gA2 = ddx(uvA20), hA2 = ddy(uvA20), gB2 = ddx(uvB20), hB2 = ddy(uvB20);
                bool still = dot(flow, flow) < 1e-4;
                half2 eA;
                half2 eB;
                half2 eA2;
                half2 eB2;
                [branch] if (still)
                {
                    eA = WATER_CASCADE(_RippleA, uvA0, gA, hA, iA0, iA1, wA);
                    eB = WATER_CASCADE(_RippleB, uvB0, gB, hB, iB0, iB1, wB);
                    eA2 = WATER_CASCADE(_RippleA, uvA20, gA2, hA2, iA20, iA21, wA);
                    eB2 = WATER_CASCADE(_RippleB, uvB20, gB2, hB2, iB20, iB21, wB);
                }
                else
                {
                    eA = WATER_CASCADE(_RippleA, uvA0, gA, hA, iA0, iA1, wA) * w0 + WATER_CASCADE(_RippleA, uvA1, gA, hA, iA0, iA1, wA) * w1;
                    eB = WATER_CASCADE(_RippleB, uvB0, gB, hB, iB0, iB1, wB) * w0 + WATER_CASCADE(_RippleB, uvB1, gB, hB, iB0, iB1, wB) * w1;
                    eA2 = WATER_CASCADE(_RippleA, uvA20, gA2, hA2, iA20, iA21, wA) * w0 + WATER_CASCADE(_RippleA, uvA21, gA2, hA2, iA20, iA21, wA) * w1;
                    eB2 = WATER_CASCADE(_RippleB, uvB20, gB2, hB2, iB20, iB21, wB) * w0 + WATER_CASCADE(_RippleB, uvB21, gB2, hB2, iB20, iB21, wB) * w1;
                }
                const half invSqrt2 = 0.70710678h;
                half2 sA = (WaterSlopeToWorld(eA * 2.0h - 1.0h, half(_RippleRot.x), half(_RippleRot.y))
                    + WaterSlopeToWorld(eA2 * 2.0h - 1.0h, 0.20791h, 0.97815h)) * (half(_RippleAParams.y) * invSqrt2);
                half2 sB = (WaterSlopeToWorld(eB * 2.0h - 1.0h, half(_RippleRot.z), half(_RippleRot.w))
                    + WaterSlopeToWorld(eB2 * 2.0h - 1.0h, 0.99255h, 0.12187h)) * (half(_RippleBParams.y) * invSqrt2);

                // Variance bookkeeping (WaterOptics.SubPixelVariance): the pixel footprint along the view decides which
                // waves the normal can show. Each cascade keeps waves longer than 4 footprints (2x Nyquist margin against
                // VR shimmer; the mips already removed those shorter than ~2) and hands the rest to sigma^2. The fraction is
                // linear in log2 of the cutoff (equal variance per octave). Total variance is the same at every distance.
                float2 dpx = ddx(p);
                float2 dpy = ddy(p);
                float lf = log2(max(max(length(dpx), length(dpy)), 1e-4));
                float invA = 1.0 / (_RippleBand.y - _RippleBand.x);
                float invB = 1.0 / (_RippleBand.w - _RippleBand.z);
                half F2A = half(saturate((_RippleBand.y - (lf + 1.0)) * invA));
                half F4A = half(saturate((_RippleBand.y - (lf + 2.0)) * invA));
                half F2B = half(saturate((_RippleBand.w - (lf + 1.0)) * invB));
                half F4B = half(saturate((_RippleBand.w - (lf + 2.0)) * invB));
                half keepA = sqrt(saturate(F4A / max(F2A, 1e-3h)));
                half keepB = sqrt(saturate(F4B / max(F2B, 1e-3h)));
                half2 detail = (sA * keepA + sB * keepB) * (ampScale * resolved);
                half fade = input.waveFade;
                // Per-axis variances (float: they are ~1e-3, fp16 keeps them but loses the small differences).
                float varRipple = varScale * (_SlopeVar.x + _SlopeVar.y + _SlopeVar.z);
                float varSub = varScale * (_SlopeVar.x * (1.0 - F4A * resolved * resolved)
                    + _SlopeVar.y * (1.0 - F4B * resolved * resolved) + _SlopeVar.z)
                    + _SlopeVar.w * (1.0 - fade) + _WindPatchVar.z * laneMask;
                float sigmaSub = sqrt(varSub);
                // Fresnel sigma: the Fresnel normal below carries no ripples, so all ripple variance counts there.
                float sigmaF = sqrt(varRipple + _SlopeVar.w * (1.0 - fade) + _WindPatchVar.z * laneMask);

                half3 ng = input.normalWS;
                // Geometric + macro normal: Fresnel and the refracted path (no perturbed-normal Fresnel spikes near the
                // boat, where the reflection must stay at the physical 2-10 %).
                half3 nF = normalize(half3(ng.x - macroSlope.x, ng.y, ng.z - macroSlope.y));
                // Detailed normal: reflection direction and glint only (slope -> normal = (-sx, 1, -sz)). It never shades
                // the body: lighting the body colour per ripple facet is what made the water read as moulded candy
                // (user report 2026-12-12); the body is a volume.
                half3 n = normalize(half3(ng.x - macroSlope.x - detail.x, ng.y, ng.z - macroSlope.y - detail.y));
            #if defined(_WATER_COAST)
                // The old use of displaced geometric slope across the entire optical model reproduced broad wave
                // stripes, even with glint off. Geometry still follows the CPU WaveSet; only the optical normal changes.
                half patchVariance = lerp(0.58h, 1.0h, gust * 0.5h + 0.5h);
                half2 surfaceSlope = (sA * keepA * 0.67h + sB * keepB * 1.25h) * resolved * ampScale * patchVariance;
                nF = normalize(half3(-surfaceSlope.x * 0.11h, 1.0h, -surfaceSlope.y * 0.11h));
                n = normalize(half3(-surfaceSlope.x, 1.0h, -surfaceSlope.y));
            #endif

                // Irradiance (no self-lit colour): sun scaled by its elevation + ambient SH from above, relative to the
                // reference light of the palette.
                Light mainLight = GetMainLight();
                half3 L = half3(mainLight.direction);
                // Main-light shadow (the boat, landmarks): it removes the sun's part of the body light and the glint.
                // The sky reflection is not shadowed.
            #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                half sunShadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
                sunShadow = lerp(sunShadow, 1.0h, GetMainLightShadowFade(positionWS));
            #else
                half sunShadow = 1.0h;
            #endif
                half invRef = half(1.0 / max(_IrradianceRef.x, 1e-3));
                half3 irrSun = half3(mainLight.color) * (saturate(L.y) * invRef);
                half3 irrSky = max(half3(SampleSH(half3(0.0h, 1.0h, 0.0h))), 0.0h) * invRef;
                half3 irr = irrSun * sunShadow + irrSky;
                half irrLum = dot(irrSun + irrSky, half3(0.2126h, 0.7152h, 0.0722h));

                // Water body: per-channel Beer-Lambert over the baked depth (WaterAbsorption). Path = depth / cos(refracted
                // view angle) + depth (down-welling light to the bed). The colour depends on depth, view path and
                // irradiance only - no ripple-normal term (no per-facet shading, no crest tint).
                half ndvF = saturate(dot(nF, V));
                float cosT = sqrt(max(1.0 - (1.0 - float(ndvF) * float(ndvF)) / (1.333 * 1.333), 1e-4));
                float path = depth / cosT + depth;
                half3 T = half3(exp(-_Absorption.xyz * path));
                half Tbar = dot(T, half3(1.0h / 3.0h, 1.0h / 3.0h, 1.0h / 3.0h));
                // Single scattering in a deep volume (float: unit vectors). Sun part: mu0 / (mu0 + mu) times a forward
                // phase lobe on the angle between the refracted sun ray and the refracted view ray - brighter towards a
                // low sun, darker looking away and straight down. Sky part: diffuse light from above (mean cosine 0.75).
                // Both are 1 where mu = mu0 / mu = 0.75. Look term: steep views see into the dark depth.
                float3 viewRefr = refract(-viewDir, float3(nF), 1.0 / 1.333);
                float muV = max(-viewRefr.y, 0.05);
                float3 sunRefr = refract(-normalize(float3(L.x, max(L.y, 0.05), L.z)), float3(0.0, 1.0, 0.0), 1.0 / 1.333);
                float mu0 = -sunRefr.y;
                half forward = half(saturate(0.5 - 0.5 * dot(sunRefr, viewRefr)));
                half sunScatter = half(2.0 * mu0 / (mu0 + muV)) * (half(_BodyScatter.x) + half(_BodyScatter.y) * forward * forward);
                half skyScatter = half(1.5 / (0.75 + muV));
                half depthShade = lerp(half(_BodyScatter.z), 1.0h, 1.0h - ndvF);
                half3 inscatter = _DeepColor.rgb * (irrSun * (sunShadow * sunScatter) + irrSky * skyScatter) * depthShade;
                half3 bedLit = half3(_BedColor.rgb) * irr;
                half3 body = inscatter * (1.0h - T) + bedLit * T;
            #if defined(_WATER_OPAQUE)
                // Opaque: the bed term is painted in (no real bed behind).
                half3 P = body;
                half A = 1.0h;
            #else
                // Transparent: the real bed shows through with weight Tbar (alpha = 1 - Tbar); the premultiplied colour
                // is the body minus the bed estimate that the blend adds back (per-channel absorption with one alpha).
                half3 P = max(body - half3(_BedEstimate.rgb) * irr * Tbar, 0.0h);
                half A = 1.0h - Tbar;
            #endif

                // Surface reflection: rough-surface Fresnel (Bruneton) on the Fresnel normal.
                half fr0 = half(_FresnelF0);
                half m = 1.0h - ndvF;
                half m5 = m * m * m * m * m;
                half fresnel = fr0 + (1.0h - fr0) * m5 * half(exp(-2.69 * sigmaF) / (1.0 + 22.7 * sigmaF * sqrt(sigmaF)));
                // Currents are rougher and less mirror-like: the lane stays readable at grazing angles.
                fresnel *= 1.0h - 0.45h * laneMask;

                // Reflection lobe: alpha from the unresolved slope. The smear along the view plane is ~1/cos larger than
                // across it, so the mip follows the across extent (alpha * n.v) and 3 taps spread along the view
                // (normal tilted by 0, +-sqrt(3) sigma toward the viewer: 3-point Gauss-Hermite, weights 2/3, 1/6, 1/6).
                half ndv = saturate(dot(n, V));
                float alpha = 1.41421356 * sigmaSub;
                half3 r0 = reflect(-V, n);
            #if defined(_WATER_COAST)
                // View-dependent, not ripple-dependent at the horizon. Sampling above the sharp sky transition
                // stops each shallow crest from flipping between luminous cloud and dark horizon. One cubemap tap.
                half3 skyDir = normalize(half3(-V.x + n.x * 0.16h,
                    max(0.095h, V.y * 0.72h) + gust * 0.012h, -V.z + n.z * 0.16h));
                half3 refl = WaterReflection(skyDir, positionWS, 0.51h + distant * 0.14h);
                half facet = (eA.y - eA2.x) * 0.85h + (eB.x - eB2.y) * 0.54h;
                half micro = facet * (1.0h - distant) * (0.33h + 0.31h * patchVariance);
                refl *= 0.89h + (0.18h * gust + micro);
                half flatNdotV = saturate(V.y);
                half grazing = 1.0h - flatNdotV;
                // Cold green/grey depth in the foreground, silvery mauve at the horizon, broken cloudy patches between.
                fresnel = lerp(0.035h, 0.61h, grazing * grazing * grazing) * (0.92h + gust * 0.08h);
                P *= lerp(half3(0.62h, 0.86h, 0.79h), half3(0.86h, 0.97h, 0.94h), distant);
                P *= 0.94h + gust * 0.10h + micro * 0.30h;
            #elif defined(_WATER_REFL_STRETCH)
                half perceptual = half(sqrt(max(alpha * max(float(ndv), _ReflectionParams.z), 1e-4)));
                half3 tV = half3(normalize(float3(viewDir.x, 0.0, viewDir.z) + float3(1e-5, 0.0, 0.0)));
                half spread = half(_ReflectionParams.y * sigmaSub);
                half3 rP = reflect(-V, normalize(n + tV * spread));
                half3 rM = reflect(-V, normalize(n - tV * spread));
                half3 refl = (WaterReflection(r0, positionWS, perceptual) * 4.0h
                    + WaterReflection(rP, positionWS, perceptual) + WaterReflection(rM, positionWS, perceptual)) * (1.0h / 6.0h);
            #else
                half perceptual = half(sqrt(max(alpha * sqrt(max(float(ndv), _ReflectionParams.z)), 1e-4)));
                half3 refl = WaterReflection(r0, positionWS, perceptual);
            #endif
            #if defined(_WATER_WORLD_REFL)
                // The world cubemap was baked under the reference light: follow the scene's light level (night, presets).
                refl *= clamp(irrLum * half(_IrradianceRef.x / max(_IrradianceRef.y, 1e-3)), 0.0h, 1.5h);
            #endif
                refl *= half(_ReflectionParams.x);
                P = P * (1.0h - fresnel) + refl * fresnel;
                A = A * (1.0h - fresnel) + fresnel;

                // Sun glint: GGX on the detailed normal with alpha from the unresolved variance only. Near, the resolved
                // ripples carry the slope, so the lobe is narrow and the glint breaks into many small irregular sparkles
                // inside the glitter envelope; far, sigma grows and the path widens. Fresnel at the half vector, soft
                // shoulder (peak _SunSpec.y; the intensity _SunSpec.x keeps the saturated cores small). Only the sun makes glints - sky / ambient light reaches
                // the surface through the Fresnel-weighted reflection alone (no extra specular sheen). A high sun glints
                // less (04-art-direction "Specular": visible at low sun).
                // n.h in float: the GGX core of smooth water is narrower than fp16 resolution near 1.
                float3 H = SafeNormalize(float3(L) + viewDir);
                float nh = saturate(dot(float3(n), H));
                half lh = half(saturate(dot(float3(L), H)));
                // float, not half: a^2 and dd^2 underflow fp16 for smooth water (Adreno runs half as fp16).
                float a = max(alpha, 0.0064); // alpha >= 0.08^2: no single-pixel fireflies (VR shimmer)
                float a2 = a * a;
                float dd = nh * nh * (a2 - 1.0) + 1.00001;
                float spec = a2 / (dd * dd * max(0.1, float(lh) * float(lh)) * (4.0 * a + 2.0));
                half fh = fr0 + (1.0h - fr0) * pow(1.0h - lh, 5.0h);
                half glintRaw = half(min(spec * float(fh) * saturate(dot(n, L)) * _SunSpec.x, 64.0));
                half glintMax = half(_SunSpec.y);
                half glint = glintMax * (1.0h - exp2(-glintRaw / glintMax));
                glint *= lerp(1.0h, 0.4h, half(smoothstep(0.5, 0.87, L.y))); // full up to 30 deg sun, 40 % at 60 deg
                glint *= sunShadow;

                // Foam: shore band (solid up to _ShoreFoam.x, noisy fade to _ShoreFoam.y) + streaks inside currents.
                float2 dir = flow / max(speed, 1e-4);
                float2 perp = float2(-dir.y, dir.x);
                float2 s0 = float2(dot(q0, dir) * _FoamParams.y, dot(q0, perp)) * _FoamParams.x;
                float2 s1 = float2(dot(q1, dir) * _FoamParams.y, dot(q1, perp)) * _FoamParams.x;
                // Linear in the current speed (not a step): the lane edges follow the 6 m ramp of the CurrentField.
                half inCurrent = laneMask;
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
                half shoreNoise = (eA.x * 2.0h - 1.0h) * 1.6h;
                // Capped opacity: the waterline band is a soft, lit off-white fringe, never a white stripe (user report).
                half shore = (1.0h - half(smoothstep(_ShoreFoam.x, _ShoreFoam.y, shoreDist + shoreNoise * 0.4h * _FoamParams.w))) * half(_ShoreFoam.w);
            #if defined(_WATER_COAST)
                // Light catches little arcs of wash against the wet rock; nothing is stamped across open sea.
                half tide = half(sin(wind1 * 4.7 + wind2 * 1.6 + _WaterTime * 1.2));
                half lace = half(smoothstep(0.32, 0.66, eA.y * 0.54h + eB2.x * 0.46h + tide * 0.06h));
                half shelf = 1.0h - half(smoothstep(0.12, 1.23, shoreDist + eA.x * 0.06h));
                half wash = 1.0h - half(smoothstep(0.12, 0.59, shoreDist + tide * 0.11h + (eB2.y - 0.5h) * 0.27h));
                half contact = 1.0h - half(smoothstep(0.035, 0.31, shoreDist));
                P = lerp(P, P * half3(0.75h, 0.91h, 0.77h) + half3(0.013h, 0.022h, 0.014h), shelf * 0.52h);
                P *= 1.0h - 0.34h * contact;
                shore = min(0.38h, wash * (0.085h + 0.31h * lace) + 0.085h * contact);
                glint *= (0.48h + 0.52h * patchVariance) * lerp(1.0h, 0.70h, distant) * (1.0h - shelf * 0.7h);
            #endif
                half foam = saturate(max(streak, shore));
                // Flowing water reads a little lighter even where no streak crosses (the current is visible from afar).
                half laneTint = inCurrent * 0.3h;
                P = lerp(P, _ShallowColor.rgb * irr, laneTint);
                A = lerp(A, 1.0h, laneTint);
                P = lerp(P, _FoamColor.rgb * min(irr, 1.0h), foam);
                A = lerp(A, 1.0h, foam);
                // Sun colour (per mood preset) slightly warmed towards sky peach #F6C9A8, scaled by the sun's own light
                // level against the reference (dim at night), never pure white. Additive light: premultiplied, no alpha.
                half3 sunCol = half3(mainLight.color);
                half sunLevel = saturate(dot(sunCol, half3(0.2126h, 0.7152h, 0.0722h)) / half(max(_IrradianceRef.x, 1e-3)));
                sunCol /= max(1.0h, max(sunCol.r, max(sunCol.g, sunCol.b))); // hue
                P += lerp(sunCol, half3(0.965h, 0.788h, 0.659h), 0.35h) * glint * sunLevel * (1.0h - foam);

            #if defined(_WATER_OPAQUE)
                A = 1.0h;
            #endif
                // Fog on premultiplied colour: the fog colour is weighted by the coverage too.
                P = MixFogColor(P, half3(unity_FogColor.rgb) * A, input.fogFactor);
                return half4(P, A);
            }
            ENDHLSL
        }
    }
}
