Shader "MyVrGame/Sea1Slate"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Stone photo grain (luminance)", 2D) = "gray" {}
        [NoScaleOffset] _DetailNormal ("Split slate normal", 2D) = "bump" {}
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
            #pragma multi_compile _ LIGHTMAP_ON
            // Sea1 Showcase stone: occlusion baked into vertex colour R by Sea1RockBuilder (RockAmbientOcclusion.cs).
            #pragma shader_feature_local _SLATE_VERTEX_AO
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Sea1Grade.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailNormal);
            SAMPLER(sampler_DetailNormal);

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
                float2 lightmapUV:TEXCOORD1;
                half4 color: COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS: SV_POSITION;
                float3 positionWS: TEXCOORD0;
                half3 normalWS: TEXCOORD1;
                half fog: TEXCOORD2;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 3);
                half ao: TEXCOORD4;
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
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, o.lightmapUV);
                OUTPUT_SH(o.normalWS, o.vertexSH);
                #if defined(_SLATE_VERTEX_AO)
                    o.ao = input.color.r;
                #else
                    o.ao = 1.0h;
                #endif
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

            // Blend surface slopes in the same three planes as the grain. Neutral texels leave n unchanged.
            half3 SlateRelief(float3 p, half3 n, half3 w, float3 dx, float3 dy)
            {
                const float3 tile = float3(.57,.67,.58);
                float3 uv = p * tile;
                dx *= tile;
                dy *= tile;
                half2 x = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_DetailNormal, sampler_DetailNormal, uv.zy, dx.zy, dy.zy)).xy;
                half2 y = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_DetailNormal, sampler_DetailNormal, uv.xz, dx.xz, dy.xz)).xy;
                half2 z = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_DetailNormal, sampler_DetailNormal, uv.xy, dx.xy, dy.xy)).xy;
                half3 slope = half3(0, x.yx) * w.x + half3(y.x, 0, y.y) * w.y + half3(z, 0) * w.z;
                return slope - n * dot(n, slope);
            }

            half4 Frag(Varyings input): SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 p = CoastPosition(input.positionWS);
                half3 n = normalize(half3(CoastDirection(input.normalWS)));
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
                // Photo grain resolves to its mean once a pixel spans a grain (no stipple at Quest resolution).
                float foot = max(length(ddx(p)), length(ddy(p)));
                // Only partly: the mipmapped grain still carries face texture at range (never smooth blobs).
                faceGrain = lerp(faceGrain, .5, .46 * smoothstep(.006, .05, foot));
                // Distinct intersecting strata and cracks, not equally spaced bright stripes or yellow photo specks.
                half slate = half(smoothstep(.15,.86, basin * .69 + .31 * sin(bedding) + .15));
                half seams = half(smoothstep(.79,.97,fault) * smoothstep(.16,.55,joint));
                half bedLedge = half(smoothstep(.83,.97,abs(sin(bedding * 2.15)) * (.50 + .48 * joint)));
                // Blue-grey splits, oxidised bedding and pale worn edges use the same fields as the relief.
                half3 stone = lerp(half3(.131h,.155h,.183h), half3(.345h,.322h,.283h), slate);
                half iron = half(smoothstep(.58,.83,joint*.56 + fault*.32 + basin*.12));
                stone = lerp(stone, half3(.32h,.18h,.101h), iron * .54h);
                half edge = bedLedge * half(smoothstep(.24,.68,basin)) * (1.0h-seams);
                stone = lerp(stone, half3(.48h,.425h,.338h), edge*.58h);
                stone *= lerp(.73h,1.27h,half(faceGrain)) * (1.0h - seams*.42h - bedLedge*.13h);
                // The height of the actual texture modulates the light as well as albedo, without another map fetch.
                // World-space surface gradient, bounded to keep tiny details from sparkling on mobile.
                float3 dpX = ddx(p);
                float3 dpY = ddy(p);
                float3 rx = cross(dpY, float3(n));
                float3 ry = cross(float3(n), dpX);
                float det = dot(dpX, rx);
                // No grain in the height: its pixel-rate derivatives flipped normals between sun and sky (blue/yellow
                // stipple on the quay steps). Joints and ledges carry the relief; grain stays albedo only.
                float height = (1.0 - seams) * .045 + (1.0 - bedLedge) * .030;
                float3 grad = sign(det) * (rx * ddx(height) + ry * ddy(height)) / max(abs(det), .00001);
                grad *= min(1.0, .75 / max(length(grad), .001));
                #if defined(_SLATE_VERTEX_AO)
                    half relief = .29h * half(1.0 - smoothstep(.009, .045, foot));
                    [branch] if (relief > 0)
                        grad -= SlateRelief(p,n,w,dpX,dpY) * relief;
                #endif
                n = normalize(n - half3(grad));

                // Broken splash line. Exposed ledges hold ochre lichen, shaded faces a paler grey.
                float tideY = p.y + (joint - .5)*.38 + (basin - .5)*.34;
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                n = half3(CoastToWorldDirection(n));
                half lambert = saturate(dot(n,sun.direction));
                half dry = half(smoothstep(.64,1.5,tideY));
                half patch = half(smoothstep(.62,.78, .39*fault+.34*joint+.27*faceGrain));
                half3 lichen = lerp(half3(.398h,.402h,.321h),half3(.49h,.317h,.086h),saturate(lambert+broadFace*.45h));
                stone = lerp(stone,lichen,patch*dry*.66h);
                half moss = half(smoothstep(.56,.86,basin) * smoothstep(.45,.89,broadFace) * smoothstep(.93,2.80,p.y)) * .43h;
                stone = lerp(stone, half3(.205h,.266h,.139h) * (.76h + faceGrain * .38h), moss);
                half wet = 1.0h - half(smoothstep(.10,.92,tideY));
                half oldTide = half(smoothstep(.05,.28,tideY) * (1.0 - smoothstep(.28,.65,tideY))) * half(smoothstep(.40,.76,joint));
                // Wet base toward the palette's #4E4B4A, about half a metre above the waterline.
                // Partial: low reef rocks sit wholly inside the band and must stay readable stone, not black.
                stone = lerp(stone, half3(.084h,.090h,.093h) * (.78h + .44h * half(basin)), wet * .62h);
                stone = lerp(stone, half3(.52h,.55h,.53h), oldTide * .23h);
                // Wrack at the waterline: an irregular olive-brown band of weed, barnacle flecks in its lower part.
                // Only pixels near the waterline pay for the two extra fields (Field has no derivatives: safe to branch).
                [branch] if (tideY > -.30 && tideY < .68)
                {
                float wrackBand = smoothstep(-.30, .0, tideY) * (1.0 - smoothstep(.34, .68, tideY));
                float wrackBreak = Field(p.xz * 3.1 + p.y * 1.7 + float2(joint, basin) * 2.0);
                half wrack = half(wrackBand * smoothstep(.26, .56, wrackBreak) * (1.0 - .35 * broadFace));
                stone = lerp(stone, half3(.085h,.075h,.036h) * (.82h + half(basin) * .36h), wrack * .92h);
                [branch] if (tideY < .30)
                {
                    float barnBand = smoothstep(-.05, .06, tideY) * (1.0 - smoothstep(.16, .30, tideY));
                    float barnField = smoothstep(.62, .82, Field(p.xz * 17.0 + p.y * 13.0));
                    // At range the flecks merge into the continuous pale barnacle line (#B8B2A6) instead of vanishing.
                    barnField = lerp(barnField, .45, smoothstep(.003, .015, foot));
                    stone = lerp(stone, half3(.47h,.455h,.40h), half(barnBand * barnField * .7));
                }
                wet = max(wet, wrack * .6h);
                }
                stone *= _BaseColor.rgb;

                half3 sky = SAMPLE_GI(input.lightmapUV, input.vertexSH, n);
                #if defined(LIGHTMAP_ON)
                    // Baked indirect already holds occlusion from the geometry: vertex AO only adds contact detail.
                    // Bounce from stone and water is less blue than the open sky: same desaturation as the probe path.
                    half3 bakedFill = lerp(sky, dot(sky, half3(.2126h,.7152h,.0722h)).xxx, .45h);
                    // Low ledges see cool bounce off open water even where the GI atlas resolves no sky.
                    bakedFill = max(bakedFill, half3(.105h, .132h, .162h) * saturate(.55h - n.y));
                    half3 ambient = lerp(bakedFill, clamp(sky, half3(.152h,.173h,.218h), half3(.200h,.234h,.303h)), _CoastalMoon);
                    half aoFill = lerp(1.0h, input.ao, .6h);
                #else
                half skyY = dot(sky, half3(.2126h,.7152h,.0722h));
                // Reflected light from pale stone and water is less blue than the open-sky probe.
                half3 diffuse=lerp(sky, skyY.xxx, lerp(.61h,.31h,_CoastalMoon));
                half3 day=max(diffuse,half3(.34h,.345h,.360h));
                half3 moon=clamp(diffuse,half3(.152h,.173h,.218h),half3(.200h,.234h,.303h));
                half3 ambient=lerp(day,moon,_CoastalMoon);
                half aoFill = input.ao;
                #endif
                // Baked vertex occlusion darkens fill in joints fully, direct sun only partly (contact, not shadow).
                half ao = input.ao;
                half3 col = stone * (ambient * aoFill + sun.color * (lambert * sun.shadowAttenuation * .83h * lerp(1.0h, ao, .45h)));
                half3 eye = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = 1.0h - saturate(dot(n,eye));
                half NdotH = saturate(dot(n,normalize(eye+sun.direction)));
                half roughLobe = NdotH*NdotH;
                roughLobe *= roughLobe;
                roughLobe *= roughLobe;
                col += sun.color * roughLobe * sun.shadowAttenuation * lambert * lerp(.018h,.091h,wet);
                col += half3(.032h,.038h,.045h) * wet * fresnel * fresnel;
                return half4(MixFog(Sea1Grade(col),input.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BakePigment"
            Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex CoastMetaVert
            #pragma fragment CoastMetaFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Same UnityPerMaterial layout as the forward pass (SRP Batcher), and the material tint in the bounce.
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _CoastalMoon;
                half4 _BaseColor;
                half _Cutoff;
                half _Cull;
            CBUFFER_END
            #define COAST_BOUNCE_ALBEDO clamp(half3(.32h,.30h,.25h) * _BaseColor.rgb, .02h, .78h)
            #include "Sea1BounceMeta.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
