// Gerstner waves of the lagoon: the HLSL twin of MyVrGame.Water.WaveSampler (C#). Same terms, same formula, same
// numbers (WaterShaderParams pushes the WaveSet as globals). Keep both in step: WaveParityTests renders this through
// Hidden/MyVrGame/WaterParityProbe and compares with the C# sampler (<= 5 mm).
//
// Term i: cycles = invLambda * dot(dir, p) - freq * t + phase;  theta = 2*pi*frac(cycles)
//         X = p + horizAmp * dir * cos(theta);  Y = amp * sin(theta)
// _WaveAi = (dirX, dirZ, 1/lambda, freq Hz)   _WaveBi = (amp, horizAmp, phase cycles, 0)
// freq = n / 600 Hz, so the animation loops at the 600 s water time wrap (WaterTime.WrapSeconds).
#ifndef MYVRGAME_WATER_WAVES_INCLUDED
#define MYVRGAME_WATER_WAVES_INCLUDED

float4 _WaveA0, _WaveA1, _WaveA2, _WaveA3;
float4 _WaveB0, _WaveB1, _WaveB2, _WaveB3;
float _WaterTime;      // wrapped water time, s
float _WaterLevel;     // still water level, world Y
float4 _WaterCenter;   // xy = fade centre (world x, z), z = fade start, w = fade end (m)

static const float WATER_TWO_PI = 6.28318530718;

// One Gerstner term; accumulates displacement, height and the two surface tangents.
void WaterWaveTerm(float4 a, float4 b, float2 p, float t, float fade,
                   inout float2 disp, inout float height, inout float3 dPdx, inout float3 dPdz)
{
    float amp = b.x * fade;
    float horiz = b.y * fade;
    float cycles = a.z * dot(a.xy, p) - a.w * t + b.z;
    float theta = WATER_TWO_PI * frac(cycles);
    float s, c;
    sincos(theta, s, c);
    float k = WATER_TWO_PI * a.z;
    float2 d = a.xy;
    disp += horiz * d * c;
    height += amp * s;
    float wa = amp * k * c;
    float ws = horiz * k * s;
    dPdx += float3(-ws * d.x * d.x, wa * d.x, -ws * d.x * d.y);
    dPdz += float3(-ws * d.x * d.y, wa * d.y, -ws * d.y * d.y);
}

// Waves fade out with the distance of the rest position from the mesh centre (the far rings are too coarse for them).
float WaterWaveFade(float2 p)
{
    float d = distance(p, _WaterCenter.xy);
    return 1.0 - smoothstep(_WaterCenter.z, _WaterCenter.w, d);
}

// Rest position p (world x, z) at time t -> horizontal displacement, height above the still level and unit normal.
void WaterWaves(float2 p, float t, float fade, out float2 disp, out float height, out float3 normal)
{
    disp = 0;
    height = 0;
    float3 dPdx = float3(1, 0, 0);
    float3 dPdz = float3(0, 0, 1);
    WaterWaveTerm(_WaveA0, _WaveB0, p, t, fade, disp, height, dPdx, dPdz);
    WaterWaveTerm(_WaveA1, _WaveB1, p, t, fade, disp, height, dPdx, dPdz);
    WaterWaveTerm(_WaveA2, _WaveB2, p, t, fade, disp, height, dPdx, dPdz);
    WaterWaveTerm(_WaveA3, _WaveB3, p, t, fade, disp, height, dPdx, dPdz);
    normal = normalize(cross(dPdz, dPdx));
}

#endif
