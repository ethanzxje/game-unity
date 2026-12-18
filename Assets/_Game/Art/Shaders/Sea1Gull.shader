Shader "MyVrGame/Sea1Gull"
{
    Properties
    {
        [PerRendererData] _GullWing ("Wing lift, elbow, fade, fold", Vector) = (0,0,0,0)
        _CoastalMoon ("Moonlit plumage", Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _CoastalMoon;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Gull)
                UNITY_DEFINE_INSTANCED_PROP(float4, _GullWing)
            UNITY_INSTANCING_BUFFER_END(Gull)
            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half3 pigment : TEXCOORD1;
                half fog : TEXCOORD2;
                float4 fade : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float2 Fold(float2 v, float a)
            {
                float s,c; sincos(a,s,c);
                return float2(v.x*c-v.y*s,v.x*s+v.y*c);
            }
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 wing = UNITY_ACCESS_INSTANCED_PROP(Gull,_GullWing);
                float3 p=i.positionOS, n=i.normalOS;
                float side = p.x<0 ? -1.0 : 1.0;
                // Tapered shoulder bond; the outer primaries feather and lag the downstroke a little.
                float x=abs(p.x);
                float upper=wing.x*smoothstep(.063,.152,x);
                float tip=wing.y*smoothstep(.38,.70,x);
                float2 bent=Fold(float2(x-.083,p.y-.018),upper);
                bent+=Fold(float2(max(0,x-.38),0),upper+tip)-Fold(float2(max(0,x-.38),0),upper);
                p.xy=float2(side*(bent.x+.083),bent.y+.018);
                // Brake and sweep the wings back against the body in the final approach.
                // No fold is applied to tern/cormorant flight or the anatomically folded standing mesh.
                float squeeze=wing.w*smoothstep(.075,.14,x);
                p.x=lerp(p.x,side*(.089+.11*max(0,x-.089)),squeeze);
                p.y=lerp(p.y,.036+max(0,x-.13)*.13,squeeze);
                p.z-=squeeze*max(0,x-.105)*.48;
                float2 normal=Fold(float2(n.x*side,n.y),upper+tip);
                n.xy=float2(normal.x*side,normal.y);
                o.positionCS=TransformObjectToHClip(p);
                o.normalWS=half3(TransformObjectToWorldNormal(n));
                o.pigment=i.color.rgb;
                o.fade=float4(i.positionOS*90.0,wing.z);
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // Grain stays on the wings in both eyes as a distant bird leaves the pool.
                if(i.fade.w>0.0)
                    clip(frac(dot(floor(i.fade.xyz),float3(.754878,.569840,.381966)))-i.fade.w);
                Light sun=GetMainLight();
                half light=saturate(dot(normalize(i.normalWS),sun.direction));
                half3 day=half3(.40h,.44h,.49h)+sun.color*(.64h*light);
                half3 moon=half3(.148h,.188h,.278h)+sun.color*(.42h*light);
                half3 shade=lerp(day,moon,_CoastalMoon);
                return half4(MixFog(i.pigment*shade,i.fog),1);
            }
            ENDHLSL
        }
    }
}
