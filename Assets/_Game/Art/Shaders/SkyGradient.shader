// Skybox (ported from RowingGame, its region 1 "calm dusk" look): 3-color vertical gradient + a soft sun glow (peach
// horizon → gray-violet), plus an optional cloud layer: one cubemap from the
// Stylized Skyboxes pack, tinted per region, turning slowly around Y and faded back into the gradient toward the
// horizon, so the horizon still equals the fog color (04-art-direction "Mist"). Values: SkyBuilder.
// Cost with clouds: 1 sample (cube, mip 0 — the pack has no mips and is magnified on Quest), no loops, no discard.
// The pack's painted sun/moon can be painted over (_CloudHole, filled with the pack sky color around it) where the
// region has its own.
Shader "MyVrGame/SkyGradient"
{
    Properties
    {
        _TopColor("Top", Color) = (0.49, 0.55, 0.72, 1)
        _HorizonColor("Horizon", Color) = (0.96, 0.79, 0.65, 1)
        _BottomColor("Below Horizon", Color) = (0.36, 0.42, 0.55, 1)
        _HorizonSharpness("Horizon Sharpness", Range(0.5, 8)) = 2.5
        _SunColor("Sun Glow (alpha = strength)", Color) = (1, 0.89, 0.72, 0.6)
        _SunDirection("Sun Direction (world, toward the sun)", Vector) = (0.3, 0.15, 0.95, 0)
        _SunSize("Sun Glow Size", Range(1, 256)) = 24
        _SunHalo("Sun Halo (tight bright glow, × glow colour)", Range(0, 2)) = 0

        [Toggle(_CLOUDS)] _Clouds("Cloud Layer", Float) = 0
        [NoScaleOffset] _CloudCube("Cloud Sky (cubemap)", Cube) = "black" {}
        _CloudTint("Cloud Tint (rgb, multiplies the pack sky)", Color) = (1, 1, 1, 1)
        _CloudStrength("Cloud Strength (blend over the gradient)", Range(0, 1)) = 0.8
        _CloudExposure("Cloud Exposure", Range(0.2, 3)) = 1
        _CloudSaturation("Cloud Saturation", Range(0, 1.5)) = 1
        _CloudContrast("Cloud Contrast (around 0.5, after exposure)", Range(0.5, 4)) = 1
        _CloudFade("Horizon Fade Height (sin of elevation)", Range(0.01, 0.6)) = 0.12
        _CloudYaw("Cloud Yaw (deg)", Float) = 0
        _CloudSpeed("Cloud Drift (deg/s)", Range(0, 1)) = 0.15
        _CloudHole("Hidden Pack Sun/Moon (xyz = dir in pack space, w = cos inner radius; off = 3)", Vector) = (0, 1, 0, 3)
        _CloudHoleOuter("Hidden Pack Sun/Moon cos outer radius", Float) = 2
        _CloudHoleColor("Hidden Pack Sun/Moon fill (linear, pack space)", Vector) = (0, 0, 0, 0)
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
            // multi_compile, not shader_feature: a later time-of-day / weather system may set it at runtime on a copy of M_Sky,
            // so the build must keep the variant whatever state the M_Sky asset was saved in.
            #pragma multi_compile_local _ _CLOUDS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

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
                half4 _CloudCube_HDR; // decode instructions Unity fills for the cubemap (RGBM on ASTC)
                half4 _CloudTint;
                half _CloudStrength;
                half _CloudExposure;
                half _CloudSaturation;
                half _CloudContrast;
                half _CloudFade;
                float _CloudYaw;
                float _CloudSpeed;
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
                float3 dir : TEXCOORD0; // float: the sun halo needs it (see frag)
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
                // Turn the cloud sky around Y per vertex (the sky mesh is dense enough; the fragment stays 1 sample).
                // fmod keeps the angle small so float precision holds over long sessions.
                float a = radians(fmod(_CloudYaw + _Time.y * _CloudSpeed, 360.0));
                float s, c;
                sincos(a, s, c);
                float3 p = input.positionOS.xyz;
                output.cloudDir = float3(c * p.x - s * p.z, p.y, s * p.x + c * p.z);
            #endif
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d = normalize(input.dir);
                half up = (half)saturate(d.y);
                half down = (half)saturate(-d.y);
                half3 sky = lerp(_HorizonColor.rgb, _TopColor.rgb, 1.0h - pow(1.0h - up, _HorizonSharpness));
            #if defined(_CLOUDS)
                // HDR source compressed to LDR ASTC is stored RGBM: decode (pass-through for float formats).
                half3 cloud = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_CloudCube, sampler_CloudCube, input.cloudDir, 0), _CloudCube_HDR);
                // The pack's own sun/moon would double the region's: paint it over with the pack sky color measured
                // around it (cos ≥ 2 = off).
                float hole = smoothstep(_CloudHoleOuter, _CloudHole.w, dot(normalize(input.cloudDir), _CloudHole.xyz));
                cloud = lerp(cloud, (half3)_CloudHoleColor.rgb, (half)hole);
                // Clamp after exposure: the grading below works on 0–1.
                cloud = saturate(cloud * _CloudExposure);
                cloud = saturate((cloud - 0.5h) * _CloudContrast + 0.5h);
                half luma = dot(cloud, half3(0.2126h, 0.7152h, 0.0722h));
                cloud = lerp(luma.xxx, cloud, _CloudSaturation) * _CloudTint.rgb;
                half fade = smoothstep(0.0h, _CloudFade, up);
                sky = lerp(sky, cloud, _CloudStrength * fade);
            #endif
                half3 color = lerp(sky, _BottomColor.rgb, saturate(down * 4.0h));
                // Wide glow + a tight halo (16× narrower) so the sun/moon has a bright centre without a hard disc.
                // float: near cos = 1 a half steps ~0.0005, which the halo's exponent (16 × _SunSize ≈ 380) turns into
                // visible rings. The halo pow also runs where _SunHalo is 0 (~2 ALU, no branch or variant for that).
                float cosSun = saturate(dot(d, normalize(_SunDirection.xyz)));
                half sun = (half)(pow(cosSun, (float)_SunSize) * _SunColor.a + pow(cosSun, (float)_SunSize * 16.0) * _SunHalo);
                color += sun * _SunColor.rgb;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
