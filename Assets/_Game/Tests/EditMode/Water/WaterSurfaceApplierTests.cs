using System;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 09-performance.md: 0 B GC per frame. The applier pushes WaveSet, level and wrapped water time every frame and keeps
    // the mesh centred, snapped to the finest spacing.
    public sealed class WaterSurfaceApplierTests
    {
        private GameObject root;
        private GameObject surface;
        private WaveSet set;
        private WaterSurfaceApplier applier;

        [SetUp]
        public void SetUp()
        {
            set = ScriptableObject.CreateInstance<WaveSet>();
            set.Configure(new[]
            {
                new WaveComponent(0f, 2f, 0.01f, 1f, 0f), new WaveComponent(60f, 1.4f, 0.01f, 1f, 0f),
                new WaveComponent(120f, 0.9f, 0.01f, 1f, 0f),
            });
            root = new GameObject("Water");
            var source = root.AddComponent<WaterSource>();
            var so = new SerializedObject(source);
            so.FindProperty("waveSet").objectReferenceValue = set;
            so.FindProperty("levelY").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            surface = new GameObject("Surface");
            surface.transform.SetParent(root.transform, false);
            var filter = surface.AddComponent<MeshFilter>();
            applier = root.AddComponent<WaterSurfaceApplier>();
            var aso = new SerializedObject(applier);
            aso.FindProperty("surface").objectReferenceValue = filter;
            aso.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(set);
        }

        [Test]
        public void Apply_PushesLevelAndWrappedTimeToTheShaderGlobals()
        {
            applier.SetTimeOverride(321.5f);
            applier.Apply();
            Assert.AreEqual(0.5f, Shader.GetGlobalFloat("_WaterLevel"));
            Assert.AreEqual(321.5f, Shader.GetGlobalFloat(WaterTime.ShaderGlobal));
            Assert.AreEqual(0.5f, surface.transform.position.y, 1e-6f);
        }

        // Bug (user report 2026-12-12, the lighthouse looks like it flies in the sky): the flow texture is shared, so Sea1 (lane off) drew
        // the RowingPool lane as a pale stripe across the open sea, a false horizon under the lighthouse.
        [Test]
        public void Apply_SwitchesTheBakedCurrentOffWhenTheSceneHasNoLane()
        {
            var so = new SerializedObject(root.GetComponent<WaterSource>());
            SerializedProperty laneOn = so.FindProperty("lane").FindPropertyRelative("enabled");

            laneOn.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            applier.Apply();
            Assert.AreEqual(1f, Shader.GetGlobalFloat(WaterShaderParams.CurrentGlobal), "lane on: the baked current is drawn");

            laneOn.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            applier.Apply();
            Assert.AreEqual(0f, Shader.GetGlobalFloat(WaterShaderParams.CurrentGlobal), "lane off: no stripe on the open sea");
        }

        [Test]
        public void Apply_CenterSnapsToTheFinestVertexSpacing()
        {
            applier.SetCenterOverride(new Vector3(3.333f, 1f, -7.771f));
            applier.Apply();
            Vector3 p = surface.transform.position;
            Assert.AreEqual(0f, Mathf.Abs(p.x / 0.15f - Mathf.Round(p.x / 0.15f)), 1e-3f);
            Assert.AreEqual(0f, Mathf.Abs(p.z / 0.15f - Mathf.Round(p.z / 0.15f)), 1e-3f);
            Assert.AreEqual(3.333f, p.x, 0.08f);
        }

        [Test]
        public void Apply_PerFrame_AllocatesNoManagedMemory()
        {
            applier.SetCenterOverride(Vector3.zero);
            applier.SetTimeOverride(1f);
            for (int i = 0; i < 10; i++)
            {
                applier.Apply();
            }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                applier.SetTimeOverride(i * 0.013f);
                applier.Apply();
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0L, after - before, "bytes allocated by 200 Apply() calls");
        }

        [Test]
        public void WaterTime_Wrap_KeepsAllWavePeriodsContinuous()
        {
            Assert.AreEqual(0f, WaterTime.Wrap(600.0), 1e-4f);
            Assert.AreEqual(1f, WaterTime.Wrap(1201.0), 1e-4f);
            Assert.AreEqual(599f, WaterTime.Wrap(-1.0), 1e-4f);
        }
    }
}
