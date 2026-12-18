#ifndef MYVRGAME_SEA1_SWELL_INCLUDED
#define MYVRGAME_SEA1_SWELL_INCLUDED

#include "WaterWaves.hlsl"

// Sea1SwellField.cs evaluates the same vertical geometry, envelope and derivatives.
float _Sea1SwellActive;
float4 _Sea1SwellA[6];          // dirXZ, inverse wavelength, frequency (cycles / s)
float4 _Sea1SwellB[6];          // amplitude, unused, phase offset, unused
float4 _Sea1SwellBoat;          // moving centre XZ, protected start, protected end
float4 _Sea1SwellView;          // same eye centre as the generated radial mesh
float4 _Sea1SwellBoatVelocity;  // moving guard's interpolated velocity, world XZ
TEXTURE2D(_Sea1RockAmplitude);
float4 _Sea1ShoreRect;

float Sea1RockAmplitude(float2 p)
{
    if (_Sea1SwellActive < .5) return 1.0;
    float2 uv = (p - _Sea1ShoreRect.xy) * _Sea1ShoreRect.z;
    return SAMPLE_TEXTURE2D_LOD(_Sea1RockAmplitude, sampler_LinearClamp, uv, 0).r;
}

float Sea1SwellSmooth(float2 v, float low, float high, out float2 grad)
{
    float d2 = dot(v,v);
    grad = 0;
    if (d2 <= low*low) return 0;
    if (d2 >= high*high) return 1;
    float d = sqrt(d2);
    float inv = rcp(high-low);
    float u = (d-low)*inv;
    float q = u*(1.0-u);
    grad = v * (30.0*q*q*inv/d);
    return u*u*u*(u*(6.0*u-15.0)+10.0);
}

void Sea1Swell(float2 p,float t,out float y,out float2 slope,out float vertical)
{
    y=0;
    slope=0;
    vertical=0;
    if (_Sea1SwellActive < .5)
    {
        return;
    }
    float2 guardGrad;
    float guard=Sea1SwellSmooth(p-_Sea1SwellBoat.xy,_Sea1SwellBoat.z,_Sea1SwellBoat.w,guardGrad);
    if (guard <= 0.0)
    {
        return;
    }
    float2 rel=p-_Sea1SwellView.xy;
    const float TAU=6.28318530718;
    const float CREST=.105;
    [unroll] for(int i=0;i<6;i++)
    {
        float4 a=_Sea1SwellA[i], b=_Sea1SwellB[i];
        float2 lodGrad;
        float fade=1.0-Sea1SwellSmooth(rel,i<2?60.0:(i<4?35.0:20.0),i<2?86.0:(i<4?55.0:39.0),lodGrad);
        float theta=TAU*frac(dot(a.xy,p)*a.z-t*a.w+b.z);
        float s,c;
        sincos(theta,s,c);
        float h=b.x*(s+CREST*(2.0*s*s-1.0));
        float d=b.x*c*(1.0+4.0*CREST*s);
        y+=h*fade;
        slope+=d*TAU*a.z*fade*a.xy-h*lodGrad;
        vertical-=d*TAU*a.w*fade;
    }
    slope=slope*guard+y*guardGrad;
    vertical=vertical*guard-y*dot(_Sea1SwellBoatVelocity.xy,guardGrad);
    y*=guard;
}

void Sea1Swell(float2 p,float t,out float y,out float2 slope)
{
    float unused;
    Sea1Swell(p,t,y,slope,unused);
}
// World XZ lies on the rendered surface, not on a pre-wave mesh vertex. Undo the same two short
// horizontal Gerstner passes as WaveSampler before adding the shared swell at that actual position.
float Sea1SurfaceY(float2 worldXZ,float t)
{
    float2 rest=worldXZ, disp;
    float height, surge;
    float3 shortNormal;
    float2 longSlope;
    [unroll] for (int i=0;i<2;i++)
    {
        WaterWaves(rest,t,WaterWaveFade(rest),disp,height,shortNormal);
        rest=worldXZ-disp;
    }
    WaterWaves(rest,t,WaterWaveFade(rest),disp,height,shortNormal);
    Sea1Swell(worldXZ,t,surge,longSlope);
    return _WaterLevel+(height+surge)*Sea1RockAmplitude(worldXZ);
}
#endif
