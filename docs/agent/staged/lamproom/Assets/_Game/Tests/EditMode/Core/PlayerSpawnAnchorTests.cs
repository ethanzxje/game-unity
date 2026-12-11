using MyVrGame.Core.Flow;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Core.Tests
{
    public sealed class PlayerSpawnAnchorTests
    {
        private PlayerSpawnAnchor anchor;
        private GameObject a;
        private GameObject b;

        [SetUp]
        public void SetUp()
        {
            anchor = ScriptableObject.CreateInstance<PlayerSpawnAnchor>();
            a = new GameObject("A");
            b = new GameObject("B");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(anchor);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void SetAndClear_RaiseChanged_ClearOnlyByOwner()
        {
            PlayerSpawnPoint pa = a.AddComponent<PlayerSpawnPoint>();
            PlayerSpawnPoint pb = b.AddComponent<PlayerSpawnPoint>();
            int changes = 0;
            anchor.Changed += () => changes++;

            anchor.Set(pa);
            Assert.AreSame(pa, anchor.Spawn);
            anchor.Set(pa);
            Assert.AreEqual(1, changes, "setting the same point again is not a change");

            anchor.Clear(pb);
            Assert.AreSame(pa, anchor.Spawn, "another point cannot clear it");
            anchor.Clear(pa);
            Assert.IsNull(anchor.Spawn);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Facing_WithoutLookAt_IsOwnRotation()
        {
            a.transform.rotation = Quaternion.Euler(0f, 135f, 0f);
            PlayerSpawnPoint p = a.AddComponent<PlayerSpawnPoint>();
            Assert.AreEqual(135f, p.Facing.eulerAngles.y, 1e-3f);
            Assert.AreEqual(1.6f, p.EyeHeight, 1e-6f, "default virtual eye height");
        }
    }
}
