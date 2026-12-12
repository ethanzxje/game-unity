using MyVrGame.Controls;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// Regression (2026-12-12, "cannot paddle with the controllers in the Simulator"): the oar rig in the content
    /// scene must reach the InputGateway on the rig in the persistent scene. Both prefabs have to point at the same
    /// runtime anchor asset, or the oars never read the controllers. Also the shipped physics settings the oars are
    /// tuned for (08-architecture.md: fixed step 1/72 s).
    /// </summary>
    public sealed class OarInputWiringTests
    {
        private const string BoatRigPath = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const string XrRigPath = "Assets/_Game/Prefabs/XRRig.prefab";

        private static Object Ref(Component component, string field)
        {
            return new SerializedObject(component).FindProperty(field).objectReferenceValue;
        }

        [Test]
        public void OarRigAndInputGateway_ShareTheInputAnchor()
        {
            var boatRig = AssetDatabase.LoadAssetAtPath<GameObject>(BoatRigPath);
            var xrRig = AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath);
            Assert.IsNotNull(boatRig, BoatRigPath + " missing: run the scene builder.");
            Assert.IsNotNull(xrRig, XrRigPath + " missing: run the scene builder.");
            OarRig oars = boatRig.GetComponentInChildren<OarRig>(true);
            InputGateway gateway = xrRig.GetComponentInChildren<InputGateway>(true);
            Assert.IsNotNull(oars);
            Assert.IsNotNull(gateway);

            Object fromOars = Ref(oars, "inputAnchor");
            Object fromGateway = Ref(gateway, "gatewayAnchor");

            Assert.IsInstanceOf<InputGatewayAnchor>(fromOars, "OarRig.inputAnchor not wired");
            Assert.AreSame(fromGateway, fromOars, "OarRig and InputGateway use different anchors");
        }

        [Test]
        public void BoatRig_HasTwoOarsOneTuning_LeftAndRight()
        {
            var boatRig = AssetDatabase.LoadAssetAtPath<GameObject>(BoatRigPath);
            Assert.IsNotNull(boatRig, BoatRigPath + " missing: run the scene builder.");
            OarRig rig = boatRig.GetComponentInChildren<OarRig>(true);
            OarBody[] oars = boatRig.GetComponentsInChildren<OarBody>(true);

            Assert.AreEqual(2, oars.Length);
            Assert.AreNotEqual(oars[0].Side, oars[1].Side, "one oar per side");
            Assert.AreSame(Ref(rig, "tuning"), Ref(oars[0], "tuning"));
            Assert.AreSame(Ref(rig, "tuning"), Ref(oars[1], "tuning"));
            Assert.AreEqual(2, boatRig.GetComponentsInChildren<OarFeedback>(true).Length, "feedback per blade");
        }

        [Test]
        public void ProjectSettings_FixedTimestep_Is72Hz()
        {
            // The serialized asset, not Time.fixedDeltaTime (a Play mode test may have changed the live value).
            Object timeManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0];
            SerializedProperty step = new SerializedObject(timeManager).FindProperty("Fixed Timestep");
            Assert.IsNotNull(step);
            SerializedProperty count = step.FindPropertyRelative("m_Count");
            double seconds;
            if (count != null)
            {
                SerializedProperty rate = step.FindPropertyRelative("m_Rate");
                seconds = count.longValue * (double)rate.FindPropertyRelative("m_Denominator").longValue
                    / rate.FindPropertyRelative("m_Numerator").longValue;
            }
            else
            {
                seconds = step.floatValue;
            }

            Assert.AreEqual(1.0 / 72.0, seconds, 1e-6, "08-architecture.md: fixed step = display rate (72 Hz)");
        }

        // User request 2026-12-12: no orange ball ("lump") on the oar handles; the oars show only the rowboat model.
        [Test]
        public void Oars_HaveNoHandleMarkerBall()
        {
            var boatRig = AssetDatabase.LoadAssetAtPath<GameObject>(BoatRigPath);
            Assert.IsNotNull(boatRig, BoatRigPath + " missing: run the scene builder.");
            Assert.IsEmpty(boatRig.GetComponentsInChildren<OarHandleMarker>(true));
            foreach (Transform t in boatRig.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreNotEqual("HandleMarker", t.name);
            }
        }
    }
}
