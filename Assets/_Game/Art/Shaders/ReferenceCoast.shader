Shader "MyVrGame/ReferenceCoast"
{
    Properties
    {
        _BaseColor("Albedo multiplier",Color)=(1,1,1,1)
        _BaseMap("Coastal detail",2D)="gray"{}
        [HideInInspector] _Coverage("Coverage",Float)=0
        [HideInInspector] _Cull("Cull",Float)=2
        [HideInInspector] _Cutoff("Shadow coverage",Range(0,1))=.5
        [NoScaleOffset] _SwardMap("Meadow blades, relief and organic soil (linear)",2D)="gray"{}
        [NoScaleOffset] _BeddingMap("Rock height, crack, mineral (linear)",2D)="gray"{}
        _Surface("-1 ashlar, 0 stone, 1 timber, 2 foliage, 3 iron, 4 glazed",Float)=0
        _Weather("Texture strength",Range(0,1))=.35
        _Wet("Wet coastal foot",Range(0,1))=0
        _Lamp("Window emission",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
        Pass
        {
            Name "WeatheredCoast"
            Cull [_Cull]
            AlphaToMask [_Coverage]
            ZWrite On
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma shader_feature_local_fragment _ _COAST_BEDROCK _COAST_FOLIAGE _COAST_PINE _COAST_BARK _COAST_GRASS _COAST_MOSS _COAST_TURF _COAST_FRINGE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            // Sea1 trees: crown sway weight baked in vertex alpha as 1 - weight (FoliageWind.cs mirrors this).
            // The Lit ShadowCaster below does not sway: at most 0.10 m of crown shadow offset, accepted on purpose.
            #pragma shader_feature_local_vertex _COAST_WIND
            #define COAST_WIND_MAX_SWAY .10
            #define COAST_WIND_BEND_PERIOD 4.0
            #define COAST_WIND_FLUTTER_PERIOD 2.5
            #define COAST_WIND_GUST_PERIOD 30.0
            #define COAST_WIND_PHASE .35
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Sea1Grade.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #if defined(_COAST_TURF) || defined(_COAST_FRINGE)
                TEXTURE2D(_SwardMap); SAMPLER(sampler_SwardMap);
            #endif
            #if defined(_COAST_BEDROCK) || defined(_COAST_TURF) || defined(_COAST_FRINGE)
                float GeoSeed(float2 key)
                {
                    float3 f=frac(float3(key.xyx)*float3(.1073,.1031,.11369));
                    f+=dot(f,f.yzx+19.19);
                    return frac((f.x+f.y)*f.z);
                }
                float GeoField(float2 uv)
                {
                    float2 tile=floor(uv),f=frac(uv);
                    f=f*f*(3.0-2.0*f);
                    return lerp(lerp(GeoSeed(tile),GeoSeed(tile+float2(1,0)),f.x),
                        lerp(GeoSeed(tile+float2(0,1)),GeoSeed(tile+1.0),f.x),f.y);
                }
            #endif
            #if defined(_COAST_BEDROCK)
                TEXTURE2D(_BeddingMap); SAMPLER(sampler_BeddingMap);
                half3 Bedding(float3 p, half3 normal,float2 layers)
                {
                    // Continuous world-space bases. Lay the texture along dipped geological strata;
                    // neighboring cliff chunks and LODs share exactly the same projection.
                    half3 w=abs(normal);
                    w*=w; w*=w;
                    w/=max(.001h,dot(w,half3(1,1,1)));
                    float y=p.y+p.x*.111-p.z*.176+1.28*layers.x+.75*layers.y;
                    float2 uvX=float2(p.z*.162 + p.x*.032, y*.221)+layers.yx*.26;
                    float2 uvY=float2(p.x*.153+p.z*.052, p.z*.247-p.x*.073)+layers.xy*.37;
                    float2 uvZ=float2(p.x*.195-p.z*.044, y*.191+.377)-layers.yx*.22;
                    half3 xn=SAMPLE_TEXTURE2D(_BeddingMap,sampler_BeddingMap,uvX).rgb;
                    half3 yn=SAMPLE_TEXTURE2D(_BeddingMap,sampler_BeddingMap,uvY).rgb;
                    half3 zn=SAMPLE_TEXTURE2D(_BeddingMap,sampler_BeddingMap,uvZ).rgb;
                    return xn*w.x + yn*w.y + zn*w.z;
                }
                half3 ReliefNormal(float3 p,float3 n,float height)
                {
                    // UV-independent surface gradient from the already-mipped height field, not extra samples.
                    float3 sx=ddx(p),sy=ddy(p);
                    float3 r1=cross(sy,n),r2=cross(n,sx);
                    float det=dot(sx,r1);
                    float3 grad=sign(det)*(ddx(height)*r1+ddy(height)*r2)/max(.00001,abs(det));
                    grad*=min(1.0,.43*rsqrt(max(.0001,dot(grad,grad))));
                    return half3(normalize(n-grad));
                }
            #endif
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Surface, _Weather, _Wet, _Lamp;
            CBUFFER_END
            float _WaterTime;
            #if defined(_COAST_WIND)
            float2 CoastWindOffset(float2 xz, float weight, float t)
            {
                const float2 dir = float2(.8,.6);
                float phase = dot(xz, dir) * COAST_WIND_PHASE;
                float gust = .65 + .35 * sin(TWO_PI * t / COAST_WIND_GUST_PERIOD - phase * .2);
                float bend = sin(TWO_PI * t / COAST_WIND_BEND_PERIOD - phase);
                float flutter = sin(TWO_PI * t / COAST_WIND_FLUTTER_PERIOD - phase * 1.7 + xz.y * .9);
                float along = COAST_WIND_MAX_SWAY * weight * gust * (.8 * bend + .2 * flutter);
                float across = COAST_WIND_MAX_SWAY * weight * .25 * flutter;
                return dir * along + float2(-dir.y, dir.x) * across;
            }
            #endif
            struct A { float3 p:POSITION; half3 n:NORMAL; float2 uv:TEXCOORD0; half4 c:COLOR; float2 lightmapUV:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1;
                float2 uv:TEXCOORD2; half4 dye:TEXCOORD3; half fog:TEXCOORD4;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 5);
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(a.p);
                #if defined(_COAST_WIND)
                    float2 sway=CoastWindOffset(CoastPosition(o.w).xz,1.0-a.c.a,_WaterTime);
                    o.w.xz+=CoastToWorldDirection(float3(sway.x,0,sway.y)).xz;
                #endif
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(a.n);
                o.uv=a.uv*_BaseMap_ST.xy+_BaseMap_ST.zw;
                o.dye=a.c;
                o.fog=ComputeFogFactor(o.p.z);
                OUTPUT_LIGHTMAP_UV(a.lightmapUV, unity_LightmapST, o.lightmapUV);
                OUTPUT_SH(o.n, o.vertexSH);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n=normalize(i.n);
                float3 p=i.w;
                #if defined(_COAST_PINE)
                half4 spray = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                // Beyond ~40 m the cut rises so a far crown opens into separate sprays instead of one blob
                // (coverage-preserving mips keep the mean alpha, so a fixed cut reads solid at 100 m+).
                #if defined(USING_STEREO_MATRICES)
                    float camDist = distance(p, (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]) * .5);
                #else
                    float camDist = distance(p, GetCameraPositionWS());
                #endif
                half far = half(saturate((camDist - 40.0) / 90.0));
                half coverage = saturate((spray.a-(.50h+.075h*far))/max(fwidth(spray.a),.004h)+.5h);
                clip(coverage - .01h);
                // Both sides of a bent branch receive soft sky fill and light transmitted by the needles.
                half3 crown = normalize(half3(n.x, abs(n.y)+.65h, n.z));
                Light key = GetMainLight(TransformWorldToShadowCoord(p));
                half front = saturate(.34h + .66h * dot(crown, key.direction)); // clear sun/shade split on a crown (art review, grove4)
                half rim = saturate(dot(normalize(GetWorldSpaceViewDir(p)), -key.direction));
                // Low floor only: a high one kept shrubs bright inside cast shadow (art review, grove9).
                half3 ambient = max(SAMPLE_GI(i.lightmapUV, i.vertexSH, crown),half3(.27h,.30h,.36h));
                half3 sunlit = key.color * (.78h*front + .24h*rim*rim) * key.shadowAttenuation;
                // _BaseColor carries the grove's teal-green cast (set by Sea1FoliageBuilder); the brush tips stay lighter.
                half3 foliage = i.dye.rgb * spray.rgb * _BaseColor.rgb * (ambient + sunlit);
                // Aerial perspective: far crowns sink toward the horizon haze before URP fog starts to bite,
                // so a grove at 100 m sits in the mist instead of reading as pasted-on green (art review, grove3).
                half haze = half(saturate((camDist - 40.0) / 160.0)) * .40h; // at most 40 % at 200 m: never paler than the fogged rock (grove5, grove10)
                half3 graded = lerp(Sea1Grade(foliage), unity_FogColor.rgb, haze);
                return half4(MixFog(graded,i.fog), coverage);
                #else
                p=CoastPosition(i.w);
                half isStone=1.0h-saturate(_Surface);
                half wood=1.0h-saturate(abs(_Surface-1.0h));
                half iron=1.0h-saturate(abs(_Surface-3.0h));
                half3 coastNormal=half3(CoastDirection(n));
                float2 plane=abs(coastNormal.x)>.60h?p.zy:p.xy;
                plane=abs(n.y)>.63h?p.xz:plane;
                float2 uv=lerp(i.uv,plane*.71,isStone);
                half3 surfaceMap=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                half grain=dot(surfaceMap,half3(.213h,.715h,.072h));
                grain=saturate((grain-.12h)*3.0h);
                float bed=p.y*1.93+p.x*.27-p.z*.19+sin(p.x*.71+p.z*.28)*.47;
                half streak=half(.5+.5*sin(27.0*uv.x+sin(uv.y*5.9)*.36));
                half mottled=lerp(grain,.78h*grain+.22h*streak,wood);
                half strata=half(.5+.5*sin(bed));
                half weather=1.0h+_Weather*((mottled-.54h)+isStone*(strata-.48h)*.24h);
                half wet=_Wet*(1.0h-half(smoothstep(.035,.72,p.y+(.5-float(grain))*.18)));
                half nDotUp=saturate(n.y);
                half3 pigment=i.dye.rgb*_BaseColor.rgb*weather;
                // The tower shares the existing masonry albedo. Preserve its painted vertex shading.
                if (_Surface < 0) pigment = i.dye.rgb * _BaseColor.rgb * (.48h + .87h * surfaceMap);
                #if defined(_COAST_BEDROCK)
                    float2 regional=p.xz*float2(.171,.207);
                    float bluff=GeoField(regional);
                    float exposure=GeoField(regional*2.37+float2(4.9,-7.3));
                    float2 formation=float2(bluff,exposure);
                    half3 detail=Bedding(p,coastNormal,formation);
                    float footprint=max(length(ddx(p)),length(ddy(p)));
                    // Structural seams are singular disrupted world-space joints. Tile RGB is
                    // only shallow material breakup; it cannot stamp the same fracture on every cliff.
                    float slope=(p.y+.115*p.x-.158*p.z+1.36*bluff+.73*exposure)*.31;
                    float centre=.27+.46*GeoSeed(float2(floor(slope),-13.7));
                    float dist=abs(frac(slope)-centre);
                    float seam=1.0-smoothstep(.007,.026+min(footprint*.31,.030),dist);
                    seam*=smoothstep(.31,.75,.85*exposure+.15*bluff)*(1.0-smoothstep(.045,.26,footprint));
                    half fissure=half(seam)*.54h+smoothstep(.38h,.95h,detail.g)*.09h;
                    half face=smoothstep(.19h,.81h,detail.r*.58h+half(bluff)*.42h);
                    half mineral=smoothstep(.24h,.80h,detail.b*.79h+half(exposure)*.21h);
                    // Deliberately different dry faces, iron-stained laminae and cool recessed seams.
                    half3 calcite=lerp(half3(.204h,.228h,.249h),half3(.494h,.400h,.278h),
                        saturate(.18h+.69h*face+.16h*mineral));
                    float stonePores=GeoField(float2(p.x*.82+p.z*.49,p.y*1.03-p.z*.46)+float2(9.3,-1.6));
                    half3 rockTint=lerp(half3(.85h,.99h,1.10h),half3(1.18h,1.07h,.81h),
                        half(smoothstep(.20,.81,bluff*.62+exposure*.38)));
                    half faceNoise=.82h+.29h*grain+.16h*half(stonePores-.47);
                    pigment=lerp(pigment,calcite*faceNoise*rockTint,.78h);
                    pigment*=lerp(1.07h,.67h,fissure);
                    // The ledges now have actual moss cushions and blade meshes. Keep rock mineral
                    // on the vertical faces instead of trying to represent moss as a repeating green tint.
                    wet=_Wet*half(1.0-smoothstep(.08,.93,p.y+(.47-float(detail.r))*.58));
                    pigment*=lerp(half3(1,1,1),half3(.46h,.54h,.57h),wet);
                    float resolved=(1.0-smoothstep(.072,.26,footprint))*.090;
                    // Porosity is non-periodic in meters, so derivative normals cannot repeat
                    // the texture's hairline crack relief across the lit cliff.
                    n=half3(CoastToWorldDirection(ReliefNormal(p,coastNormal,
                        resolved*(.25*float(detail.r)+.75*stonePores-.18*float(fissure)))));
                #elif defined(_COAST_TURF) || defined(_COAST_FRINGE)
                    float meadow=GeoField(p.xz*float2(.51,.61));
                    float dry=GeoField(p.xz*float2(1.27,.93)+float2(5.02,-3.11));
                    float openness=GeoField(p.xz*.239+float2(-13.3,7.1));
                    float2 uvT=float2(p.x*.77+p.z*.28,p.z*.86-p.x*.32)+float2(dry,meadow)*.18;
                    half3 mat=SAMPLE_TEXTURE2D(_SwardMap,sampler_SwardMap,uvT).rgb;
                    half fibre=saturate(.26h+mat.r*.65h+mat.g*.27h-mat.b*.32h);
                    half3 straw=half3(.189h,.181h,.108h);
                    half3 fresh=lerp(half3(.044h,.084h,.050h),half3(.102h,.158h,.079h),half(meadow));
                    #if defined(_COAST_TURF)
                        half burn=smoothstep(.44h,.82h,half(.60*dry+.40*openness));
                        half3 sod=lerp(fresh,straw,burn*lerp(.24h,.64h,fibre));
                        sod=lerp(sod,i.dye.rgb,.19h)*lerp(.59h,1.31h,fibre)*lerp(.87h,1.14h,half(meadow));
                        half3 stony=lerp(half3(.216h,.232h,.233h),half3(.280h,.237h,.169h),half(dry));
                        half root=smoothstep(.10h,.84h,i.dye.a+mat.r*.12h-mat.b*.16h);
                        pigment=lerp(stony*(.74h+.29h*mat.g),sod,root);
                    #else
                        pigment=lerp(i.dye.rgb,fresh,.62h)*lerp(.71h,1.10h,fibre);
                    #endif
                #elif defined(_COAST_GRASS)
                    // Packed blade colour includes cooler roots, wax-free blade faces and occasional dry tips.
                    pigment=i.dye.rgb*lerp(half3(.75h,.86h,.68h),half3(1.18h,1.21h,.87h),grain);
                #elif defined(_COAST_MOSS)
                    pigment=i.dye.rgb*(.68h+.41h*grain)*lerp(half3(.81h,.99h,.76h),half3(1.22h,1.21h,.91h),nDotUp);
                #elif defined(_COAST_FOLIAGE)
                    // Macro colour is painted per branch/crown by Blender, and finer needles change
                    // hue with exposed faces. No unlit green cones or glossy plastic clearcoat.
                    half exposed=saturate(n.y*.70h+.29h);
                    half grainDetail=.78h+.39h*grain;
                    pigment=i.dye.rgb*grainDetail*lerp(half3(.74h,.92h,.94h),
                        half3(1.10h,1.14h,.79h),exposed);
                #elif defined(_COAST_BARK)
                    half fibres=.60h+.44h*grain+.16h*streak;
                    pigment=i.dye.rgb*half3(1.11h,.91h,.80h)*fibres;
                #else
                    pigment*=lerp(1.0h,.57h,wet);
                #endif
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
                half lambert=saturate(dot(n,sun.direction));
                half3 sky = SAMPLE_GI(i.lightmapUV, i.vertexSH, n);
                #if defined(LIGHTMAP_ON)
                    half3 diffuse = sky;
                #else
                half3 diffuse=clamp(sky*half3(.95h,.95h,1.02h),
                    half3(.350h,.363h,.392h),half3(.56h,.58h,.62h));
                #if defined(_COAST_BEDROCK)
                    diffuse=clamp(sky*half3(.85h,.89h,1.0h),
                        half3(.202h,.233h,.272h),half3(.49h,.51h,.57h));
                    diffuse*=.90h+.19h*saturate(n.y);
                #elif defined(_COAST_FOLIAGE) || defined(_COAST_BARK) || defined(_COAST_GRASS) || defined(_COAST_MOSS) || defined(_COAST_TURF) || defined(_COAST_FRINGE)
                    diffuse=clamp(sky,half3(.23h,.28h,.31h),half3(.53h,.57h,.61h));
                    diffuse*=.83h+.25h*saturate(n.y);
                    #if defined(_COAST_TURF)
                        diffuse=max(diffuse,half3(.285h,.319h,.311h));
                    #endif
                    #if defined(_COAST_FOLIAGE)
                        lambert=saturate((dot(n,sun.direction)+.08h)*.925h);
                    #elif defined(_COAST_GRASS) || defined(_COAST_FRINGE)
                        lambert=saturate((dot(n,sun.direction)+.23h)*.84h);
                    #endif
                #endif
                #endif
                half3 result=pigment*(diffuse + sun.color*(.90h*lambert*sun.shadowAttenuation));
                #if defined(_COAST_FOLIAGE)
                    half facing=saturate(dot(n, sun.direction));
                    result += pigment*half3(.31h,.23h,.06h)*facing*facing*.22h;
                #endif
                half3 view=normalize(GetWorldSpaceViewDir(i.w));
                half l=saturate(dot(n,normalize(view+sun.direction)));
                half shine=l*l; shine*=shine; shine*=shine;
                half dotR=1.0h-saturate(dot(n,view));
                #if defined(_COAST_BEDROCK)
                    // Rough dark tide foot with a muted, mineral-dependent sheen rather than varnish.
                    half worn=(.023h+.039h*face)*(1.0h-.76h*fissure)*wet;
                    result+=sun.color*shine*lambert*sun.shadowAttenuation*worn;
                    result+=half3(.034h,.048h,.057h)*wet*dotR*dotR*.37h;
                #elif !defined(_COAST_FOLIAGE) && !defined(_COAST_BARK) && !defined(_COAST_GRASS) && !defined(_COAST_MOSS) && !defined(_COAST_TURF) && !defined(_COAST_FRINGE)
                    result+=sun.color*shine*lambert*sun.shadowAttenuation*(.018h+.12h*iron+.038h*wet);
                    result+=half3(.055h,.062h,.071h)*(wet*.27h + iron*.45h)*dotR*dotR;
                #endif
                result+=_Lamp*(.67h+.33h*nDotUp)*pigment*half3(1.30h,.92h,.48h);
                return half4(MixFog(Sea1Grade(result),i.fog),1);
                #endif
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
            #define COAST_BOUNCE_ALBEDO clamp(v.dye.rgb, .02h, .78h)
            #include "Sea1BounceMeta.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
