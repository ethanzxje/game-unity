Shader "MyVrGame/Sea1Slate"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Stone photo grain (luminance)", 2D) = "gray" {}
        _BaseColor ("Stone tint", Color) = (1,1,1,1)
        _CoastalMoon ("Night response", Range(0,1))=0
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
        [HideInInspector] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "NaturalSlate"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _CoastalMoon;
                half4 _BaseColor;
                half _Cutoff;
                half _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS: POSITION;
                float3 normalOS: NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS: SV_POSITION;
                float3 positionWS: TEXCOORD0;
                half3 normalWS: TEXCOORD1;
                half fog: TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionWS = pos.positionWS;
                o.positionCS = pos.positionCS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float HashCell(float2 p)
            {
                float3 t = frac(float3(p.xyx) * 0.11969);
                t += dot(t, t.zyx + 19.19);
                return frac((t.x + t.y) * t.z);
            }

            float Field(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(HashCell(i), HashCell(i+float2(1,0)), f.x),
                            lerp(HashCell(i+float2(0,1)), HashCell(i+float2(1,1)), f.x), f.y);
            }

            half Grain(float2 p)
            {
                half3 photo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p).rgb;
                return dot(photo, half3(0.2126h, 0.7152h, 0.0722h));
            }

            half4 Frag(Varyings input): SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 p = input.positionWS;
                half3 n = normalize(input.normalWS);
                half broadFace = saturate(n.y);
                half3 w = abs(n);
                w *= w;
                w *= w;
                w /= max(w.x + w.y + w.z, 1e-4h);
                // Real repeatable microtexture, luminance only: geological color never comes from yellow flecks.
                half grains = w.x * Grain(p.zy * float2(0.58, 0.67))
                    + w.y * Grain(p.xz * 0.61) + w.z * Grain(p.xy * float2(0.57, 0.67));
                float basin = Field(p.xz * 0.20 + p.y * float2(0.10, 0.21));
                float joint = Field(float2(p.x * 0.89 + p.z * 0.58, p.y * 0.91 - p.z * .36));
                float fault = Field(float2(p.x * 1.66 + p.z * 2.19, p.y * .63 + p.x * .08));
                float bedding = (p.y + p.x * .08 - p.z * .06) * 1.31 + basin * 1.41 + joint * .30;
                float faceGrain = saturate((float(grains) - .064) * 6.7);
                // Distinct intersecting strata and cracks, not equally spaced bright stripes or yellow photo specks.
                half slate = half(smoothstep(.15,.86, basin * .69 + .31 * sin(bedding) + .15));
                half seams = half(smoothstep(.79,.97,fault) * smoothstep(.16,.55,joint));
                half bedLedge = half(smoothstep(.83,.97,abs(sin(bedding * 2.15)) * (.50 + .48 * joint)));
                half3 stone = lerp(half3(.285h,.303h,.312h), half3(.55h,.524h,.472h), slate);
                stone *= lerp(.54h, 1.44h, half(faceGrain)) * (1.0h - seams * .25h - bedLedge * .16h);
                // The height of the actual texture modulates the light as well as albedo, without another map fetch.
                // World-space surface gradient, bounded to keep tiny details from sparkling on mobile.
                float3 dpX = ddx(p);
                float3 dpY = ddy(p);
                float3 rx = cross(dpY, float3(n));
                float3 ry = cross(float3(n), dpX);
                float det = dot(dpX, rx);
                float height = faceGrain * .038 + (1.0 - seams) * .045 + (1.0 - bedLedge) * .022;
                float3 grad = sign(det) * (rx * ddx(height) + ry * ddy(height)) / max(abs(det), .00001);
                grad *= min(1.0, .75 / max(length(grad), .001));
                n = normalize(n - half3(grad));

                half moss = half(smoothstep(.56,.86,basin) * smoothstep(.45,.89,broadFace) * smoothstep(.93,2.80,p.y)) * .35h;
                stone = lerp(stone, half3(.205h,.266h,.139h) * (.76h + faceGrain * .38h), moss);
                half wet = 1.0h - half(smoothstep(.065,.85,p.y + (joint - .5) * .34));
                half oldTide = half(smoothstep(.05,.28,p.y) * (1.0 - smoothstep(.28,.65,p.y))) * half(smoothstep(.40,.76,joint));
                stone = lerp(stone, stone*half3(.64h,.69h,.71h), wet);
                stone = lerp(stone, half3(.52h,.55h,.53h), oldTide * .23h) * _BaseColor.rgb;

                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half lambert = saturate(dot(n,sun.direction));
                half3 sky = half3(SampleSH(n));
                half skyY = dot(sky, half3(.2126h,.7152h,.0722h));
                // Reflected light from pale stone and water is less blue than the open-sky probe.
                half3 diffuse=lerp(sky, skyY.xxx, lerp(.61h,.31h,_CoastalMoon));
                half3 day=max(diffuse,half3(.34h,.345h,.360h));
                half3 moon=clamp(diffuse,half3(.152h,.173h,.218h),half3(.200h,.234h,.303h));
                half3 ambient=lerp(day,moon,_CoastalMoon);
                half3 col = stone * (ambient + sun.color * (lambert * sun.shadowAttenuation * .83h));
                half3 eye = normalize(GetWorldSpaceViewDir(p));
                half fresnel = 1.0h - saturate(dot(n,eye));
                half NdotH = saturate(dot(n,normalize(eye+sun.direction)));
                half roughLobe = NdotH*NdotH;
                roughLobe *= roughLobe;
                roughLobe *= roughLobe;
                col += sun.color * roughLobe * sun.shadowAttenuation * lambert * lerp(.018h,.091h,wet);
                col += half3(.032h,.038h,.045h) * wet * fresnel * fresnel;
                return half4(MixFog(col,input.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
