#ifndef SEA1_BOUNCE_META
#define SEA1_BOUNCE_META
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

// Average pigment per chart. Do not bake view-dependent sheen, detail normals or the grade into bounce.
struct CoastMetaVertex
{
    float3 positionOS : POSITION;
    float2 lightmapUV : TEXCOORD1;
    float2 dynamicUV : TEXCOORD2;
    half4 dye : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct CoastMetaVaryings
{
    float4 positionCS : SV_POSITION;
    half3 pigment : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

CoastMetaVaryings CoastMetaVert(CoastMetaVertex v)
{
    CoastMetaVaryings o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS = UnityMetaVertexPosition(v.positionOS, v.lightmapUV, v.dynamicUV);
    o.pigment = COAST_BOUNCE_ALBEDO;
    return o;
}

half4 CoastMetaFrag(CoastMetaVaryings i) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    MetaInput data = (MetaInput)0;
    data.Albedo = i.pigment;
    return MetaFragment(data);
}
#endif
