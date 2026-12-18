using System;
using UnityEngine;

namespace MyVrGame.Environment
{
    /// <summary>
    /// Everything one time-of-day preset sets (04-art-direction.md "Mood per time of day"): sun, sky gradient, sun
    /// disk and glow, belt of Venus, relit or HDRI cloud layer, stars, night sky meshes, fog, ambient. Plain values, no Unity objects, so a
    /// blend of two presets is a pure function (<see cref="Lerp"/>). Colors are authored in sRGB (Inspector) and
    /// blended in linear space. The fog color is not stored: it is always the horizon color, so the far water meets
    /// the sky without a seam (04 "Mist").
    /// </summary>
    [Serializable]
    public struct EnvironmentState
    {
        [Header("Sun (or moon at night): the scene's directional light")]
        [Tooltip("Height of the sun above the horizon, degrees (negative = below).")]
        public float SunElevation;
        [Tooltip("Compass direction of the sun, degrees: 0 = +Z, 90 = +X.")]
        public float SunAzimuth;
        public Color SunLightColor;
        public float SunIntensity;
        [Range(0f, 1f)] public float ShadowStrength;
        [Range(0f, 1f)] public float CoastalGrade;

        [Header("Sky gradient")]
        public Color SkyTop;
        public Color SkyHorizon;
        public Color SkyBelowHorizon;
        [Tooltip("Exponent of the horizon → top blend: higher = thinner bright band at the horizon.")]
        public float HorizonSharpness;

        [Header("Sun in the sky")]
        public Color SunGlowColor;
        [Tooltip("Strength of the wide forward-scatter glow around the sun.")]
        public float SunGlow;
        [Tooltip("Exponent of the wide glow: higher = tighter.")]
        public float SunGlowSize;
        [Tooltip("Tight bright halo around the disk (× glow color).")]
        public float SunHalo;
        public Color SunDiskColor;
        [Tooltip("Disk brightness added to the sky (0 = no disk).")]
        public float SunDisk;
        [Tooltip("Angular diameter of the disk, degrees (real sun and moon: 0.53; drawn larger so it stays ≥ 2 px in the headset).")]
        public float SunDiskSize;

        [Header("Belt of Venus (pink band opposite a low sun)")]
        public Color AntiSunColor;
        [Range(0f, 1f)] public float AntiSun;

        [Header("Clouds (relit cloud mask)")]
        public Color CloudLit;
        public Color CloudShade;
        [Tooltip("0 = clear sky, 1 = the full cloud mask.")]
        [Range(0f, 1f)] public float CloudCoverage;
        [Tooltip("Opacity of the clouds over the sky gradient.")]
        [Range(0f, 1f)] public float CloudOpacity;
        [Tooltip("Clouds fade into the gradient below this sin(elevation).")]
        [Range(0.01f, 0.6f)] public float CloudFade;
        [Tooltip("Silver lining: sun-colored glow of cloud edges toward the sun.")]
        public float CloudSilver;
        [Tooltip("Turn of the cloud layer around Y, degrees: each preset shows another part of the sky.")]
        public float CloudYaw;

        [Header("Photo clouds (RowingGame's HDRI cloud layer instead of the relit mask)")]
        [Tooltip("≥ 0.5 = draw the HDRI cloud sky (tint = Cloud Lit, strength = Cloud Opacity) instead of the relit mask.")]
        [Range(0f, 1f)] public float CloudPhoto;
        public float CloudExposure;
        public float CloudSaturation;
        public float CloudContrast;
        [Tooltip("Drift of the cloud layer around the player, degrees per second (kept slow: the sky must never read as the world turning).")]
        public float CloudSpeed;
        [Tooltip("Hide the HDRI's painted sun / moon where the preset has its own: its direction in the HDRI's own space (before the yaw). Zero = keep it.")]
        public Vector3 CloudHideDir;
        [Tooltip("Radius of the soft clearing over the hidden painted sun / moon, degrees.")]
        public float CloudHideRadius;
        [Tooltip("Fill of the clearing: the HDRI sky color around the painted sun / moon (linear, as measured on the HDRI).")]
        public Vector3 CloudHideFill;

        [Header("Stars")]
        [Tooltip("0 = no stars.")]
        public float Stars;

        [Header("Night sky props (RowingGame's star dome and moon disc meshes)")]
        [Tooltip("≥ 0.5 = show the star dome.")]
        [Range(0f, 1f)] public float StarDome;
        [Tooltip("≥ 0.5 = show the moon disc where the light comes from (the directional light is the moon at night).")]
        [Range(0f, 1f)] public float MoonDisc;

        [Header("Fog (color = horizon color)")]
        public float FogStart;
        public float FogEnd;

        [Header("Ambient (trilight)")]
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;

        /// <summary>Fog color (sRGB, like RenderSettings.fogColor): the horizon color.</summary>
        public Color FogColor => SkyHorizon;

        /// <summary>The HDRI (photo) cloud layer is drawn instead of the relit mask.</summary>
        public bool UsesPhotoClouds => CloudPhoto >= 0.5f;

        /// <summary>The star dome mesh is shown.</summary>
        public bool ShowsStarDome => StarDome >= 0.5f;

        /// <summary>The moon disc mesh is shown.</summary>
        public bool ShowsMoonDisc => MoonDisc >= 0.5f;

