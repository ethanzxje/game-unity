#ifndef SEA1_GRADE
#define SEA1_GRADE
// Gallery meshes share Sea1 materials. A zero matrix leaves all other scenes in their own world frame.
float4x4 _WorldToCoast;
float3 CoastPosition(float3 world)
{
    return _WorldToCoast._m33 > 0 ? mul(_WorldToCoast,float4(world,1)).xyz : world;
}
float3 CoastDirection(float3 world)
{
    return _WorldToCoast._m33 > 0 ? mul((float3x3)_WorldToCoast,world) : world;
}
// The gallery frame is rigid, so its transpose returns a slope or normal to the room.
float3 CoastToWorldDirection(float3 coast)
{
    return _WorldToCoast._m33 > 0 ? mul(coast,(float3x3)_WorldToCoast) : coast;
}
// Linear working colour. A chroma-preserving shoulder keeps detail below the LDR eye-buffer ceiling.
half _CoastalGrade;
half3 Sea1Grade(half3 light)
{
    half3 original = light;
    half peak = max(light.r, max(light.g, light.b));
    half shade = saturate(1.0h - peak * 2.25h);
    light *= lerp(half3(1.035h, 1.008h, .971h), half3(.97h, 1.05h, 1.14h), shade);
    peak = max(light.r, max(light.g, light.b));
    half excess = max(peak - .59h, 0.h);
    half shoulder = .59h + .41h * excess / (.41h + excess);
    return lerp(original, light * (shoulder / max(.59h, peak)), _CoastalGrade);
}
#endif
