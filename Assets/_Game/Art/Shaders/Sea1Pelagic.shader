// Sea1 only: physically separated bottom return, volume attenuation, rough surface and local sky/land reflection.
Shader "MyVrGame/Sea1Pelagic"
{
    Properties
    {
        [NoScaleOffset] _Bathymetry ("Metric seabed and shore (RGBA)", 2D) = "white" {}
        _CoastalMoon ("Night optics", Range(0,1))=0
        _CoastFinish ("Broken, matte open-sea optics",Range(0,1))=0
        _TransmissionLift ("Brighter diffuse water column",Range(0,1))=0
        [HideInInspector] _CoastQAMode ("Optics QA view", Float)=0
        _BathymetryRect ("Atlas minimum, inverse size, metres encoded", Vector) = (-96,-96,0.005208333,26)
        [NoScaleOffset] _SandFilm ("Signed sand grade (R) and coverage (G)", 2D) = "black" {}
        _SandFilmRect ("Sand film minimum XZ, inverse size, metres encoded", Vector) = (0,0,0,3.2)
        [NoScaleOffset] _BedGrain ("Submerged shale and gravel luminance", 2D) = "gray" {}
        [NoScaleOffset] _RippleA ("Moving gravity-capillary slopes", 2DArray) = "" {}
        [NoScaleOffset] _RippleB ("Moving capillary slopes", 2DArray) = "" {}
        _RippleAParams ("A image scale, slope range, frames, Hz", Vector) = (0.18868,0.155,96,16)
        _RippleBParams ("B image scale, slope range, frames, Hz", Vector) = (0.72993,0.174,48,32)
        [NoScaleOffset] _ClassicDawnEnv ("Original dawn sky ambient", Cube) = "" {}
        [NoScaleOffset] _GiltSeaAmbient ("Sea1 sunless dawn reflection",Cube) = "" {}
        _ClassicEnvYaw ("Original sky yaw (cos, sin)",Vector)=(1,0,0,0)
        [NoScaleOffset] _HomeEnv ("Home harbour static reflection", Cube) = "" {}
        [NoScaleOffset] _KeeperEnv ("Lighthouse harbour static reflection", Cube) = "" {}
        _HomeEnvPosition ("Home reflection center (world)", Vector) = (0,0,0,0)
        _KeeperEnvPosition ("Lighthouse reflection center (world)", Vector) = (0,0,0,0)
        _SandPocket ("Pale shore pocket XZ and onshore direction", Vector) = (0,0,0,0)
        [NoScaleOffset] _ShowcaseSky ("Showcase sunless sky reflection", Cube) = "" {}
        _ShowcaseReflect ("Showcase reflection, glint, foam, caustic gain", Vector) = (1,.55,1,1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+490" "RenderType" = "Opaque" }
        Pass
        {
            Name "PelagicOptics"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ _COAST_CLASSIC_AMBIENT _COAST_GOLD_OPTICS
            #pragma shader_feature_local_fragment _COAST_OPTICS_QA
            #pragma shader_feature_local_fragment _COAST_TRANSMISSION
            // Sea1 Showcase (04-art-direction.md "Sea"): rough Fresnel reflection of a baked sunless sky and the two
            // harbour cubes over the transmitted column, a GGX sun path, rock-edge foam and shallow caustics.
            // Requires _COAST_TRANSMISSION. Sea1ShowcaseWater.cs mirrors the constants below.
            #pragma shader_feature_local_fragment _SEA1_SHOWCASE
            #define SHOWCASE_FOAM_CALM .55
            #define SHOWCASE_FOAM_SURGE 1.6
            #define SHOWCASE_CAUSTIC_FREQ 9.0
            // Mirrors of Sea1ShowcaseWater.cs (CausticMean, CausticContrast).
            #define SHOWCASE_CAUSTIC_MEAN .1830
            #define SHOWCASE_CAUSTIC_CONTRAST .7
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
            #include "WaterWaves.hlsl"
            #include "Sea1Swell.hlsl"

            TEXTURE2D(_Bathymetry);
            TEXTURE2D(_SandFilm);
            TEXTURE2D(_BedGrain);
            TEXTURE2D_ARRAY(_RippleB);
            #if defined(_COAST_GOLD_OPTICS) && !defined(_COAST_TRANSMISSION)
                TEXTURECUBE(_GiltSeaAmbient); SAMPLER(sampler_GiltSeaAmbient);
            #elif defined(_COAST_CLASSIC_AMBIENT)
                TEXTURECUBE(_ClassicDawnEnv); SAMPLER(sampler_ClassicDawnEnv);
            #endif
            #if defined(_SEA1_SHOWCASE)
                TEXTURECUBE(_ShowcaseSky); SAMPLER(sampler_ShowcaseSky);
            #endif
            TEXTURECUBE(_HomeEnv);
            TEXTURECUBE(_KeeperEnv);
            SAMPLER(sampler_HomeEnv);
            SAMPLER(sampler_KeeperEnv);
            SAMPLER(sampler_BedGrain);

            float4 _Sea1HullPose;  // x, z, y, bound
            float4 _Sea1HullBow;   // x, z, speed (m/s), unused

            CBUFFER_START(UnityPerMaterial)
                float4 _BathymetryRect;
                half _CoastalMoon;
                float _CoastQAMode, _CoastFinish, _TransmissionLift;
                float4 _ClassicEnvYaw;
                float4 _SandFilmRect;
                float4 _RippleAParams;
                float4 _RippleBParams;
                float4 _HomeEnvPosition;
                float4 _KeeperEnvPosition;
                float4 _SandPocket;
                float4 _ShowcaseReflect;
            CBUFFER_END
            #include "Sea1Surface.hlsl"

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
                half fog : TEXCOORD2;
                half4 swell : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 rest = TransformObjectToWorld(input.positionOS.xyz).xz;
                float2 disp;
                float height;
                float3 n;
                WaterWaves(rest, _WaterTime, WaterWaveFade(rest), disp, height, n);
                float surge;
                float2 longSlope;
                float rising;
                Sea1Swell(rest+disp,_WaterTime,surge,longSlope,rising);
                float amplitude = Sea1RockAmplitude(rest+disp);
                n.xz *= amplitude;
                o.positionWS = float3(rest.x + disp.x, _WaterLevel + (height + surge)*amplitude, rest.y + disp.y);
                o.swell = half4(longSlope,surge,rising)*amplitude;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = half3(n);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Depth(float e) { return e * e * _BathymetryRect.w; }
            half4 Bathy(float2 p, float2 dx, float2 dy)
            {
                return SAMPLE_TEXTURE2D_GRAD(_Bathymetry, sampler_LinearClamp, (p - _BathymetryRect.xy) * _BathymetryRect.z,
                    dx * _BathymetryRect.z, dy * _BathymetryRect.z);
            }
            float2 SandFilm(float2 p, float2 dx, float2 dy)
            {
                float2 uv=(p-_SandFilmRect.xy)*_SandFilmRect.z;
                float2 grade=SAMPLE_TEXTURE2D_GRAD(_SandFilm,sampler_LinearClamp,uv,
                    dx*_SandFilmRect.z,dy*_SandFilmRect.z).rg;
                // Undo premultiplication after filtering, so missing cells don't invent an above-water ridge.
                return float2(grade.r*_SandFilmRect.w/max(.012,grade.g)-.8,
                    smoothstep(.05,.84,grade.g));
            }

            #if defined(_SEA1_SHOWCASE)
            float ShowcaseFoamCoverage(float shore, float surge)
            {
                float reach = SHOWCASE_FOAM_CALM + SHOWCASE_FOAM_SURGE*saturate(surge*3.0+.4);
                return 1.0 - smoothstep(reach*.35, reach, max(0.0,shore));
            }
            float ShowcaseCausticEnvelope(float d)
            {
                d = max(0.0,d);
                return smoothstep(.08,.4,d)*exp(-d*.55)*(1.0-smoothstep(3.2,4.3,d));
            }
            // Two domain-warped sine sheets give the bright, connected focal web of a refracting wave field.
            // A second, rotated and finer web breaks the regularity. Cells are ~0.7 m and ~0.43 m; each web fades
            // to its mean once a pixel covers a large part of one cell.
            float ShowcaseWeb(float2 q, float4 phase)
            {
                q += float2(sin(q.y*.61 + phase.x), sin(q.x*.57 - phase.y))*.85;
                float sheetA = abs(sin(q.x + sin(q.y*.83 + phase.z)));
                float sheetB = abs(sin(q.y + sin(q.x*.91 - phase.w)));
                float w = saturate(1.0 - sheetA*sheetB*1.35);
                w *= w;
                return w*w*w;
            }
            float ShowcaseCaustic(float2 bed, float t, float footprint)
            {
                // Both webs resolve to their mean beyond this footprint: skip the 12 sines there.
                float light = SHOWCASE_CAUSTIC_MEAN;
                float span = footprint*SHOWCASE_CAUSTIC_FREQ;
                [branch] if (span <= .22)
                {
                    float2 q = bed*SHOWCASE_CAUSTIC_FREQ;
                    // Whole cycles over the same 600 seconds as the boat sampler.
                    float loop = WATER_TWO_PI * (t / 600.0);
                    float coarse = lerp(ShowcaseWeb(q,loop*float4(108,93,68,60)),.16,smoothstep(.05,.22,span));
                    float2 r = float2(q.x*.80-q.y*.60, q.x*.60+q.y*.80)*1.63 + 7.3;
                    float fine = lerp(ShowcaseWeb(r,loop*float4(137,118,86,76)),.16,smoothstep(.05,.22,span*1.63));
                    float raw = coarse*.62 + fine*.38 + coarse*fine*.9;
                    light = max(0.0, SHOWCASE_CAUSTIC_MEAN + (raw-SHOWCASE_CAUSTIC_MEAN)*SHOWCASE_CAUSTIC_CONTRAST);
                }
                return light;
            }
            #endif

            #if defined(_COAST_TRANSMISSION)
            float WaterCell(float2 i)
            {
                float3 j=frac(i.xyx*float3(.1031,.1099,.11369));
                j+=dot(j,j.zyx+19.19);
                return frac((j.x+j.y)*j.z);
            }
            float WaterField(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3.0-2.0*f);
                return lerp(lerp(WaterCell(i),WaterCell(i+float2(1,0)),f.x),
                    lerp(WaterCell(i+float2(0,1)),WaterCell(i+1.0),f.x),f.y);
            }
            #endif

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 ws = input.positionWS;
                float2 p = ws.xz;
                float3 v = normalize(GetWorldSpaceViewDir(ws));  // the active XR eye; never a screen-aligned UV
                float distanceM = length(ws - _WorldSpaceCameraPos);
                float2 dx = ddx(p), dy = ddy(p);
                float foot = max(length(dx), length(dy));
                float t = _WaterTime;
                // Two measured slope bands at distinct orientations and cycle periods, with crossing wind groups.
                // Chunking decorrelates reflected horizon facets; it never changes physical water height.
                float group,crossGroup,phase1;
                half2 a=WideRipples(p,t,group,crossGroup,phase1);
                const float2 bDir = float2(.6020,-.7985);
                float2 ub = Rotate(p, bDir) * (_RippleBParams.x * 1.11) + float2(.087*crossGroup, .066*group);
                float fb = t * _RippleBParams.w + 17.0;
                float ib = fmod(floor(fb), _RippleBParams.z);
                half2 b = (PELAGIC_SLOPE(_RippleB, ub, ddx(ub), ddy(ub), ib,
                    fmod(ib+1.0,_RippleBParams.z), frac(fb)) * 2.0h - 1.0h) * half(_RippleBParams.y);
                float keepA = 1.0 - smoothstep(.12, .76, foot);
                float keepB = 1.0 - smoothstep(.030, .24, foot);
                float gust = lerp(.70,1.07,.5 + .34*group + .16*crossGroup);
                // Fractional frames are already blended in time. Filter the smaller moving normals sooner in the
                // pixel footprint, rather than repeatedly snapping the phase or stalling between array slices.
                keepA *= 1.0-smoothstep(.28,1.06,foot);
                keepB *= 1.0-smoothstep(.049,.19,foot);
                float2 slope = (Rotate(a,float2(WideDirection.x,-WideDirection.y)) * keepA * .94
                    + Rotate(b,float2(bDir.x,-bDir.y)) * keepB * .65) * gust;
                float geo = (1.0 - smoothstep(2.5,10.0,distanceM)) * .94;
                float3 n = normalize(float3(input.normalWS.x * geo - slope.x - input.swell.x, 1.0,
                    input.normalWS.z * geo - slope.y - input.swell.y));
                float3 bodyN = normalize(float3(n.x * .46, 1, n.z * .46));

                half4 atlas = Bathy(p,dx,dy);
                float shore = float(atlas.g) * 30.0;
                #if defined(_SEA1_SHOWCASE)
                    shore *= float(atlas.g); // squared signal keeps precision near rock edges
                #endif
                float depth = Depth(atlas.r);
                float2 beachDelta = p - _SandPocket.xy;
                float along = dot(beachDelta,float2(-_SandPocket.w,_SandPocket.z));
                float crossShore = dot(beachDelta,_SandPocket.zw);
                float onBeach = (1.0-smoothstep(3.45,5.6,abs(along))) * (1.0-smoothstep(1.6,5.9,abs(crossShore)));
                // The signed film is independent of the geological atlas. Its filtered coverage fades between the
                // sand surface and metric offshore depth without mixed texture meanings or colour thresholds.
                float2 grade = float2(depth,0);
                [branch] if (dot(beachDelta,beachDelta) < 144.0) grade = SandFilm(p,dx,dy);
                float localSand = grade.y;
                float gradeFilm = ws.y - _WaterLevel + grade.x;
                float closeShelf = (1.0 - smoothstep(5.0,15.0,distanceM)) * (1.0 - smoothstep(1.8,4.2,depth));
                Light sun = GetMainLight(TransformWorldToShadowCoord(ws));
                float3 sunDir = sun.direction;
                float depthBelow = max(.014,lerp(depth + ws.y - _WaterLevel,gradeFilm,localSand));
                half3 skyDiffuse=half3(SampleSH(half3(0,1,0)));
                half3 ambientDay=max(skyDiffuse,half3(.17h,.21h,.26h));
                half3 ambientMoon=clamp(skyDiffuse,half3(.070h,.088h,.129h),half3(.111h,.144h,.206h));
                half3 ambient=lerp(ambientDay,ambientMoon,_CoastalMoon);
                half3 bodyLight = ambient + sun.color * half(.63 * max(.08,sunDir.y)) * sun.shadowAttenuation;
                float cosSunWater = sqrt(1.0 - (1.0 - sunDir.y*sunDir.y) / (1.333*1.333));
                float lookSun = dot(normalize(-v.xz+float2(.0001,0)), normalize(sunDir.xz));
                float facingSun = pow(saturate(-lookSun),3.0);
                #if defined(_COAST_GOLD_OPTICS)
                    // In the near sea the view vector points back at the boat, not toward the sun.
                    facingSun=pow(saturate(lookSun),3.0);
                #endif
                // Long red paths leave an offshore blue. The sunlit pale shelf adds a warmer,
                // shallow column return — modulated by actual depth/bed, not by a painted distance stripe.
                float shelfReturn = smoothstep(.20,1.16,depthBelow)*(1.0-smoothstep(1.35,7.2,depthBelow));
                #if defined(_COAST_GOLD_OPTICS)
                    // A longer optical transition over the same surveyed bottom, not a new shoreline.
                    shelfReturn=smoothstep(.22,1.61,depthBelow)*(1.0-smoothstep(2.0,10.8,depthBelow));
                #endif
                #if defined(_COAST_TRANSMISSION)
                    // Mix the depth regimes continuously over the surveyed shelf. This non-periodic
                    // water-column mixture is independent of gaze, sun azimuth and render resolution.
                    float sedimentField=WaterField(p*.19+float2(3.4,-1.7));
                    float measuredDepth=depthBelow*lerp(.88,1.15,sedimentField);
                    shelfReturn=(1.0-exp(-measuredDepth*1.22))*exp(-measuredDepth*.192);
                #endif
                // Mineral content varies slowly through the same water column, not at a rock-mask boundary.
                float sediments = saturate(.42 + atlas.a*.22 + .076*group + .066*crossGroup);
                half3 jade=lerp(half3(.033h,.153h,.142h),half3(.065h,.212h,.169h),half(sediments));
                half3 scatterDay=lerp(half3(.012h,.066h,.123h),jade,half(shelfReturn));
                #if defined(_COAST_GOLD_OPTICS)
                    half3 turquoise=lerp(half3(.021h,.150h,.155h),half3(.038h,.211h,.173h),half(sediments));
                    half3 offshore=lerp(half3(.010h,.058h,.098h),half3(.019h,.096h,.127h),
                        half(saturate(.49+.20*group+.13*crossGroup+.18*atlas.a)));
                    scatterDay=lerp(offshore,turquoise,half(shelfReturn));
                #endif
                half3 scatterMoon=lerp(half3(.022h,.049h,.092h),half3(.041h,.084h,.121h),half(shelfReturn));
                half3 scatter=lerp(scatterDay,scatterMoon,_CoastalMoon);
                #if defined(_COAST_TRANSMISSION)
                    half3 estuary=lerp(half3(.047h,.162h,.164h),half3(.067h,.224h,.200h),half(sedimentField));
                    half3 ocean=lerp(half3(.018h,.066h,.096h),half3(.028h,.098h,.123h),half(sedimentField));
                    scatter=lerp(ocean,estuary,half(saturate(shelfReturn*1.55)));
                    float transmissionLift=saturate(_TransmissionLift);
                    // Lift the water column, not the refracted bottom or the air haze.
                    half volumeGain=half(1.0+transmissionLift*lerp(.07,.15,smoothstep(1.4,8.0,depthBelow)));
                    half3 volume=scatter*(bodyLight+half3(.05h,.06h,.075h))*volumeGain;
                #else
                    half3 volume = scatter * (bodyLight + facingSun * sun.color * .10h);
                #endif
                half3 body = volume;
                float traceWeight = (1.0-smoothstep(4.6,8.25,depthBelow)) *
                    (1.0-smoothstep(26.0,42.0,distanceM));
                [branch] if (traceWeight > 0.0)
                {
                    // Two bounded ray-to-heightfield intersections using metric depths and Snell refraction.
                    // A steady bed is visibly translated under the wave; there is no opaque-screen copy.
                    float3 ray = refract(-v, bodyN, 1.0/1.333);
                    float cosUp = max(.49,-ray.y);
                    float2 rayStep = ray.xz / cosUp;
                    float nextDepth = Depth(Bathy(p + rayStep * min(depthBelow,4.0),dx,dy).r);
                    float2 bedPos = p + rayStep * min(lerp(depthBelow,nextDepth,.66),4.5);
                    half4 bed = Bathy(bedPos,dx,dy);
                    float bedDepth = lerp(depthBelow, Depth(bed.r), .57);
                    float pathMetres = bedDepth * (rcp(cosSunWater) + rcp(cosUp));
                    float localTurbidity = 1.0 + (.13 + .24*sediments) * smoothstep(.36,2.8,bedDepth);
                    half3 usable = half3(exp(-pathMetres * float3(.67,.193,.126) * localTurbidity));
                    half3 raw = SAMPLE_TEXTURE2D_GRAD(_BedGrain,sampler_BedGrain,bedPos * .83,dx * .83,dy * .83).rgb;
                    half grain = saturate((dot(raw,half3(.2126h,.7152h,.0722h))-.043h)*4.6h);
                    half3 albedo = lerp(half3(.63h,.545h,.390h),half3(.154h,.192h,.152h),bed.b);
                    albedo *= (.75h + grain*.43h)*(.76h + .32h*bed.a);
                    float focus = pow(saturate(.38 + a.x * 2.2 + b.y * 1.9 + crossGroup * .17),2.1);
                    focus *= exp(-bedDepth*.98)*(.48+.52*keepA);
                    // The same depth and seabed survive at night, without midday sand or caustic energy.
                    albedo=lerp(albedo,albedo*half3(.54h,.75h,.91h),_CoastalMoon);
                    #if defined(_SEA1_SHOWCASE)
                        // Light focused by the same moving surface, displaced along the refracted sun.
                        // The surface point that focuses onto this bed texel lies up-sun along the refracted ray.
                        float2 sunShift = sunDir.xz/max(.25,cosSunWater)*bedDepth*.75;
                        focus = ShowcaseCaustic(bedPos + sunShift, t, foot)*ShowcaseCausticEnvelope(bedDepth)
                            *1.2*_ShowcaseReflect.w*(1.0-_CoastalMoon);
                    #endif
                    half3 floorRadiance = albedo * (bodyLight + sun.color*half(.36*focus)*sun.shadowAttenuation*
                        lerp(1.0h,.34h,_CoastalMoon));
                    half edge = half(1.0 - smoothstep(4.3,7.7,bedDepth));
                    body = lerp(volume,volume*(1.0h-usable)+floorRadiance*usable,edge*half(traceWeight));
                }

                #if defined(_COAST_TRANSMISSION)
                    // No reflected sky/scene image, no Fresnel blend into reflected radiance and no
                    // specular trail. The moving signal below is from water-column depth, diffuse
                    // slope orientation, broken capillary roughness, and the existing foam.
                    float2 drift=float2(sin(t*(WATER_TWO_PI*71.0/600.0)),cos(t*(WATER_TWO_PI*47.0/600.0)));
                    float advect=WaterField(p*float2(.45,.62)+drift*.72);
                    float detailGate=1.0-smoothstep(.09,.63,foot);
                    float2 fineSlope=a*keepA*.8+b*keepB;
                    float smallRough=dot(fineSlope,float2(1.8,-1.25))*
                        lerp(.42,1.28,advect)*detailGate;
                    float lift=dot(normalize(float3(n.x*.65,1,n.z*.65)),sunDir)-sunDir.y;
                    float swellShape=dot(input.swell.xy,float2(-.83,.56));
                    float nearCrease=clamp(lift*.56+swellShape*.64,-.24,.23);
                    nearCrease-=max(0.0,nearCrease)*(.28*transmissionLift);
                    float crestGroup=smoothstep(.33,.76,advect*.57+.26*sedimentField+.17*(.5+.5*crossGroup));
                    float textureWeight=(1.0-smoothstep(.14,.78,foot))*
                        (1.0-smoothstep(35.0,83.0,distanceM)*.51);
                    float diffuseVolume=1.03+(advect-.50)*.23+textureWeight*
                        (nearCrease+smallRough*.50+crestGroup*(.13-.0455*transmissionLift));
                    half3 color=body*half(clamp(diffuseVolume,.72,1.36));
                    float rim=crestGroup*smoothstep(.025,.14,length(input.swell.xy))*textureWeight;
                    color+=half(rim*(1.0-.45*transmissionLift))*half3(.011h,.030h,.031h);
                    // Aerial depth into the hazy shoreline, not an upside-down horizon image.
                    #if defined(_SEA1_SHOWCASE)
                        // Slope variance grows with distance as the resolved bands hand over to roughness, so the
                        // far sea becomes a soft reflection of the horizon sky instead of shimmering facets.
                        float variance=.0018+(1.0-keepA*keepA)*.0024+(1.0-keepB*keepB)*.0020
                            +.0035*smoothstep(25.0,140.0,distanceM);
                        float3 facetN=normalize(lerp(bodyN,n,.45));
                        float fresnel=ShowcaseFresnel(dot(v,facetN),variance)*_ShowcaseReflect.x;
                        float horizonSmooth=smoothstep(.035,.25,foot);
                        float3 refl=reflect(-v,normalize(lerp(bodyN,n,.62)));
                        float3 meanRay=normalize(float3(-v.x,max(.02,v.y),-v.z));
                        float3 centralRay=normalize(lerp(refl,meanRay,
                            saturate((1.0-smoothstep(.016,.25,v.y))*.44+horizonSmooth*.30)));
                        // Facets tilted away from the eye see the next trough, not a strip of sky below the horizon.
                        float skyVisibility=smoothstep(-.21,.075,centralRay.y);
                        float3 lookup=normalize(float3(centralRay.x,max(centralRay.y,.015),centralRay.z));
                        half roughness=half(.25+sqrt(variance)*1.8+horizonSmooth*.12);
                        half mip=half(PerceptualRoughnessToMipmapLevel(roughness));
                        // The 128 px harbour cubes hold hard silhouettes; read them a little blurrier than the sky.
                        half harbourMip=mip+2.0h;
                        half3 sky=SAMPLE_TEXTURECUBE_LOD(_ShowcaseSky,sampler_ShowcaseSky,lookup,mip).rgb;
                        // Static harbour cubes carry the island, pilings and tower near the landings only.
                        float shoreProbe=1.0-smoothstep(.24,3.65,shore);
                        float homeDist=length(p-_HomeEnvPosition.xz);
                        float keeperDist=length(p-_KeeperEnvPosition.xz);
                        [branch] if(homeDist<23.0)
                        {
                            float3 localRay=normalize(lookup*20.0+(ws-_HomeEnvPosition.xyz)*.62);
                            half3 harbour=SAMPLE_TEXTURECUBE_LOD(_HomeEnv,sampler_HomeEnv,localRay,harbourMip).rgb;
                            sky=lerp(sky,harbour,half((.10+.62*shoreProbe)*(1.0-smoothstep(4.5,20.0,homeDist))));
                        }
                        else if(keeperDist<24.0)
                        {
                            float3 localRay=normalize(lookup*23.0+(ws-_KeeperEnvPosition.xyz)*.66);
                            half3 harbour=SAMPLE_TEXTURECUBE_LOD(_KeeperEnv,sampler_KeeperEnv,localRay,harbourMip).rgb;
                            sky=lerp(sky,harbour,half((.10+.66*shoreProbe)*(1.0-smoothstep(5.0,21.0,keeperDist))));
                        }
                        sky=lerp(color*.9h,sky,half(lerp(.46,1.0,skyVisibility)));
                        // Cap the grazing sheet so mid-distance teal keeps its body colour instead of turning grey.
                        color=lerp(color,sky,half(min(fresnel,SHOWCASE_FRESNEL_CAP)));

                        // Sun path: a GGX lobe over the same resolved and unresolved slopes as the reflection.
                        float3 H=SafeNormalize(v+sunDir);
                        float nh=saturate(dot(n,H));
                        float nv=max(.04,saturate(dot(n,v)));
                        float nl=saturate(dot(n,sunDir));
                        float alpha=max(.03,1.78*sqrt(variance));
                        float a2=alpha*alpha;
                        float dd=nh*nh*(a2-1.0)+1.00001;
                        float lobe=(a2/(dd*dd))*Dielectric(saturate(dot(sunDir,H)),1.333)*nl;
                        lobe/=max(.17,1.45*nv*nl+alpha);
                        float breakup=lerp(.45,1.0,smoothstep(.36,.80,.54+.20*group+.13*crossGroup+a.x*1.8+b.y*1.1));
                        float spark=.42*(1.0-exp2(-1.09*lobe))*breakup;
                        // Grazing clamp: toward a low sun the lobe spans the whole sea strip; keep a path, not a sheet.
                        spark*=lerp(.55,1.0,smoothstep(.03,.18,v.y));
                        // Capillary sparkle only while the small band is resolved; it filters out before it can alias.
                        float3 fineN=normalize(float3(n.x-b.x*keepB*1.6,1.0,n.z-b.y*keepB*1.6));
                        // Own footprint fade (band B is ~0.13 m: undersampled from ~0.05 m footprints) and a grazing
                        // fade, so the narrow lobe never becomes single-pixel flicker in the headset.
                        float sparkleKeep=(1.0-smoothstep(.012,.05,foot))*smoothstep(.06,.25,v.y)
                            *(1.0-smoothstep(12.0,40.0,distanceM));
                        spark+=pow(saturate(dot(fineN,H)),900.0)*sparkleKeep*.6;
                        spark=min(spark,.55);
                        color+=sun.color*half(spark*_ShowcaseReflect.y*(1.0-.7*_CoastalMoon))*sun.shadowAttenuation;

                        // Aerial depth toward the actual sky just above the horizon in this view direction.
                        float haze=smoothstep(60.0,320.0,distanceM)*.8;
                        [branch] if(haze>0.0)
                        {
                            half3 horizonSky=SAMPLE_TEXTURECUBE_LOD(_ShowcaseSky,sampler_ShowcaseSky,
                                normalize(float3(-v.x,.025,-v.z)),3).rgb;
                            color=lerp(color,horizonSky,half(haze));
                        }
                    #else
                    float aerial=smoothstep(32.0,167.0,distanceM)*.72;
                    color=lerp(color,half3(.095h,.144h,.174h)*(.83h+ambient*.27h),half(aerial));
                    #endif
                #else
                // Resolved slope hands progressively to roughness at a grazing pixel footprint (two bands, no FFT).
                float variance = .0018+(1.0-keepA*keepA)*.0024+(1.0-keepB*keepB)*.0020;
                float bodyVariance=variance;
                #if defined(_COAST_GOLD_OPTICS)
                    // Resolved wind patches roll into the unresolved background lobes. Keep the
                    // smaller angular range of the direct sun lobe distinct from broad skylight.
                    bodyVariance+=.0034+.0044*saturate(.52+.23*group+.18*crossGroup);
                #endif
                // A single water/air interface (IOR 1.333 gives 2.04% at normal incidence).
                // Use the body normal plus resolved facet variation; do not add a second varnish sheen.
                float3 fresnelNormal = normalize(lerp(bodyN,n,.32));
                float visibleCos = max(0.0,dot(v,fresnelNormal));
                float roughCos = sqrt(visibleCos*visibleCos+bodyVariance*(1.0-visibleCos*visibleCos));
                float fresnel = saturate(Dielectric(roughCos,1.333));
                float3 refl = reflect(-v,normalize(lerp(bodyN,n,.62)));
                // At grazing angles each pixel averages a bundle of surface slopes. Do not turn individual near-
                // horizontal facets into black/white cutouts when the mean reflection straddles the sky horizon.
                float horizonSmooth = smoothstep(.035,.25,foot);
                float grazingSpread = (1.0-smoothstep(.016,.25,v.y))*.44;
                float3 meanRay = normalize(float3(-v.x,max(.026,v.y*.78),-v.z));
                float3 centralRay = normalize(lerp(refl,meanRay,saturate(grazingSpread+horizonSmooth*.26)));
                float skyVisibility = smoothstep(-.21,.075,centralRay.y);
                float3 lookup = centralRay;
                half roughness = half(.21+sqrt(variance)*1.7+horizonSmooth*.15+.04*gust);
                // Use one prefiltered indirect sample. The compact sun lobe below is evaluated
                // from the real light and the geometric/ripple slopes, never from another disk.
                #if defined(_COAST_GOLD_OPTICS)
                    roughness=half(.32+1.95*sqrt(bodyVariance)+.08*horizonSmooth+
                        .063*saturate(.48+.28*group+.10*crossGroup));
                    half3 sky=SAMPLE_TEXTURECUBE_LOD(_GiltSeaAmbient,sampler_GiltSeaAmbient,lookup,
                        PerceptualRoughnessToMipmapLevel(roughness)).rgb;
                #elif defined(_COAST_CLASSIC_AMBIENT)
                    float2 classicXZ=float2(
                        _ClassicEnvYaw.x*lookup.x+_ClassicEnvYaw.y*lookup.z,
                        _ClassicEnvYaw.x*lookup.z-_ClassicEnvYaw.y*lookup.x);
                    half3 sky=SAMPLE_TEXTURECUBE_LOD(_ClassicDawnEnv,sampler_ClassicDawnEnv,
                        float3(classicXZ.x,lookup.y,classicXZ.y),
                        PerceptualRoughnessToMipmapLevel(roughness)).rgb;
                #else
                    half3 sky=GlossyEnvironmentReflection(lookup,ws,roughness,1.0h);
                #endif
                float homeDist = length(p - _HomeEnvPosition.xz);
                float keeperDist = length(p - _KeeperEnvPosition.xz);
                half levelForCube = roughness * 5.4h;
                // Static harbour cubes can contain a large dark rock/sky boundary. Keep that
                // local obstacle reflection where real surveyed shoreline is nearby, not on the boat's
                // open-water swells. The environment-sky Fresnel remains underneath both fades.
                float shoreProbe = 1.0 - smoothstep(.24,3.65,shore);
                [branch] if (homeDist < 23.0)
                {
                    float3 localRay = normalize(lookup*20.0 + (ws - _HomeEnvPosition.xyz)*.62);
                    half3 harbour = SAMPLE_TEXTURECUBE_LOD(_HomeEnv,sampler_HomeEnv,localRay,levelForCube).rgb;
                    half weight=half((.055+.64*shoreProbe)*(1.0-smoothstep(4.5,20.0,homeDist)));
                    sky = lerp(sky,harbour,weight);
                }
                else if (keeperDist < 24.0)
                {
                    float3 localRay = normalize(lookup*23.0 + (ws - _KeeperEnvPosition.xyz)*.66);
                    half3 harbour = SAMPLE_TEXTURECUBE_LOD(_KeeperEnv,sampler_KeeperEnv,localRay,levelForCube).rgb;
                    half weight=half((.068+.68*shoreProbe)*(1.0-smoothstep(5.0,21.0,keeperDist)));
                    sky = lerp(sky,harbour,weight);
                }
                // Down-facing facets are masked by the next trough rather than all reflecting a solid strip of horizon.
                sky = lerp(body*.91h,sky,half(lerp(.46,1.0,skyVisibility)));
                #if defined(_COAST_GOLD_OPTICS)
                    // Thin grazing facets partially self-mask. Preserve physical near Fresnel
                    // and let volume transport show through instead of filling the whole view with shine.
                    float masked=smoothstep(.07,.51,visibleCos);
                    float brokenCoverage=saturate(.47+.23*group+.19*crossGroup+.5*(a.x+b.y));
                    float oldCoverage=saturate(.43+.24*group+.19*crossGroup);
                    fresnel*=lerp(.66+.12*lerp(oldCoverage,brokenCoverage,_CoastFinish),1.0,masked);
                    // Grazing crests intermittently reflect the sky, not a continuous sheet.
                    // Transport and the local IOR stay unchanged in the down-facing close view.
                    fresnel*=lerp(1.0,lerp(.26+.24*brokenCoverage,1.0,masked),_CoastFinish);
                    float indirectEnergy=lerp(.61,.86,.55+.20*group+.14*crossGroup);
                    sky*=half(lerp(indirectEnergy,.89,masked));
                    half swellBand=half(saturate(.52+.28*group-.16*crossGroup+2.8*input.swell.x));
                    body*=lerp(lerp(.87h,1.14h,swellBand),lerp(.95h,1.065h,swellBand),half(_CoastFinish));
                #endif
                #if defined(_COAST_OPTICS_QA)
                    if(_CoastQAMode>0.5 && _CoastQAMode<1.5) fresnel=0.0;
                #endif
                half3 color = lerp(body,sky,half(fresnel));

                // Rough-lobe sun glitter from the same unresolved slopes and the active sun; no glued-on glare lane.
                float3 H = SafeNormalize(v+sunDir);
                float nh = saturate(dot(n,H));
                float nv = max(.04,saturate(dot(n,v)));
                float nl = saturate(dot(n,sunDir));
                float lh = saturate(dot(sunDir,H));
                float alpha = max(.025,1.78*sqrt(variance));
                #if defined(_COAST_GOLD_OPTICS)
                    // Narrower central lobe where ripples are resolved; avoid needle glints at distance.
                    alpha*=lerp(1.0,.71+.19*horizonSmooth,_CoastFinish);
                #endif
                float a2 = alpha*alpha;
                float dd = nh*nh*(a2-1.0)+1.00001;
                float lobe = (a2/(dd*dd)) * Dielectric(lh,1.333) * nl;
                lobe /= max(.17, 1.45*nv*nl + alpha);
                float glintBreakup = lerp(.54,1.0,smoothstep(.38,.81,.54+.20*group+.13*crossGroup+a.x*1.8+b.y*1.1));
                half spark = half(lerp(.39,.29,_CoastalMoon)*(1.0-exp2(-1.09*lobe))*glintBreakup)*sun.shadowAttenuation;
                #if defined(_COAST_GOLD_OPTICS)
                    float aligned=pow(saturate(lookSun),lerp(9.0,28.0,_CoastFinish));
                    float windPocket=saturate(.52+.23*group+.19*crossGroup+4.15*a.x+3.0*b.y);
                    float split=lerp(lerp(.18,.05,_CoastFinish),1.0,smoothstep(.40,lerp(.81,.90,_CoastFinish),windPocket));
                    spark=half(lerp(.32,.097,_CoastFinish)*aligned*split*(1.0-exp2(-1.24*lobe)))*sun.shadowAttenuation;
                #endif
                #if defined(_COAST_OPTICS_QA)
                    if(_CoastQAMode>1.5) spark=0;
                #endif
                color += sun.color*spark;
                #endif

                // Short wave-caught wash: near real coast only, not an opaque contour line.
                float foamGrit = .53 + a.y*3.5 - b.x*2.8 + .10*group + .07*crossGroup;
                #if defined(_SEA1_SHOWCASE) && defined(_COAST_TRANSMISSION)
                foamGrit = .53 + (.10*group + .07*crossGroup) + a.y*1.4*keepA;
                half wash = 0.0h; // hull wake only, the shoreline is integrated once below
                #else
                float thinContact = (1.0-smoothstep(.08,.61,shore + .08*crossGroup)) * (1.0-smoothstep(.74,1.37,depth));
                float caught = smoothstep(.59,.86,foamGrit + .16*group);
                half wash = half(thinContact*caught*.34);
                // A broken capillary crest near the wall, not an extra white coastal contour.
                float front = .5 + .5*sin(shore*18.0 + phase1 + WATER_TWO_PI*(151.0/600.0)*t);
                float brokenCrest = exp(-17.0*abs(shore-.28-.065*crossGroup))*smoothstep(.38,.83,front*foamGrit+.16);
                #if defined(_COAST_TRANSMISSION)
                    color+=half(closeShelf*brokenCrest*.105)*half3(.087h,.160h,.164h);
                #else
                    color=lerp(color,sky,half(closeShelf*brokenCrest*.073));
                #endif
                #endif
                color *= half(1.0 - .13*(1.0-smoothstep(.09,.44,shore)));
                #if defined(_SEA1_SHOWCASE) && defined(_COAST_TRANSMISSION)
                    // Wash around every rock edge: reach pulses with the local swell, lines drift away from the
                    // rock, and the lace resolves to its mean coverage once a pixel spans several strands.
                    float rockFoam=ShowcaseFoamCoverage(shore,input.swell.z)*(1.0-onBeach);
                    [branch] if(rockFoam>0.0)
                    {
                        float2 driftUV = float2(group, crossGroup) * .29;
                        float laceField = WaterField(p*1.9+driftUV)*.64 + WaterField(p*3.8-driftUV.yx)*.36;
                        float drifting=.5+.5*sin(shore*6.4 - WATER_TWO_PI*(181.0/600.0)*t + laceField*3.0);
                        float strands=smoothstep(.39,.91,laceField*.70+drifting*.40-shore*.19);
                        float farFoam=smoothstep(.045,.24,foot);
                        strands=lerp(strands,.26,farFoam);
                        float swellLift=.62+.38*smoothstep(-.05,.12,input.swell.w);
                        float contact=.58*(1.0-smoothstep(.05,.35,shore));
                        half3 paperFoam=half3(.87h,.77h,.62h)*(ambient+sun.color*half(.48*sun.shadowAttenuation));
                        color=lerp(color,paperFoam,half(saturate(rockFoam*max(contact,strands*swellLift)*_ShowcaseReflect.z)
                            *.61*lerp(1.0,.65,farFoam)));
                    }
                #endif

                if (_Sea1HullPose.w > .5)
                {
                    float2 h = p - _Sea1HullPose.xy;
                    float2 forward = normalize(_Sea1HullBow.xy + float2(.00001,0));
                    float stern = dot(h,forward);
                    float across = dot(h,float2(forward.y,-forward.x));
                    float radius = length(float2(across / .69,stern / 1.68));
                    float shadow = exp(-4.1*abs(radius-1.0)) * (1.0-smoothstep(1.05,1.74,radius));
                    color *= half(1.0 - .31 * shadow);
                    float travelSpeed = saturate(abs(_Sea1HullBow.z) * .89);
                    float aft = max(0.0,-stern - .93);
                    float flow = exp(-1.8*abs(abs(across) - (.33+.44*aft))) * exp(-aft*.73);
                    float rip = smoothstep(.38,.76,.5 + sin(aft*12.0-t*WATER_TWO_PI*(197.0/600.0)+across*6.1)*.31 + .16*crossGroup);
                    float sideCurl = exp(-20.0*abs(radius-1.05)) * smoothstep(.56,1.70,stern);
                    wash += half(travelSpeed * (flow*rip*smoothstep(0.0,.45,aft)*.135 + sideCurl*.18));
                }
                // Swash only where the actual moving surface covers a shallow, sloping sand bed.
                // Angle and altitude gradients of the swell carry a separate broken crest in front of the shore.
                float shoreSlope = dot(input.swell.xy,_SandPocket.zw);
                float advancing = smoothstep(-.065,.135,input.swell.w);
                float incoming = advancing * lerp(.42,1.0,smoothstep(-.086,.085,shoreSlope));
                float sheet = localSand * smoothstep(-.04,.046,gradeFilm) *
                    (1.0-smoothstep(.12,.37,gradeFilm));
                float net = sin(along*9.47+crossShore*8.1+sin(along*3.9)+WATER_TWO_PI*(113.0/600.0)*t);
                float crossNet = sin(along*3.18-crossShore*14.2+sin(crossShore*7.1+along*2.4)+WATER_TWO_PI*(127.0/600.0)*t);
                float resolve = 1.0-smoothstep(.036,.145,foot);
                float lace = smoothstep(.30,.82,.41+group*.14+crossGroup*.15+
                    (net*.22+crossNet*.13+b.x*1.1*keepB)*resolve);
                // A narrow broken leading lip broadens into residual lacy wash towards the exposed grade.
                // Both envelopes ride that *same* geometric wave; neither is glued to the rest waterline.
                float tilt = length(float2(input.swell.xy));
                float frontCrest = smoothstep(.055,.173,input.swell.z) * smoothstep(.042,.102,tilt)
                    * (1.0-smoothstep(.30,1.77,depthBelow));
                float crestGrain = smoothstep(.36,.79,.67*lace+.64*foamGrit);
                float lip = frontCrest * lerp(.13,1.0,incoming) * crestGrain;
                float edgeFilm = 1.0-smoothstep(.055,.19,gradeFilm);
                float whitewater = sheet * (lace*.57 + edgeFilm*smoothstep(.19,.78,lace+foamGrit*.25)*.42);
                float runoff = whitewater * lerp(.38,1.0,incoming);
                half pocketFoam = half(saturate(onBeach*((.50+.73*localSand)*lip+runoff)));
                #if defined(_SEA1_SHOWCASE)
                    // Break the swash into lace: no solid bank of white across the sand pocket.
                    pocketFoam = min(pocketFoam*half(lerp(.33,.86,crestGrain)), .50h);
                #endif
                half3 aquaFoam = half3(.81h,.87h,.84h) * (ambient + sun.color * .47h);
                half3 breakingFoam = half3(.90h,.94h,.91h) * (ambient + sun.color * .65h);
                #if defined(_SEA1_SHOWCASE)
                    breakingFoam = half3(.87h,.77h,.62h) * (ambient + sun.color * .48h * sun.shadowAttenuation);
                #endif
                color = lerp(color,breakingFoam,pocketFoam);
                color = lerp(color,aquaFoam,saturate(wash));
                return half4(MixFog(color,input.fog),1);
            }
            ENDHLSL
        }
    }
}
