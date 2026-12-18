using System.Collections.Generic;
using MyVrGame.EditorTools.Builders;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    public sealed class Sea1SwellTests
    {
        private const string Profile = "Assets/_Game/Data/Water/Sea1DirectionalSwells.asset";
        private const string Probe = "Assets/_Game/Art/Shaders/Sea1SwellParityProbe.shader";
        private const int Count = 324;
        private static readonly Vector2 Boat = new Vector2(-32f,-32f);
        private static readonly Vector2 Camera = new Vector2(-24f,-28f);

        private static WaveTerm[] Terms()
        {
            var profile = AssetDatabase.LoadAssetAtPath<Sea1SwellProfile>(Profile);
            Assert.IsNotNull(profile,"Baked Sea1 directional swell asset missing");
            return profile.Terms();
        }

        [Test]
        public void Mesh_UsesMidDistanceRingsNotFinerTriangleInflation()
        {
            var settings = WaterMeshSettings.Default;
            settings.innerRadius = 7f;
            settings.innerSpacing = .148f;
            settings.growthLength = 2.6f;
            settings.swellMidRadius = 47f;
            settings.swellMidSpacing = 1.21f;
            settings.swellFarRadius = 86f;
            settings.swellFarSpacing = 2.3f;
            var radii = new List<float>();
            var rings = new List<int>();
            WaterMeshGenerator.ComputeRings(settings,radii,rings);
            int tris = WaterMeshGenerator.CountTriangles(rings);
            Assert.That(tris,Is.InRange(30000,39000));
            Assert.That(settings.SpacingAt(22f),Is.LessThanOrEqualTo(1.22f));
            Assert.That(settings.SpacingAt(64f),Is.LessThanOrEqualTo(2.31f));
        }

        [Test]
        public void GenuineGeometryMovesTheShelf_ButProtectsTheBoatExactly()
        {
            var field = new Sea1SwellField(Terms());
            field.SetBoat(Boat,new Vector2(0.8f,0.1f));
            field.SetView(Camera);
            var point = new Vector2(-38.8f,-35.2f);
            float min = 20f, max = -20f;
            int wet=0, dry=0;
            for (int i=0;i<240;i++)
            {
                field.Sample(point, i*.086f, out float y, out _, out _);
                min = Mathf.Min(min,y);
                max = Mathf.Max(max,y);
                if (y > .065f) wet++;
                if (y < .065f) dry++;
                float a=i*1.17f;
                field.Sample(Boat+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*3.54f,
                    i*.086f,out float safe,out Vector2 slope,out float speed);
                Assert.AreEqual(0f,safe);
                Assert.AreEqual(Vector2.zero,slope);
                Assert.AreEqual(0f,speed);
            }
            Debug.Log($"[Sea1Swell] cove 20.6 s: crest minus trough {max-min:F3} m; protected samples exact zero");
            Assert.That(max-min,Is.InRange(.25f,.90f));
            Assert.Greater(wet,15,"A genuine rising surface should cover the test elevation.");
            Assert.Greater(dry,15,"The retreating surface must reveal the same elevation.");
        }

        [Test]
        public void GuardEdges_KeepsNormalDerivativeContinuous()
        {
            var field = new Sea1SwellField(Terms());
            field.SetBoat(Boat,Vector2.zero);
            field.SetView(Camera);
            foreach (float edge in new[]{ Sea1SwellProfile.ProtectFrom, Sea1SwellProfile.ProtectThrough })
            {
                Vector2 p = Boat+Vector2.right*edge;
                Vector2 d = Vector2.right*.0025f;
                field.Sample(p-d,11.7f,out _,out var a,out _);
                field.Sample(p,11.7f,out _,out var b,out _);
                field.Sample(p+d,11.7f,out _,out var c,out _);
                Assert.Less(Vector2.Distance(b-a,c-b),.000018f);
            }
        }

        [Test]
        public void RockContacts_DampenBothWaveSets_AndLeaveOpenWaterUnchanged()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool loaded = scene.isLoaded;
            if (!loaded) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Sea1Builder.ScenePath,
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var driver = Sea1Builder.InScene<Sea1SwellDriver>(scene);
                var source = driver.GetComponent<WaterSource>();
                var water = source.BuildQuery();
                var shortWaves = new WaveSampler(source.Waves);
                Texture2D map = AssetDatabase.LoadAssetAtPath<Texture2D>(Sea1ShelvesBuilder.RockAmplitudePath);
                Assert.AreEqual(TextureFormat.R8, map.format);
                Assert.IsTrue(map.isReadable);
                Assert.AreEqual(1, map.mipmapCount);
                Assert.AreEqual(FilterMode.Bilinear, map.filterMode);
                Assert.AreEqual(TextureWrapMode.Clamp, map.wrapMode);
                Assert.AreEqual(1f, driver.AmplitudeAt(ReferenceCoastBuilder.Buoy.x, ReferenceCoastBuilder.Buoy.z),
                    "a floating prop cannot leave a stationary seam");
                int calm = 0, edge = 0, open = 0;
                for (int i = 0; i < 2048; i++)
                {
                    float x = (i % 64 - 32) * 1.4f, z = (i / 64 - 16) * 2.8f;
                    float k = driver.AmplitudeAt(x, z);
                    if (k == 0f) calm++;
                    else if (k < 1f) edge++;
                    else open++;
                    shortWaves.Sample(x, z, 12f, out var sample);
                    driver.Field.Sample(new Vector2(x, z), 12f, out float swell, out _, out float rise);
                    water.Sample(x, z, 12f, out var w);
                    Assert.AreEqual(source.LevelY + k * (sample.Height + swell), w.SurfaceY, .0001f);
                    Assert.AreEqual(k * (sample.OrbitalVelocity.y + rise), w.Velocity.y, .0001f);
                    if (k == 0f) Assert.AreEqual(Vector3.up, w.Normal);
                }
                Assert.That(calm, Is.Positive);
                Assert.That(edge, Is.Positive);
                Assert.That(open, Is.GreaterThan(1024));
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 512; i++) water.Sample(i * .2f - 48f, 21f, 12f, out _);
                Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
            }
            finally { if (!loaded) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void GpuVertexHeightAndSlopeMatchTheCpuField()
        {
            var terms=Terms();
            var field=new Sea1SwellField(terms);
            var velocity = new Vector2(.83f,-.35f);
            field.SetBoat(Boat,velocity);
            field.SetView(Camera);
            var points = new Color[Count];
            for (int i=0;i<Count;i++)
            {
                float dist=.18f*i;
                float angle=2.399963f*i;
                points[i]=new Color(Boat.x+Mathf.Sin(angle)*dist,Boat.y+Mathf.Cos(angle)*dist,
                    i%2==0?599.97f-i*.011f:i*.387f);
            }
            var a=new Vector4[6];
            var b=new Vector4[6];
            for (int i=0;i<6;i++) { a[i]=terms[i].PackA(); b[i]=terms[i].PackB(); }
            Shader.SetGlobalVectorArray("_Sea1SwellA",a);
            Shader.SetGlobalVectorArray("_Sea1SwellB",b);
            Shader.SetGlobalVector("_Sea1SwellBoat",new Vector4(Boat.x,Boat.y,Sea1SwellProfile.ProtectFrom,Sea1SwellProfile.ProtectThrough));
            Shader.SetGlobalVector("_Sea1SwellView",new Vector4(Camera.x,Camera.y,0f,0f));
            Shader.SetGlobalVector("_Sea1SwellBoatVelocity",new Vector4(velocity.x,velocity.y,0f,0f));
            Shader.SetGlobalFloat("_Sea1SwellActive",1f);
            Shader probe = AssetDatabase.LoadAssetAtPath<Shader>(Probe);
            Assert.IsNotNull(probe);
            Assert.IsTrue(probe.isSupported);
            var mat = new Material(probe);
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Sea1ShelvesBuilder.RockAmplitudePath);
            mat.SetTexture("_Sea1RockAmplitude", map);
            float min = Sea1ShelvesBuilder.Min, inv = 1f / Sea1ShelvesBuilder.Extent;
            mat.SetVector("_Sea1ShoreRect", new Vector4(min, min, inv, 0f));
            var input = new Texture2D(Count,1,TextureFormat.RGBAFloat,false,true) { filterMode=FilterMode.Point };
            var output = new Texture2D(Count,1,TextureFormat.RGBAFloat,false,true);
            var rt = new RenderTexture(Count,1,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
            RenderTexture previous=RenderTexture.active;
            try
            {
                input.SetPixels(points);
                input.Apply(false);
                mat.SetTexture("_Inputs",input);
                Graphics.Blit(input,rt,mat);
                RenderTexture.active=rt;
                output.ReadPixels(new Rect(0,0,Count,1),0,0);
                output.Apply(false);
                Color[] px=output.GetPixels();
                float err=0f, slopeErr=0f, verticalErr=0f;
                int damped=0;
                for(int i=0;i<Count;i++)
                {
                    field.Sample(new Vector2(points[i].r,points[i].g),points[i].b,out float y,out Vector2 norm,out float rising);
                    float k=map.GetPixelBilinear((points[i].r-min)*inv-.5f/map.width,(points[i].g-min)*inv-.5f/map.height).r;
                    if (k>0f && k<1f) damped++;
                    y*=k; norm*=k; rising*=k;
                    err=Mathf.Max(err,Mathf.Abs(y-px[i].r));
                    slopeErr=Mathf.Max(slopeErr,Vector2.Distance(norm,new Vector2(px[i].g,px[i].b)));
                    verticalErr=Mathf.Max(verticalErr,Mathf.Abs(rising-px[i].a));
                }
                Debug.Log($"[Sea1Swell] GPU vs CPU height {err*1000f:F3} mm; slope {slopeErr:F5}; rise speed {verticalErr:F5} m/s over {Count} points.");
                Assert.That(damped,Is.Positive);
                Assert.That(err,Is.LessThan(.003f));
                Assert.That(slopeErr,Is.LessThan(.006f));
                Assert.That(verticalErr,Is.LessThan(.008f));
            }
            finally
            {
                Shader.SetGlobalFloat("_Sea1SwellActive",0f);
                Shader.SetGlobalVector("_Sea1SwellBoatVelocity",Vector4.zero);
                RenderTexture.active=previous;
                Object.DestroyImmediate(input); Object.DestroyImmediate(output); Object.DestroyImmediate(mat);
                Object.DestroyImmediate(rt);
            }
        }
    }
}
