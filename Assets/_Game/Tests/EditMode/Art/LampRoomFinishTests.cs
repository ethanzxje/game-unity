using System.Linq;
using NUnit.Framework;
using MyVrGame.EditorTools.Builders;
using MyVrGame.Puzzle;
using MyVrGame.Water;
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
                var cabinet = Sea1Builder.InScene<MyVrGame.Radio.RadioSpeaker>(sc).transform.parent;
                Assert.AreEqual("PortableRadio", cabinet.name);
                Vector3 towardStand = Vector3.ProjectOnPlane(LampRoomLayout.Stand - cabinet.position, Vector3.up);
                Assert.Less(Vector3.Angle(cabinet.forward, towardStand), 30f);
                var book = Sea1Builder.InScene<LogbookController>(sc).transform;
                Vector3 table = LampRoomLayout.RepairTable;
                Quaternion toTable = Quaternion.Inverse(Quaternion.Euler(0f, LampRoomLayout.YawTowardAxis(table), 0f));
                Vector3 box = toTable * (book.parent.Find("Matchbox").position - table);
                Vector3 match = toTable * (book.parent.Find("Match").position - table);
                Vector3 journal = toTable * (book.position - table);
                Assert.AreEqual(-.12f, box.x, .001f);
                Assert.AreEqual(.17f, journal.x, .001f);
                Assert.AreEqual(.12f, box.z, .001f);
                Assert.AreEqual(box.z, journal.z, .001f);
                Assert.AreEqual(box.x, match.x, .001f);
                Assert.AreEqual(box.z, match.z, .001f);
                var drawer = book.parent.Find("Matchbox/Tray");
                var stick = book.parent.Find("Match");
                Assert.Less(Vector3.Distance(drawer.Find("MatchHome").position, stick.position), .0001f);
                var models = stick.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Matchstick_LOD")).ToArray();
                Assert.AreEqual(3, models.Length);
                foreach (var model in models)
                {
                    foreach (var vertex in model.sharedMesh.vertices)
                    {
                        Vector3 p = Quaternion.Inverse(drawer.rotation) * (model.transform.TransformPoint(vertex) - drawer.position);
                        Assert.Less(Mathf.Abs(p.z), .0249f, model.name);
                        Assert.Less(Mathf.Abs(p.x), .0165f, model.name);
                        Assert.That(p.y, Is.InRange(-.00611f, .0061f), model.name);
                    }
                }
                Assert.Less(Vector3.Dot(book.Find("Pages").up, LampRoomLayout.Stand - book.position), 0f,
                    "The top of the text faces away from the reader.");
                var page = book.GetComponentInChildren<BoxCollider>();
                Assert.Less(Mathf.Abs(journal.x) + page.size.x * .5f, LampRoomLayout.RepairTableSize.x * .5f);
                Assert.Less(Mathf.Abs(journal.z) + page.size.z * .5f, LampRoomLayout.RepairTableSize.y * .5f);
                var body = cabinet.Find("Cabinet").GetComponent<Renderer>();
                var bounds = body.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = body.transform.TransformPoint(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x, (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    Assert.Less(book.InverseTransformPoint(corner).z, -.5f * page.size.z, "Cabinet clear of the logbook");
                }
                var contact = cabinet.parent.Find("Radio_Body_LOD0");
                Assert.IsTrue(contact.Find(FurnitureColliders.ChildName).GetComponent<BoxCollider>().isTrigger);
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
                Assert.AreSame(AssetDatabase.LoadAssetAtPath<Material>(Quest3ArtBuilder.LensGlassMaterial), glass.sharedMaterial);
                Assert.That(glass.sharedMaterial.GetFloat("_CoastalMoon"),Is.EqualTo(0f));
                Assert.IsNull(Lightmapping.GetLightingDataAssetForScene(sc),"no archived lighting bake must leak into the dawn gallery");
                var probe=Sea1Builder.InScene<ReflectionProbe>(sc);
                Assert.IsNotNull(probe);
                StringAssert.Contains("T_GalleryWorkshopGiltDawn",AssetDatabase.GetAssetPath(probe.customBakedTexture));
                var strip = new Texture2D(2, 2);
                try
                {
                    string path = AssetDatabase.GetAssetPath(probe.customBakedTexture);
                    Assert.IsTrue(strip.LoadImage(System.IO.File.ReadAllBytes(path)));
                    Assert.IsNull(BuilderUtil.CubeFault(strip));
                }
                finally { Object.DestroyImmediate(strip); }

                var rings=so.FindProperty("rings");
                var slots=so.FindProperty("ringSlots");
                Assert.AreEqual(3,rings.arraySize);
                Assert.AreEqual(3,slots.arraySize);
                for(int i=0;i<3;i++)
                {
                    var piece=(Component)rings.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.AreSame(glass.sharedMaterial,piece.GetComponent<Renderer>().sharedMaterial);
                    Assert.That(Vector3.Distance(piece.transform.position,LampRoomLayout.PieceHomes[i]),Is.LessThan(.001f));
                    Assert.IsNotNull(slots.GetArrayElementAtIndex(i).objectReferenceValue);
                }
                Transform room=glass.transform;
                for(;room!=null && room.name!="Present";room=room.parent){}
                Assert.IsNotNull(room);
                var beam=room.Find("LensYaw/Beam");
                var spot=beam.Find("BeamLight").GetComponent<Light>();
                Assert.That(spot.innerSpotAngle,Is.InRange(0.1f,spot.spotAngle*.5f));
                var scatter=beam.Find("BeamCone").GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual("MyVrGame/GalleryBeam",scatter.shader.name);
                Assert.AreEqual("BeamFade",scatter.GetTexture("_BaseMap").name);
                int swept = 0;
                foreach (Grabbable prop in room.GetComponentsInChildren<Grabbable>(true))
                {
                    var shape = new SerializedObject(prop).FindProperty("sweepBox").objectReferenceValue as BoxCollider;
                    if (shape == null) continue;
                    Assert.AreEqual(GrabMode.Free, prop.Mode);
                    Assert.AreEqual(LayerMask.NameToLayer(FurnitureColliders.HandSurfaceLayer), shape.gameObject.layer);
                    Assert.IsTrue(shape.isTrigger, "prop boxes must not interfere with hands");
                    swept++;
                }
                Assert.AreEqual(7, swept, "match, matchbox, logbook, oil can and all three pieces");
                var sun=room.Find("Sun");
                Assert.AreEqual(LightShadows.Hard,sun.GetComponent<Light>().shadows);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On,
                    LampRoomBuilder.FindDeep(room,"Room_Static").GetComponent<Renderer>().shadowCastingMode);
                foreach(string pane in new[]{"Window_Glass","Door_Glass"})
                {
                    var panel=LampRoomBuilder.FindDeep(room,pane).GetComponent<Renderer>();
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off,
                        panel.shadowCastingMode);
                    Assert.Less(panel.sharedMaterial.GetFloat("_Smoothness"), .8f, "no sharp reflections of the interior fill");
                }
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
                Assert.IsFalse(room.Find("ReflectedBeam").gameObject.activeSelf);
                // 02-gameplay.md §5 step 3 (playtest 2026-12-18 "the light is very hard to see"): shaft alpha 0.40, reflected
                // beam 5-6 cm wide at alpha 0.5 fading along its length, a soft 15 cm spot, aim halo and dwell ring.
                var bounce=room.Find("ReflectedBeam/Core").GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual(.5f, bounce.GetColor("_BaseColor").a, .001f);
                Assert.That(bounce.GetFloat("_LengthFade"), Is.InRange(.3f,.8f));
                Assert.That(room.Find("ReflectedBeam/Core").localScale.x, Is.InRange(.05f,.06f));
                Assert.AreEqual(.40f, shaft.GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor").a, .001f);
                var lightSpot=room.Find("LightSpot");
                Assert.AreEqual("MyVrGame/SoftSpot", lightSpot.GetComponent<Renderer>().sharedMaterial.shader.name);
                Assert.AreEqual(.15f, lightSpot.localScale.x, .001f);
                Assert.IsNull(lightSpot.GetComponent<Collider>());
                foreach(string marker in new[]{"WickHalo","WickRing"})
                {
                    var quad=room.Find(marker);
                    Assert.IsNotNull(quad, marker);
                    Assert.IsFalse(quad.gameObject.activeSelf, marker+" shows only while aiming");
                    Assert.AreEqual("MyVrGame/SoftSpot", quad.GetComponent<Renderer>().sharedMaterial.shader.name);
                    Assert.IsNull(quad.GetComponent<Collider>());
                }
                var view=(MyVrGame.Puzzle.MirrorLightView)so.FindProperty("mirrorLight").objectReferenceValue;
                Assert.IsNotNull(view, "LampPuzzleController.mirrorLight");
                var viewSo=new UnityEditor.SerializedObject(view);
                foreach(string field in new[]{"spot","beam","halo","ring"})
                    Assert.IsNotNull(viewSo.FindProperty(field).objectReferenceValue, "MirrorLightView."+field);
                Assert.AreEqual(MyVrGame.Puzzle.GrabMode.Gimbal, mirror.GetComponent<MyVrGame.Puzzle.Grabbable>().Mode, "two-axis mount, not the wrist swivel");
                Assert.AreEqual(6, room.GetComponentsInChildren<Light>(true).Length, "the mirror task adds no realtime light (6 before 2026-12-18)");
                Assert.That(room.Find("ReflectedBeam/Core").GetComponent<Renderer>().sharedMaterial.name,Is.EqualTo("M_GalleryDawnBounce"));
                Assert.AreEqual("MyVrGame/GallerySea",room.Find("Sea").GetComponent<Renderer>().sharedMaterial.shader.name);
                Assert.IsEmpty(room.Find("GalleryFinish").GetComponentsInChildren<Collider>());
                Assert.AreEqual(10,room.Find("GalleryFinish/Forged shelf brackets").childCount);
            }
            finally {if(!wasLoaded)EditorSceneManager.CloseScene(sc,true);}
        }

        [Test]
        public void Gallery_SharesSea1GeometryAndMaterialsInTowerCoordinates()
        {
            var sea = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            var room = SceneManager.GetSceneByPath(LampRoomBuilder.ScenePath);
            bool openSea = !sea.isLoaded, openRoom = !room.isLoaded;
            try
            {
                if (openSea) sea = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
                if (openRoom) room = EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath, OpenSceneMode.Additive);
                var source = sea.GetRootGameObjects().Single(g => g.name == "World").transform;
                var present = room.GetRootGameObjects().Single(g => g.name == "Present").transform;
                var frame = present.Find("Reference coastline through glass");
                var coast = frame.Find("World");
                var sky = present.Find("Sun").GetComponent<MyVrGame.Environment.EnvironmentApplier>();
                Assert.AreSame(frame, new SerializedObject(sky).FindProperty("coastFrame").objectReferenceValue);
                var tower = source.Find("ReferenceCoast/Ivory lighthouse and keeper cottage");
                var axis = tower.TransformPoint(new Vector3(.8f,0,1.8f));
                Assert.That(Vector3.Distance(frame.TransformPoint(axis),Vector3.up*LampRoomBuilder.SeaY), Is.LessThan(.001f));
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0,-ReferenceCoastBuilder.TowerWorldYaw,0),frame.rotation),.05f);
                Assert.IsNull(coast.Find("ReferenceCoast/Ivory lighthouse and keeper cottage"));
                Assert.IsEmpty(coast.GetComponentsInChildren<Collider>(true));
                var waterClock = frame.GetComponentInChildren<WaterSurfaceApplier>();
                Assert.IsNotNull(waterClock);
                var sourceWater = waterClock.GetComponent<WaterSource>();
                Assert.AreEqual(LampRoomBuilder.SeaY,sourceWater.LevelY,.001f);
                Assert.IsNull(new SerializedObject(sourceWater).FindProperty("anchor").objectReferenceValue);
                Assert.IsNull(new SerializedObject(waterClock).FindProperty("surface").objectReferenceValue);
                var floats = coast.GetComponentsInChildren<MonoBehaviour>(true);
                Assert.IsNull(coast.Find("ReferenceCoast/ReferenceSail"));
                CollectionAssert.AreEquivalent(new[]{"ReferenceBuoy"},floats.Select(b=>b.name));
                foreach(var visual in floats)
                {
                    Assert.IsInstanceOf<ReferenceCoastFloat>(visual);
                    var copy = new SerializedObject(visual);
                    Assert.AreSame(sourceWater,copy.FindProperty("source").objectReferenceValue);
                    var original = new SerializedObject(source.Find("ReferenceCoast/"+visual.name).GetComponent<ReferenceCoastFloat>());
                    Assert.Less(Vector3.Distance(frame.TransformDirection(original.FindProperty("drift").vector3Value),
                        copy.FindProperty("drift").vector3Value),.001f);
                }
                Assert.IsEmpty(coast.GetComponentsInChildren<LODGroup>(true));

                foreach (string part in new[]{"Jetty","HomeJetty","HomeHouse","HomeAccess","Reef","SeaRocks_A",
                    "SeaRocks_B","SeaRocks_C","Fractured shelves","Sea1SandPocket","Wind-pruned pines",
                    "ReferenceCoast/Conifer headland and open arch","ReferenceCoast/Working fishing hamlet",
                    "ReferenceCoast/Three coastal horizon layers",
                    "ReferenceCoast/ReferenceBuoy","ReferenceCoast/Keeper headland","ReferenceCoast/Keeper coastal meadow"})
                    Assert.IsNotNull(coast.Find(part)?.GetComponentInChildren<MeshRenderer>(),part);
                foreach (var r in coast.GetComponentsInChildren<MeshRenderer>())
                {
                    string path = r.name;
                    for (var p=r.transform.parent; p!=coast; p=p.parent) path=p.name+"/"+path;
                    var original = source.Find(path).GetComponent<MeshRenderer>();
                    Assert.AreSame(original.GetComponent<MeshFilter>().sharedMesh,r.GetComponent<MeshFilter>().sharedMesh,path);
                    CollectionAssert.AreEqual(original.sharedMaterials,r.sharedMaterials,path);
                    Assert.That(Vector3.Distance(frame.InverseTransformPoint(r.bounds.center),original.bounds.center),
                        Is.LessThan(.01f),path);
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off,r.shadowCastingMode,path);
                    Assert.IsFalse(r.name.EndsWith("_LOD0"),path);
                }
                var water = present.Find("Sea").GetComponent<MeshRenderer>().sharedMaterial;
                var crossing = AssetDatabase.LoadAssetAtPath<Material>(Sea1ShelvesBuilder.ReferenceMaterialPath);
                foreach (string texture in new[]{"_Bathymetry","_ShowcaseSky","_RippleA"})
                {
                    Assert.IsNotNull(water.GetTexture(texture));
                    Assert.AreSame(crossing.GetTexture(texture),water.GetTexture(texture));
                }
                Assert.AreEqual(crossing.GetVector("_BathymetryRect"),water.GetVector("_BathymetryRect"));
                Assert.AreEqual(crossing.GetVector("_RippleAParams"),water.GetVector("_RippleAParams"));
            }
            finally
            {
                if(openRoom && room.isLoaded)EditorSceneManager.CloseScene(room,true);
                if(openSea && sea.isLoaded)EditorSceneManager.CloseScene(sea,true);
            }
        }
    }
}
