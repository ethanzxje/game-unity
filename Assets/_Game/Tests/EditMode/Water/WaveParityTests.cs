using MyVrGame.Water;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water": the shader and the CPU WaveSampler evaluate the same WaveSet; parity error <= 5 mm.
    // The HLSL (WaterWaves.hlsl) is run on the GPU through Hidden/MyVrGame/WaterParityProbe at fixed points and times,
    // read back, and compared with WaveSampler. The Editor has a graphics device in the kit's verify run.
    public sealed class WaveParityTests
    {
        private const string ProbePath = "Assets/_Game/Art/Shaders/WaterParityProbe.shader";
        private const float ToleranceM = 0.005f;
        private const int PointCount = 512;

        private WaveSet set;
        private WaveSampler sampler;
        private Vector3[] points;   // rest x, z, t
        private Vector4[] disp;     // GPU: dx, dz, height
        private Vector4[] normals;  // GPU: normal

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            set = ScriptableObject.CreateInstance<WaveSet>();
            set.Configure(AssetDatabase.LoadAssetAtPath<WaveSet>("Assets/_Game/Data/Water/RowingPoolWaves.asset") != null
                ? CopyOf(AssetDatabase.LoadAssetAtPath<WaveSet>("Assets/_Game/Data/Water/RowingPoolWaves.asset"))
                : null);
            sampler = new WaveSampler(set);

            points = new Vector3[PointCount];
            var rng = new System.Random(1234);
            for (int i = 0; i < PointCount; i++)
            {
                float x = (float)(rng.NextDouble() * 20.0 - 10.0);
                float z = (float)(rng.NextDouble() * 20.0 - 10.0);
                // times across the whole wrap incl. the last seconds before it
                float t = i < 8 ? 599.9f - i * 0.37f : (float)(rng.NextDouble() * WaterTime.WrapSeconds);
                points[i] = new Vector3(x, z, t);
            }
            new WaterShaderParams().PushWaves(set);
            Shader.SetGlobalVector("_WaterCenter", new Vector4(0f, 0f, 1000f, 2000f));
            disp = Run(0);
            normals = Run(1);
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            Object.DestroyImmediate(set);
        }

        private static WaveComponent[] CopyOf(WaveSet src)
        {
            var c = new WaveComponent[src.Count];
            for (int i = 0; i < c.Length; i++)
            {
                c[i] = src[i];
            }
            return c;
        }

        private Vector4[] Run(int mode)
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ProbePath);
            Assert.IsNotNull(shader, "probe shader missing");
            Assert.IsTrue(shader.isSupported, "probe shader not supported / compile error");
            var mat = new Material(shader);
            var input = new Texture2D(PointCount, 1, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point };
            var colors = new Color[PointCount];
            for (int i = 0; i < PointCount; i++)
            {
                colors[i] = new Color(points[i].x, points[i].y, points[i].z, 0f);
            }
            input.SetPixels(colors);
            input.Apply(false);
            var rt = new RenderTexture(PointCount, 1, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear)
            {
                filterMode = FilterMode.Point,
            };
            var result = new Texture2D(PointCount, 1, TextureFormat.RGBAFloat, false, true);
            RenderTexture previous = RenderTexture.active;
            try
            {
                mat.SetTexture("_Inputs", input);
                mat.SetFloat("_Mode", mode);
                Graphics.Blit(input, rt, mat);
                RenderTexture.active = rt;
                result.ReadPixels(new Rect(0, 0, PointCount, 1), 0, 0);
                result.Apply(false);
                Color[] px = result.GetPixels();
                var outv = new Vector4[PointCount];
                for (int i = 0; i < PointCount; i++)
                {
                    outv[i] = px[i];
                }
                return outv;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(mat);
                Object.DestroyImmediate(input);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(result);
            }
        }

        [Test]
        public void ProbeShader_IsNotAllZeros_SoTheReadbackWorks()
        {
            float max = 0f;
            for (int i = 0; i < PointCount; i++)
            {
                max = Mathf.Max(max, Mathf.Abs(disp[i].z));
            }
            Assert.Greater(max, 0.01f, "GPU height readback is empty");
            Assert.AreEqual(1f, normals[0].x * normals[0].x + normals[0].y * normals[0].y + normals[0].z * normals[0].z, 1e-3f);
        }

        [Test]
        public void Height_GpuVsCpuSamplerAtTheSameRestPoint_WithinTolerance()
        {
            float max = 0f;
            int worst = 0;
            for (int i = 0; i < PointCount; i++)
            {
                sampler.SampleRest(points[i].x, points[i].y, points[i].z, out WaveSample cpu);
                float e = Mathf.Abs(cpu.Height - disp[i].z);
                if (e > max)
                {
                    max = e;
                    worst = i;
                }
            }
            sampler.SampleRest(points[worst].x, points[worst].y, points[worst].z, out WaveSample w);
            Debug.Log($"[WaveParity] rest-point height max error {max * 1000f:F4} mm over {PointCount} points");
            Assert.LessOrEqual(max, ToleranceM, $"worst point {points[worst]}: cpu {w.Height} gpu {disp[worst].z}");
        }

        [Test]
        public void Height_GpuSurfaceVsCpuSampleAboveTheDisplacedPoint_WithinFiveMillimeters()
        {
            // What physics needs: the shader draws the surface point X = p + D(p) at height Y(p); the sampler is asked for
            // the world (x, z) = X and must return Y there (two inverse iterations).
            float max = 0f;
            for (int i = 0; i < PointCount; i++)
            {
                float x = points[i].x + disp[i].x;
                float z = points[i].y + disp[i].y;
                sampler.Sample(x, z, points[i].z, out WaveSample cpu);
                max = Mathf.Max(max, Mathf.Abs(cpu.Height - disp[i].z));
            }
            Debug.Log($"[WaveParity] surface height max error {max * 1000f:F4} mm over {PointCount} points");
            Assert.LessOrEqual(max, ToleranceM);
        }

        [Test]
        public void Normal_GpuVsCpuSampler_WithinTolerance()
        {
            float max = 0f;
            for (int i = 0; i < PointCount; i++)
            {
                sampler.SampleRest(points[i].x, points[i].y, points[i].z, out WaveSample cpu);
                var gpu = new Vector3(normals[i].x, normals[i].y, normals[i].z);
                max = Mathf.Max(max, (cpu.Normal - gpu).magnitude);
            }
            Debug.Log($"[WaveParity] normal max error {max:F6} over {PointCount} points");
            Assert.LessOrEqual(max, 0.002f);
        }

        [Test]
        public void Displacement_GpuVsCpuSampler_WithinTolerance()
        {
            float max = 0f;
            for (int i = 0; i < PointCount; i++)
            {
                sampler.Displacement(points[i].x, points[i].y, points[i].z, out float dx, out float dz);
                max = Mathf.Max(max, Mathf.Max(Mathf.Abs(dx - disp[i].x), Mathf.Abs(dz - disp[i].y)));
            }
            Assert.LessOrEqual(max, ToleranceM);
        }

        [Test]
        public void PushedGlobals_EqualTheWaveSetTerms()
        {
            // The applier pushes exactly the numbers the sampler resolves from the WaveSet.
            var terms = new WaveTerm[WaveSet.MaxComponents];
            set.Resolve(terms);
            for (int i = 0; i < WaveSet.MaxComponents; i++)
            {
                Assert.AreEqual(terms[i].PackA(), Shader.GetGlobalVector("_WaveA" + i));
                Assert.AreEqual(terms[i].PackB(), Shader.GetGlobalVector("_WaveB" + i));
            }
        }
    }
}
