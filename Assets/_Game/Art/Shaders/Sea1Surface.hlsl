#ifndef SEA1_SURFACE_INCLUDED
#define SEA1_SURFACE_INCLUDED
// The gallery sees only the wide band of the crossing's moving surface.
#define SHOWCASE_FRESNEL_CAP .42
TEXTURE2D_ARRAY(_RippleA);
static const float2 WideDirection = float2(.9040,.4275);

float2 Rotate(float2 p,float2 cs)
{
    return float2(cs.x*p.x-cs.y*p.y, cs.y*p.x+cs.x*p.y);
}

#define PELAGIC_SLOPE(tex,uv,gx,gy,i0,i1,t) lerp(SAMPLE_TEXTURE2D_ARRAY_GRAD(tex,sampler_TrilinearRepeat,uv,i0,gx,gy).rg,SAMPLE_TEXTURE2D_ARRAY_GRAD(tex,sampler_TrilinearRepeat,uv,i1,gx,gy).rg,t)

half2 WideRipples(float2 p,float t,out float group,out float crossGroup,out float phase1)
{
    // Both wind groups and the frame pair repeat on the 600 s water clock.
    float phase0 = dot(p,float2(.83,.44)) + TWO_PI*(54.0*t-12.0)/600.0;
    phase1 = dot(p,float2(-.24,1.04)) - TWO_PI*(89.0/600.0)*t;
    group = sin(phase0*.50 + sin(phase1));
    crossGroup = cos(phase1 + sin(phase0)*.71);
    float2 uv = Rotate(p,WideDirection)*_RippleAParams.x + float2(.051*group,.029*crossGroup);
    float frame = t*_RippleAParams.w;
    float index = fmod(floor(frame),_RippleAParams.z);
    half2 slope = PELAGIC_SLOPE(_RippleA,uv,ddx(uv),ddy(uv),index,
        fmod(index+1.0,_RippleAParams.z),frac(frame));
    return (slope*2.0h-1.0h)*half(_RippleAParams.y);
}

float Dielectric(float cosA, float eta)
{
    cosA = saturate(cosA);
    float cosB = sqrt(max(1e-5, 1.0 - (1.0 - cosA*cosA) / (eta*eta)));
    float rs = (cosA - eta*cosB) / max(1e-5, cosA + eta*cosB);
    float rp = (eta*cosA - cosB) / max(1e-5, eta*cosA + cosB);
    return 0.5 * (rs*rs + rp*rp);
}

// Unresolved slopes widen the cosine before the exact dielectric term.
float ShowcaseFresnel(float c,float variance)
{
    c = saturate(c);
    return saturate(Dielectric(sqrt(c*c+variance*(1.0-c*c)),1.333));
}
#endif
