using System.Reflection;
using MyVrGame.EditorTools.Builders;
using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// Scene 9 of 16-scene-script.md as built in the shipped LampRoom scene: a visible reef 150 m out on the ship's
    /// course, and a title card that shows the game's name as text (not a texture).
    /// </summary>
    public class EndingSceneTests
    {
        private Scene scene;

        [OneTimeSetUp]
        public void Open()
        {
            scene = EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath, OpenSceneMode.Additive);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (scene.IsValid())
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private Transform Find(string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t;
                    }
                }
            }
            return null;
        }

        private static Bounds RenderBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Assert.IsNotEmpty(renderers, root.name + " has renderers");
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                b.Encapsulate(r.bounds);
            }
            return b;
        }

        [Test]
        public void Reef_OneHundredFiftyMetresOut_StandsOutOfTheSea()
        {
            // 16-scene-script.md scene 9: the reef the ship heads for, 150 m out, visible above the water.
            Transform reef = Find("Reef");
            Assert.IsNotNull(reef, "LampRoom has a Reef");
            Bounds b = RenderBounds(reef);
            Vector3 flat = b.center - LampRoomLayout.Stand;
            flat.y = 0f;
            Assert.AreEqual(150f, flat.magnitude, 10f, "reef 150 m from the stand point");
            Assert.GreaterOrEqual(b.max.y, LampRoomBuilder.SeaY + 2f, "rocks stand at least 2 m out of the sea");
            Assert.GreaterOrEqual(Mathf.Max(b.size.x, b.size.z), 8f, "wide enough to read at 150 m");
        }

        [Test]
        public void Ship_HeadsForTheReef()
        {
            Transform reef = Find("Reef");
            Transform ship = Find("Ship1");
            Assert.IsNotNull(reef);
            Assert.IsNotNull(ship, "LampRoom has the ending's Ship");
            Vector3 eye = LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight;
            Assert.That(Vector3.Distance(eye, ship.position), Is.InRange(90f, 110f));
            Assert.Less(Vector3.Angle(Find("TitleCard").position - eye, ship.position - eye), 18f);
            Vector3 toReef = reef.position - ship.position;
            toReef.y = 0f;
            Vector3 heading = ship.forward;
            heading.y = 0f;
            Assert.Less(Vector3.Angle(heading, toReef), 5f, "the reef is on the ship's course");
        }

        [Test]
        public void TitleCard_ShowsTheGameNameAsText()
        {
            Transform card = Find("TitleCard");
            Assert.IsNotNull(card, "LampRoom has a TitleCard");
            Transform title = card.Find("Title");
            Assert.IsNotNull(title, "TitleCard has a Title text");
            Assert.Less(card.Find("Panel").GetComponent<Renderer>().sharedMaterial.renderQueue,
                title.GetComponent<Renderer>().sharedMaterial.renderQueue);
            string text = null;
            foreach (Component c in title.GetComponents<Component>())
            {
                PropertyInfo p = c != null ? c.GetType().GetProperty("text") : null;
                if (p != null && p.PropertyType == typeof(string))
                {
                    text = (string)p.GetValue(c);
                    break;
                }
            }
            Assert.AreEqual(EndingCardsBuilder.GameTitle, text);
        }
    }
}