        /// <summary>
        /// Blend of <paramref name="a"/> and <paramref name="b"/> at <paramref name="t"/> (clamped to 0..1). t = 0 and
        /// t = 1 return the inputs exactly. Colors blend in linear space, the azimuth along the shorter arc.
        /// </summary>
        public static EnvironmentState Lerp(in EnvironmentState a, in EnvironmentState b, float t)
        {
            if (!(t > 0f))
            {
                return a;
            }
            if (t >= 1f)
            {
                return b;
            }
            EnvironmentState s;
            s.SunElevation = Mathf.Lerp(a.SunElevation, b.SunElevation, t);
            s.SunAzimuth = Mathf.Repeat(Mathf.LerpAngle(a.SunAzimuth, b.SunAzimuth, t), 360f);
            s.SunLightColor = LerpColor(a.SunLightColor, b.SunLightColor, t);
            s.SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t);
            s.ShadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, t);
            s.CoastalGrade = Mathf.Lerp(a.CoastalGrade, b.CoastalGrade, t);
            s.SkyTop = LerpColor(a.SkyTop, b.SkyTop, t);
            s.SkyHorizon = LerpColor(a.SkyHorizon, b.SkyHorizon, t);
            s.SkyBelowHorizon = LerpColor(a.SkyBelowHorizon, b.SkyBelowHorizon, t);
            s.HorizonSharpness = Mathf.Lerp(a.HorizonSharpness, b.HorizonSharpness, t);
            s.SunGlowColor = LerpColor(a.SunGlowColor, b.SunGlowColor, t);
            s.SunGlow = Mathf.Lerp(a.SunGlow, b.SunGlow, t);
            s.SunGlowSize = Mathf.Lerp(a.SunGlowSize, b.SunGlowSize, t);
            s.SunHalo = Mathf.Lerp(a.SunHalo, b.SunHalo, t);
            s.SunDiskColor = LerpColor(a.SunDiskColor, b.SunDiskColor, t);
            s.SunDisk = Mathf.Lerp(a.SunDisk, b.SunDisk, t);
            s.SunDiskSize = Mathf.Lerp(a.SunDiskSize, b.SunDiskSize, t);
            s.AntiSunColor = LerpColor(a.AntiSunColor, b.AntiSunColor, t);
            s.AntiSun = Mathf.Lerp(a.AntiSun, b.AntiSun, t);
            s.CloudLit = LerpColor(a.CloudLit, b.CloudLit, t);
            s.CloudShade = LerpColor(a.CloudShade, b.CloudShade, t);
            s.CloudCoverage = Mathf.Lerp(a.CloudCoverage, b.CloudCoverage, t);
            s.CloudOpacity = Mathf.Lerp(a.CloudOpacity, b.CloudOpacity, t);
            s.CloudFade = Mathf.Lerp(a.CloudFade, b.CloudFade, t);
            s.CloudSilver = Mathf.Lerp(a.CloudSilver, b.CloudSilver, t);
            s.CloudYaw = Mathf.Repeat(Mathf.LerpAngle(a.CloudYaw, b.CloudYaw, t), 360f);
            // The cloud kind cannot blend (one shader variant): it switches at the middle of the blend.
            s.CloudPhoto = t < 0.5f ? a.CloudPhoto : b.CloudPhoto;
            s.CloudExposure = Mathf.Lerp(a.CloudExposure, b.CloudExposure, t);
            s.CloudSaturation = Mathf.Lerp(a.CloudSaturation, b.CloudSaturation, t);
            s.CloudContrast = Mathf.Lerp(a.CloudContrast, b.CloudContrast, t);
            // Everything tied to one HDRI switches with it: the drift (a blended speed would spin the layer, the
            // angle is time x speed), the clearing over its painted sun, and the night sky meshes.
            bool first = t < 0.5f;
            s.CloudSpeed = first ? a.CloudSpeed : b.CloudSpeed;
            s.CloudHideDir = first ? a.CloudHideDir : b.CloudHideDir;
            s.CloudHideRadius = first ? a.CloudHideRadius : b.CloudHideRadius;
            s.CloudHideFill = first ? a.CloudHideFill : b.CloudHideFill;
            s.StarDome = first ? a.StarDome : b.StarDome;
            s.MoonDisc = first ? a.MoonDisc : b.MoonDisc;
            s.Stars = Mathf.Lerp(a.Stars, b.Stars, t);
            s.FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t);
            s.FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t);
            s.AmbientSky = LerpColor(a.AmbientSky, b.AmbientSky, t);
            s.AmbientEquator = LerpColor(a.AmbientEquator, b.AmbientEquator, t);
            s.AmbientGround = LerpColor(a.AmbientGround, b.AmbientGround, t);
            return s;
        }

        /// <summary>sRGB colors blended in linear space (what the eye sees as an even fade), alpha linearly.</summary>
        public static Color LerpColor(Color a, Color b, float t)
        {
            Color la = a.linear;
            Color lb = b.linear;
            Color l = new Color(
                la.r + (lb.r - la.r) * t,
                la.g + (lb.g - la.g) * t,
                la.b + (lb.b - la.b) * t,
                a.a + (b.a - a.a) * t);
            Color g = l.gamma;
            g.a = l.a;
            return g;
        }
    }
}
