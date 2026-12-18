Shader "MyVrGame/Sea1Tuft"
{
    // Sea1 Showcase ground cover: crossed cards cut out with alpha-to-coverage (MSAA, no alpha blend, no sorting),
    // swaying on the shared water clock with the tip (uv.y, times vertex alpha: 0 = moss pad, never sways) and lit like
    // the rest of the coast (probe SH + sun).
    // No shadow caster: tufts are a few decimetres tall and their cost goes to coverage instead.
    Properties
    {
        _BaseMap("Blade atlas (alpha = coverage)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Cutoff("Coverage threshold", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Tuft"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite On
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Sea1Grade.hlsl"

            // Same sway as ReferenceCoast _COAST_WIND (FoliageWind.cs), weight from the card's height instead.
            #define TUFT_SWAY .037

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _WaterTime;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float2 seed : TEXCOORD1; // x: one random value per tuft (chunk) or per blade card
                float3 pivot : TEXCOORD2; // tuft root in object space: one fade distance for every vertex of a card
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 tint : TEXCOORD3;
                half fog : TEXCOORD4;
                half3 sh : TEXCOORD5;
                half fade : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                // Use a common head centre for LOD attenuation in both eyes. Keep larger shrubs a little longer.
                #if defined(USING_STEREO_MATRICES)
                    float3 observer = (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]) * .5;
                #else
                    float3 observer = GetCameraPositionWS();
                #endif
                float depth = distance(observer, TransformObjectToWorld(input.pivot));
                float fade = 1.0 - smoothstep(14.0, input.uv.x > .75 ? 27.0 : 24.0, depth);
                // Thin out whole cards instead of fading their coverage: with MSAA 2x a partial alpha-to-coverage
                // fade is a 50 % dither that crawls (art review, grove). Each card leaves at its own distance.
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float keep = frac(input.seed.x + frac(sin(dot(origin.xz, float2(12.9898, 78.233))) * 43758.5453));
                fade = fade > keep * .98 + .01 ? 1.0 : 0.0;
                float tip = input.uv.y * input.uv.y * input.color.a;
                const float2 dir = float2(.8,.6);
                float phase = dot(ws.xz, dir) * .35;
                float gust = .65 + .35 * sin(TWO_PI * _WaterTime / 30.0 - phase * .2);
                float bend = sin(TWO_PI * _WaterTime / 4.0 - phase) * .8 + sin(TWO_PI * _WaterTime / 2.5 - phase * 1.7) * .2;
                ws.xz += dir * (TUFT_SWAY * tip * gust * bend);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                // A dropped card leaves before rasterisation: all its vertices share the pivot, so the whole card
                // collapses outside the clip volume and costs no fragment work on the tile GPU (code review, grove11).
                if (fade < .5) o.positionCS = float4(2, 2, 2, 1);
                // Normals lean up so both faces of a card light like the ground under it (soft, painterly).
                o.normalWS = half3(normalize(lerp(TransformObjectToWorldNormal(input.normalOS), float3(0,1,0), .7)));
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.tint = input.color;
                o.fade = half(fade);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.sh = SampleSH(o.normalWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                // Sharpen coverage around the threshold so alpha-to-coverage gives clean, MSAA-resolved edges.
                half coverage = saturate((tex.a - _Cutoff) / max(fwidth(tex.a), .0001h) + .5h);
                coverage *= i.fade;
                clip(coverage - .01h);
                half3 albedo = tex.rgb * _BaseColor.rgb * i.tint.rgb;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 n = normalize(i.normalWS);
                half wrap = saturate(dot(n, sun.direction) * .6h + .4h);
                // Darker at the root: the base of a tuft sits in its own shade.
                half root = lerp(.74h, lerp(.39h, 1.0h, half(saturate(i.uv.y * 1.4))), i.tint.a);
                half3 col = albedo * root * (i.sh + sun.color * wrap * sun.shadowAttenuation * .8h);
                return half4(MixFog(Sea1Grade(col), i.fog), coverage);
            }
            ENDHLSL
        }
    }
}
