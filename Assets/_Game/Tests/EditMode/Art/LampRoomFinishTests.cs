using NUnit.Framework;
using MyVrGame.EditorTools.Builders;
using MyVrGame.Puzzle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Tests.Art
{
    public sealed class LampRoomFinishTests
    {
        [Test]
        public void Scene_UsesThinPrisms_AndKeepsOriginalV4RingAndFlameReferences()
        {
            Scene sc=SceneManager.GetSceneByPath(LampRoomBuilder.ScenePath);
            bool wasLoaded=sc.isLoaded;
            if(!wasLoaded)sc=EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath,OpenSceneMode.Additive);
            try
            {
                var puzzle=Sea1Builder.InScene<LampPuzzleController>(sc);
                Assert.IsNotNull(puzzle);
                var so=new SerializedObject(puzzle);
                var flame=so.FindProperty("flame").objectReferenceValue as GameObject;
                Assert.IsNotNull(flame);
                Assert.IsFalse(flame.activeSelf,"No source before the real puzzle switches on");
                Assert.IsNotNull(flame.GetComponent<GalleryFlame>());
                Assert.AreEqual(.028f,flame.transform.localPosition.y,.0001f);
                Assert.AreEqual("MyVrGame/GalleryWick",flame.GetComponent<Renderer>().sharedMaterial.shader.name);
                var lens=(Component)so.FindProperty("lensFrame").objectReferenceValue;
                var glass=LampRoomBuilder.FindDeep(lens.transform,"Lens_Glass").GetComponent<Renderer>();
                Assert.AreEqual("MyVrGame/LampRoomPrism",glass.sharedMaterial.shader.name);
                Assert.That(glass.sharedMaterial.GetFloat("_CoastalMoon"),Is.EqualTo(0f));
                Assert.IsNull(Lightmapping.GetLightingDataAssetForScene(sc),"no archived lighting bake must leak into the dawn gallery");
                var probe=Sea1Builder.InScene<ReflectionProbe>(sc);
                Assert.IsNotNull(probe);
                StringAssert.Contains("T_GalleryWorkshopGiltDawn",AssetDatabase.GetAssetPath(probe.customBakedTexture));

                var rings=so.FindProperty("rings");
                var slots=so.FindProperty("ringSlots");
                Assert.AreEqual(3,rings.arraySize);
                Assert.AreEqual(3,slots.arraySize);
                for(int i=0;i<3;i++)
                {
                    var piece=(Component)rings.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.That(Vector3.Distance(piece.transform.position,LampRoomLayout.PieceHomes[i]),Is.LessThan(.001f));
                    Assert.IsNotNull(slots.GetArrayElementAtIndex(i).objectReferenceValue);
                }
                Transform room=glass.transform;
                for(;room!=null && room.name!="Present";room=room.parent){}
                Assert.IsNotNull(room);
                Assert.IsNotNull(room.Find("Reference coastline through glass/Far arch"));
                Assert.IsNotNull(room.Find("Reference coastline through glass/Far village"));
                var sun=room.Find("Sun");
                var mirror=room.Find("Mirror");
                var shaft=room.Find("SunShaft");
                var patch=room.Find("SunPatchLight");
                Assert.That(Vector3.Angle(-sun.forward,shaft.up),Is.LessThan(.04f));
                Assert.That(Vector3.Angle(sun.forward,patch.forward),Is.LessThan(.04f));
                Assert.That(Vector3.Angle(-sun.forward,shaft.position-mirror.position),Is.LessThan(.04f));
                var window=shaft.position+shaft.up*shaft.localScale.y;
                Assert.AreEqual(LampRoomLayout.WallRadius,new Vector2(window.x,window.z).magnitude,.001f);
                Assert.That(window.y,Is.InRange(1.4f,1.8f),"the real dawn ray crosses at the height of the room glazing");
                Assert.AreSame(sun,so.FindProperty("sun").objectReferenceValue);
                Assert.That(room.Find("ReflectedBeam/Core").GetComponent<Renderer>().sharedMaterial.name,Is.EqualTo("M_GalleryDawnBounce"));
                Assert.AreEqual("MyVrGame/GallerySea",room.Find("Sea").GetComponent<Renderer>().sharedMaterial.shader.name);
                Assert.IsEmpty(room.Find("GalleryFinish").GetComponentsInChildren<Collider>());
                Assert.AreEqual(10,room.Find("GalleryFinish/Forged shelf brackets").childCount);
            }
            finally {if(!wasLoaded)EditorSceneManager.CloseScene(sc,true);}
        }
    }
}
