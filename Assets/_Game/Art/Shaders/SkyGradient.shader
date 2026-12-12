// Skybox for every time-of-day preset (04-art-direction.md "Mood per time of day"; values: TimeOfDayPreset, written by
// EnvironmentWriter). Cheap physically-motivated sky for Quest (one full-sky pass per eye, HDR off):
// - 3-color vertical gradient (horizon brighter and paler than the zenith, as Rayleigh scattering makes it);
// - belt of Venus: a pink band 3-20 deg high OPPOSITE a low sun (the Earth's shadow below it is the gradient);
// - cloud layer (_CLOUDS): one cubemap fetch of a cloud mask derived from the Stylized Skyboxes "Sunset" sky
//   (tools/art/cloud_mask.py: R = density, G = local shading). Clouds are RELIT per preset (lit / shade color + a
//   silver lining toward the sun), so one texture serves dawn, day, golden hour and night;
// - photo cloud layer (_CLOUDS + _CLOUDS_PHOTO, RowingGame's region 1 "calm dusk" look, user request 2026-12-12):
//   the Stylized Skyboxes "Sunset" HDRI itself (RGBM cube), graded (exposure, contrast, saturation, tint = _CloudLit,
//   strength = _CloudOpacity) and faded into the gradient above the horizon - still 1 cube sample. Every RowingGame
//   look (regions 1-7, 2026-12-12) uses this layer with its own HDRI (_CloudCube per preset); where a look has its
//   own sun / moon the HDRI's painted one is painted over (_CloudHole, filled with the HDRI sky color around it);
// - sun (or moon) disk with a soft edge, hidden behind clouds, plus a wide forward-scatter glow and a tight halo;
// - stars (_STARS, night only): procedural, one hash per ~1 deg cell, ~2 px points, faded at the horizon and behind
//   clouds;
// - 8-bit dither against gradient banding (HDR off on Quest).
// Horizon color = fog color (EnvironmentWriter), so far water melts into the sky without a seam.
// Cost: 1 cube sample (clouds), no loops, no discard; stars add ~20 ALU in the night variant only.
Shader "MyVrGame/SkyGradient"
{
    Properties
    {
        _TopColor("Top", Color) = (0.49, 0.55, 0.72, 1)
        _HorizonColor("Horizon (= fog color)", Color) = (0.96, 0.79, 0.65, 1)
        _BottomColor("Below Horizon", Color) = (0.36, 0.42, 0.55, 1)
        _HorizonSharpness("Horizon Sharpness", Range(0.5, 8)) = 2.5
        _SunColor("Sun Glow (alpha = strength)", Color) = (1, 0.89, 0.72, 0.6)
        _SunDirection("Sun Direction (world, toward the sun)", Vector) = (0.3, 0.15, 0.95, 0)
        _SunSize("Sun Glow Exponent", Range(1, 256)) = 24
        _SunHalo("Sun Halo (tight bright glow, × glow colour)", Range(0, 2)) = 0
        _SunDiskColor("Sun Disk (alpha = strength)", Color) = (1, 0.95, 0.85, 1)
        _SunDiskCos("Sun Disk edge cosines (x inner, y outer)", Vector) = (0.99999, 0.99997, 0, 0)
        _AntiSunColor("Belt of Venus (alpha = strength)", Color) = (0.85, 0.65, 0.7, 0)

        [Toggle(_CLOUDS)] _Clouds("Cloud Layer", Float) = 0
        [NoScaleOffset] _CloudMask("Cloud Mask (cube: R density, G shading)", Cube) = "black" {}
        _CloudLit("Cloud Lit Color", Color) = (1, 0.92, 0.85, 1)
        _CloudShade("Cloud Shade Color", Color) = (0.55, 0.5, 0.6, 1)
        _CloudCoverage("Cloud Coverage", Range(0, 1)) = 0.7
        _CloudOpacity("Cloud Opacity", Range(0, 1)) = 0.85
        _CloudFade("Horizon Fade Height (sin of elevation)", Range(0.01, 0.6)) = 0.08
        _CloudSilver("Silver Lining", Range(0, 2)) = 0.5
        _CloudYaw("Cloud Yaw (deg)", Float) = 0
        _CloudSpeed("Cloud Drift (deg/s)", Range(0, 1)) = 0.03
        [Toggle(_CLOUDS_PHOTO)] _CloudsPhoto("Photo Clouds (HDRI instead of the relit mask)", Float) = 0
        [NoScaleOffset] _CloudCube("Photo Cloud Sky (cube, RGBM)", Cube) = "black" {}
        _CloudExposure("Photo Cloud Exposure", Range(0.2, 8)) = 1
        _CloudSaturation("Photo Cloud Saturation", Range(0, 1.5)) = 1
        _CloudContrast("Photo Cloud Contrast (around 0.5, after exposure)", Range(0.5, 4)) = 1
        _CloudHole("Hidden HDRI Sun/Moon (xyz = dir in HDRI space, w = cos inner radius; off = 3)", Vector) = (0, 1, 0, 3)
        _CloudHoleOuter("Hidden HDRI Sun/Moon cos outer radius", Float) = 2
        _CloudHoleColor("Hidden HDRI Sun/Moon fill (linear, HDRI space)", Vector) = (0, 0, 0, 0)

        [Toggle(_STARS)] _Stars("Stars", Float) = 0
        _StarBrightness("Star Brightness", Range(0, 2)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }
        ZWrite Off
        Cull Off

        Pass
        {
            // No LightMode tag: URP draws the skybox with the default (SRPDefaultUnlit) pass only.
            Name "Sky"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            // multi_compile, not shader_feature: EnvironmentApplier switches them at runtime on a copy of M_Sky (stars
            // during a dusk → night blend), so the build must keep every variant whatever state M_Sky was saved in.
            #pragma multi_compile_local _ _CLOUDS
            #pragma multi_compile_local _ _STARS
            #pragma multi_compile_local _ _CLOUDS_PHOTO

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

            TEXTURECUBE(_CloudMask);
            SAMPLER(sampler_CloudMask);
            TEXTURECUBE(_CloudCube);
            SAMPLER(sampler_CloudCube);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _HorizonSharpness;
                half4 _SunColor;
                float4 _SunDirection;
                half _SunSize;
                half _SunHalo;
                half4 _SunDiskColor;
                float4 _SunDiskCos;
                half4 _AntiSunColor;
                half4 _CloudLit;
                half4 _CloudShade;
                half _CloudCoverage;
                half _CloudOpacity;
                half _CloudFade;
                half _CloudSilver;
                float _CloudYaw;
                float _CloudSpeed;
                half _StarBrightness;
                half4 _CloudCube_HDR; // decode instructions Unity fills for the cubemap (RGBM on ASTC)
                half _CloudExposure;
                half _CloudSaturation;
                half _CloudContrast;
                float4 _CloudHole;
                float _CloudHoleOuter;
                float4 _CloudHoleColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0; // float: the sun disk and halo need it (see frag)
            #if defined(_CLOUDS)
                float3 cloudDir : TEXCOORD1;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
            #if defined(_CLOUDS)
                // Turn the cloud sky around Y per vertex (the fragment stays 1 sample). fmod keeps the angle small so
                // float precision holds over long sessions.
                float a = radians(fmod(_CloudYaw + _Time.y * _CloudSpeed, 360.0));
                float s, c;
                sincos(a, s, c);
                float3 p = input.positionOS.xyz;
                output.cloudDir = float3(c * p.x - s * p.z, p.y, s * p.x + c * p.z);
            #endif
                return output;
            }

            // Dave Hoskins' hash13 (no sin: stable on mobile GPUs).
            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d = normalize(input.dir);
                half up = (half)saturate(d.y);
                half down = (half)saturate(-d.y);
                float cosSun = dot(d, _SunDirection.xyz); // unit vector from EnvironmentWriter (SunMath)

                half3 sky = lerp(_HorizonColor.rgb, _TopColor.rgb, 1.0h - pow(1.0h - up, _HorizonSharpness));

                // Belt of Venus: strongest straight opposite the sun, in a band peaking ~10 deg above the horizon.
                half anti = (half)saturate(-cosSun * 0.5 + 0.5);
                anti *= anti;
                half band = saturate(1.0h - abs(up - 0.17h) / 0.15h);
                sky = lerp(sky, _AntiSunColor.rgb, anti * band * _AntiSunColor.a);

            #if defined(_STARS)
                // One candidate star per cell of ~1 deg (64 cells per radian). The point is never smaller than ~1.5
                // pixels (fwidth = cell units per pixel, so it holds at the lower pixel density near the lens edge);
                // when widened, its brightness drops with the area so the star's energy stays the same and it does
                // not flicker with head motion. Hidden near the horizon (haze) and behind clouds (below).
                float3 sp = d * 64.0;
                float3 cell = floor(sp);
                float h = Hash13(cell);
                float3 offs = float3(Hash13(cell + 17.0), Hash13(cell + 31.0), Hash13(cell + 47.0)) * 0.6 + 0.2;
                float dist = length(sp - cell - offs);
                float radius = max(0.09, 1.5 * length(fwidth(sp)));
                float energy = (0.09 * 0.09) / (radius * radius);
                half star = (half)(saturate(1.0 - dist / radius) * energy * step(0.86, h) * (0.35 + 0.65 * frac(h * 91.7)));
                half starMask = smoothstep(0.03h, 0.2h, up);
            #endif

                half cloudCover = 0.0h;
                half glowCover = 0.0h; // how much the clouds dim the glow (the photo HDRI paints its own sun: none)
            #if defined(_CLOUDS) && defined(_CLOUDS_PHOTO)
                // RowingGame's cloud layer: the HDRI (its painted sun sits under the scene sun via _CloudYaw), graded on
                // 0-1 after exposure, tinted, blended over the gradient with a horizon fade (horizon stays the fog color).
                half3 photo = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_CloudCube, sampler_CloudCube, input.cloudDir, 0), _CloudCube_HDR);
                // The HDRI's own sun / moon would double the preset's: paint it over with the HDRI sky color measured
                // around it (cos >= 2 = off).
                float hole = smoothstep(_CloudHoleOuter, _CloudHole.w, dot(normalize(input.cloudDir), _CloudHole.xyz));
                photo = lerp(photo, (half3)_CloudHoleColor.rgb, (half)hole);
                photo = saturate(photo * _CloudExposure);
                photo = saturate((photo - 0.5h) * _CloudContrast + 0.5h);
                half luma = dot(photo, half3(0.2126h, 0.7152h, 0.0722h));
                photo = lerp(luma.xxx, photo, _CloudSaturation) * _CloudLit.rgb;
                cloudCover = _CloudOpacity * smoothstep(0.0h, _CloudFade, up);
                sky = lerp(sky, photo, cloudCover);
            #elif defined(_CLOUDS)
                half2 m = SAMPLE_TEXTURECUBE_LOD(_CloudMask, sampler_CloudMask, input.cloudDir, 0).rg;
                // Coverage thins the mask from its soft edges inward (1 = the whole mask).
                half threshold = 1.0h - _CloudCoverage;
                half dens = smoothstep(threshold, threshold + 0.35h, m.r);
                // Local shading of the source sky: 0.5 = average brightness of the area around it.
                half3 cloud = lerp(_CloudShade.rgb, _CloudLit.rgb, saturate(m.g * 1.6h - 0.3h));
                // Silver lining: thin cloud edges glow in the sun's color when the sun is behind them.
                half forward = (half)pow(saturate(cosSun), 6.0);
                cloud += _SunColor.rgb * forward * _CloudSilver * (1.25h - dens);
                half fade = smoothstep(0.0h, _CloudFade, up);
                cloudCover = dens * _CloudOpacity * fade;
                sky = lerp(sky, cloud, cloudCover);
                glowCover = cloudCover;
            #endif

            #if defined(_STARS)
                sky += star * starMask * _StarBrightness * (1.0h - cloudCover);
            #endif

                half3 color = lerp(sky, _BottomColor.rgb, saturate(down * 4.0h));

                // Sun: wide glow + tight halo (16x narrower) + disk. float: near cos = 1 a half steps ~0.0005, which the
                // halo exponent (16 x _SunSize) and the disk edge (~0.00003 wide) turn into rings.
                float c = saturate(cosSun);
                half glow = (half)(pow(c, (float)_SunSize) * _SunColor.a + pow(c, (float)_SunSize * 16.0) * _SunHalo);
                half disk = (half)smoothstep(_SunDiskCos.y, _SunDiskCos.x, cosSun) * _SunDiskColor.a;
                half visible = 1.0h - cloudCover;
                color += glow * _SunColor.rgb * (1.0h - 0.5h * glowCover) + disk * visible * _SunDiskColor.rgb;

                // Interleaved gradient noise, +-0.5 of an 8-bit step of the sRGB framebuffer (linear color space): dithered
                // in an approximate gamma space (sqrt / square), so dark night skies get one code of noise, not four.
                half noise = (half)frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                half3 g = sqrt(max(color, 0.0h)) + (noise - 0.5h) / 255.0h;
                color = g * g;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
