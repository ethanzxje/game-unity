using System.Collections;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Boat.Tests
{
    /// <summary>
    /// A crate on real water (wave sampler + level + current, registered in a <see cref="WaterAnchor"/>): it steps
    /// without exceptions and floats. Regression: the prop threw every FixedUpdate once the scene's water was live.
    /// </summary>
    public sealed class FloatingPropTests
    {
        private sealed class Stream : ICurrentField
        {
            public Vector2 VelocityAt(float x, float z)
            {
                return new Vector2(0.3f, 0f);
            }
        }

        private GameObject crate;
        private WaterAnchor anchor;
        private WaveSet waves;

        [TearDown]
        public void TearDown()
        {
            if (crate != null)
            {
                Object.Destroy(crate);
            }
            if (anchor != null)
            {
                Object.Destroy(anchor);
            }
            if (waves != null)
            {
                Object.Destroy(waves);
            }
        }

        private WaterQuery RealQuery()
        {
            waves = ScriptableObject.CreateInstance<WaveSet>();
            waves.Configure(new[]
            {
                new WaveComponent(20f, 2.4f, 0.015f, 0.5f, 0f),
                new WaveComponent(110f, 1.1f, 0.008f, 0.5f, 0.3f),
            });
            return new WaterQuery(new WaveSampler(waves), new ConstantWaterLevel(0f), new Stream());
        }

        private FloatingProp MakeCrate(bool active)
        {
            crate = new GameObject("CrateUnderTest");
            crate.SetActive(active);
            crate.transform.position = new Vector3(40f, 0.3f, -40f);
            crate.AddComponent<BoxCollider>().size = new Vector3(0.5f, 0.5f, 0.5f);
            crate.AddComponent<Rigidbody>();
            return crate.AddComponent<FloatingProp>();
        }

        [UnityTest]
        public IEnumerator RealWaterFromAnchor_StepsWithoutExceptions_AndFloats()
        {
            anchor = ScriptableObject.CreateInstance<WaterAnchor>();
            FloatingProp prop = MakeCrate(false);
            // The builder wires this serialized field; a test has no builder.
            typeof(FloatingProp).GetField("waterAnchor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(prop, anchor);
            crate.SetActive(true);

            // No water registered yet, then the scene's water comes alive.
            yield return new WaitForFixedUpdate();
            anchor.Set(RealQuery(), this);
            for (int i = 0; i < 216; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            LogAssert.NoUnexpectedReceived();
            Vector3 p = prop.Body.position;
            Assert.That(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), Is.False);
            Assert.That(p.y, Is.InRange(-0.25f, 0.25f), "the crate floats at the surface");
            Assert.That(prop.Body.linearVelocity.x, Is.GreaterThan(0.05f), "the crate drifts with the current");
        }

        [Test]
        public void StepBeforeAwake_InitializesItself()
        {
            // State after a script reload in Play mode: Awake does not run again and plain C# state is gone.
            FloatingProp prop = MakeCrate(false);
            prop.Water = RealQuery();
            prop.ManualStepping = true;
            Assert.DoesNotThrow(() => prop.Step(1f / 72f, 0f));
            Assert.That(prop.Body, Is.Not.Null);
        }
    }
}
