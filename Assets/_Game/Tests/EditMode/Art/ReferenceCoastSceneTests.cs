using System.IO;
using System.Linq;
using MyVrGame.Boat;
using MyVrGame.EditorTools.Builders;
using MyVrGame.Story;
using MyVrGame.Water;
using MyVrGame.Radio;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Tests.Art
{
    public sealed class ReferenceCoastSceneTests
    {
        [Test]
        public void RadioSpeaker_IsOnTheRigAndFallsBackAfterLeavingTheRoom()
        {
            string path = SceneBuilder.ScenesDir + "/" + SceneBuilder.PersistentScene + ".unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool loaded = scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var anchor = ScriptableObject.CreateInstance<RadioSpeakerAnchor>();
            var table = new GameObject("Desk speaker");
            try
            {
                var carried = Sea1Builder.InScene<RadioSpeaker>(scene);
                var rig = Sea1Builder.InScene<RigFollower>(scene);
                Assert.AreSame(rig.transform, carried.transform.parent);
                var wiring = new SerializedObject(carried);
                var head = (Transform)wiring.FindProperty("head").objectReferenceValue;
                Assert.AreEqual("CenterEyeAnchor", head.name);
                Assert.IsTrue(head.IsChildOf(rig.transform));
                Assert.AreSame(new SerializedObject(Sea1Builder.InScene<FatherRadio>(scene))
                    .FindProperty("speakerAnchor").objectReferenceValue, wiring.FindProperty("anchor").objectReferenceValue);
                Assert.IsEmpty(carried.GetComponentsInChildren<Renderer>(true));
                Assert.AreEqual(1f, carried.Source.spatialBlend);
                Assert.AreEqual(AudioMixBuilder.Voice, carried.Source.outputAudioMixerGroup.name);
                var desk = table.AddComponent<RadioSpeaker>();
                anchor.Set(desk);
                anchor.Set(carried);
                Assert.AreSame(desk, anchor.Speaker);
                anchor.Clear(desk);
                Assert.AreSame(carried, anchor.Speaker);
                anchor.Clear(carried);
                Assert.IsNull(anchor.Speaker);
            }
            finally
            {
                Object.DestroyImmediate(table);
                Object.DestroyImmediate(anchor);
                if (!loaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BellBuoy_EachVisibleTierHasAnOutwardFacingDrumAboveWater()
        {
            var scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool loaded = scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var buoy = scene.GetRootGameObjects().Single(g => g.name == "World")
                    .transform.Find("ReferenceCoast/ReferenceBuoy");
                var height = new SerializedObject(buoy.GetComponent<ReferenceCoastFloat>()).FindProperty("height").floatValue;
                var group = buoy.GetComponent<LODGroup>();
                if (group != null) Assert.Greater(group.lodCount, 0);
                if (group == null) Check(buoy.GetComponentsInChildren<Renderer>(true));
                else foreach (var tier in group.GetLODs()) Check(tier.renderers);

                void Check(Renderer[] tier)
                {
                    int sides = 0;
                    foreach (var r in tier)
                    {
                        if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                        Assert.AreEqual("M_RefCoastMarineIron", r.sharedMaterial.name, "floating buoy uses iron");
                        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        var vertices = mesh.vertices;
                        var indices = mesh.triangles;
                        var toBuoy = buoy.worldToLocalMatrix * r.localToWorldMatrix;
                        for (int i = 0; i < indices.Length; i += 3)
                        {
                            var a = toBuoy.MultiplyPoint3x4(vertices[indices[i]]);
                            var b = toBuoy.MultiplyPoint3x4(vertices[indices[i + 1]]);
                            var c = toBuoy.MultiplyPoint3x4(vertices[indices[i + 2]]);
                            var centre = (a + b + c) / 3f;
                            var radial = new Vector3(centre.x, 0f, centre.z);
                            if (radial.magnitude < .55f || centre.y > .34f || centre.y + height < .15f) continue;
                            var normal = Vector3.Cross(b - a, c - a).normalized;
                            if (Mathf.Abs(normal.y) > .5f) continue;
                            Assert.Greater(Vector3.Dot(normal, radial), 0f, "outside of the drum was backface culled");
                            sides++;
                        }
                    }
                    Assert.GreaterOrEqual(sides, 12, "need an enabled base with at least 15 cm of freeboard");
                }
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void TheScenicCoastKeepsTheOriginalBoatAndPlayableLane_NoRadioOnDeck()
        {
            Scene sc=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool already=sc.isLoaded;
            if(!already)sc=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Additive);
            try
            {
                var director=Sea1Builder.InScene<SeaJourneyDirector>(sc);
                var so=new SerializedObject(director);
                var jetty=(Transform)so.FindProperty("jetty").objectReferenceValue;
                Assert.AreEqual(Sea1Builder.JettyTip,jetty.position);
                var world=jetty.parent;
                var coast=world.Find("ReferenceCoast");
                Assert.IsNotNull(coast);
                Assert.IsTrue(jetty.Find("Bell").GetComponent<AudioSource>().enabled);
                int dockWood=0;
                foreach(var r in jetty.GetComponentsInChildren<MeshRenderer>(true))
                    foreach(var m in r.sharedMaterials)
                    {
                        if(m==null)continue;
                        Assert.IsFalse(m.name.StartsWith("M_GiltWood_Dock_"),"no additional grain projection on the playable dock");
                        // Sea1ModelFinishBuilder swaps in a calmer-grain copy of the same plank atlas (same UVs, matte).
                        if(!m.name.StartsWith("M_GiltMatteDock_") && !m.name.StartsWith(Sea1ModelFinishBuilder.Prefix+"M_GiltMatteDock_"))continue;
                        Assert.IsNotNull(m.GetTexture("_BaseMap"),"retain authored plank atlas");
                        Assert.LessOrEqual(m.GetFloat("_Smoothness"),.60f);
                        dockWood++;
                    }
                Assert.Greater(dockWood,0);
                var boat=Sea1Builder.InScene<BoatBody>(sc);
                Assert.AreEqual(Sea1Builder.Start,boat.transform.position);
                var seat=Sea1Builder.InScene<BoatSeat>(sc);
                Assert.AreEqual(.900f,seat.RestEyeY,.0001f,"the first RB2 rest eye height remains driven by the tracked rig");
                Assert.That(Vector3.Distance(seat.SeatLocalOffset,new Vector3(0f,.331f,-.316f)),Is.LessThan(.0001f));
                var vis=boat.transform.Find("Visual");
                Assert.IsNull(vis.Find("Reference bow trim"),"old boat must have no painted rail, rope or iron trim addition");
                Assert.IsNull(vis.Find("Radio_Mount"));
                Assert.IsEmpty(boat.GetComponentsInChildren<RadioSpeaker>(true));
                Assert.IsFalse(boat.GetComponentsInChildren<Renderer>(true).Any(r =>
                    r.name.Contains("Radio") || r.name == "Cabinet" || r.name == "TuningScale"));

                var hull=LampRoomBuilder.FindDeep(vis,"RB2_Boat");
                var stockPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(ArtImportBuilder.RowboatVisualPrefab);
                var stockHull=LampRoomBuilder.FindDeep(stockPrefab.transform,"RB2_Boat");
                var stockRenderers=stockHull.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
                int restored=0;
                var compared=new System.Collections.Generic.HashSet<string>();
                foreach(var r in hull.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var original=stockRenderers[r.name];
                    Assert.AreSame(original.GetComponent<MeshFilter>().sharedMesh,r.GetComponent<MeshFilter>().sharedMesh,
                        "the original hull geometry/LOD remains");
                    var slots=r.sharedMaterials;
                    for(int slot=0;slot<slots.Length;slot++)
                    {
                        var before=original.sharedMaterials[slot];
                        if(before==null || !before.name.StartsWith("RB2_"))continue;
                        var m=slots[slot];
                        Assert.AreEqual("M_Sea1First_"+before.name,m.name);
                        Assert.AreSame(before.shader,m.shader);
                        foreach(string property in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})
                        {
                            if(!before.HasProperty(property) || before.GetTexture(property)==null)continue;
                            var map=m.GetTexture(property);
                            Assert.IsNotNull(map);
                            string path=AssetDatabase.GetAssetPath(map);
                            string name = Path.GetFileName(path);
                            bool timber = name == "RB2_Wood_Albedo.png" || name == "RB2_WoodIn_Albedo.png";
                            string historic = (timber ? "Art/textures/Sea1Finish/" : "Art/textures/RowBoatEdit1/original/") + name;
                            if (timber)
                            {
                                Assert.IsTrue(File.Exists(historic));
                                Assert.AreEqual(before.GetTexture(property).width, map.width);
                                Assert.AreEqual(before.GetTexture(property).height, map.height);
                            }
                            if(compared.Add(path) && File.Exists(historic))
                                Assert.IsTrue(File.ReadAllBytes(historic).SequenceEqual(File.ReadAllBytes(path)),historic);
                        }
                        restored++;
                    }
                }
                Assert.GreaterOrEqual(restored,6,"historic wood/wood-in on all three hull LODs");

                foreach(string name in new[]{"Working fishing hamlet","Conifer headland and open arch","Keeper headland","Ivory lighthouse and keeper cottage"})
                {
                    var landmark=coast.Find(name);
                    Assert.IsNotNull(landmark);
                    Assert.That(landmark.GetComponent<LODGroup>().GetLODs().Length,Is.EqualTo(2));
                    foreach(var collider in landmark.GetComponentsInChildren<MeshCollider>(true))
                    {
                        foreach(var v in collider.sharedMesh.vertices)
                        {
                            var p=collider.transform.TransformPoint(v)-Sea1Builder.Start;
                            float along=Vector3.Dot(p,Sea1Builder.RouteDir);
                            float side=Vector3.Dot(p,Sea1Builder.RouteLeft);
                            if(along>4f && along<94f && p.y>.01f)
                                Assert.Greater(Mathf.Abs(side),2.5f,$"{name} crosses the clear canal yaw");
                        }
                    }
                }
                foreach(var pair in new[]{("Arch coastal meadow","Conifer headland and open arch"),("Keeper coastal meadow","Keeper headland")})
                {
                    var cover=coast.Find(pair.Item1);
                    Assert.IsNotNull(cover,pair.Item1);
                    Assert.IsEmpty(cover.GetComponentsInChildren<Collider>(true),"visual turf cannot block the route");
                    var land=coast.Find(pair.Item2);
                    var lods=land.GetComponent<LODGroup>().GetLODs();
                    int turfTriangles=0;
                    Assert.That(lods.Length,Is.EqualTo(2));
                    Assert.IsNull(cover.GetComponent<LODGroup>(),"turf cannot switch independently from its rock LOD");
                    for(int tier=0;tier<lods.Length;tier++)
                    {
                        var turf=lods[tier].renderers.Where(r=>r.transform.IsChildOf(cover)).ToArray();
                        Assert.That(turf.Length,Is.EqualTo(2));
                        Assert.IsTrue(turf.Any(r=>r.name.Contains("CoastalTurf") && r.sharedMaterial.IsKeywordEnabled("_COAST_TURF")));
                        Assert.IsTrue(turf.Any(r=>r.name.Contains("TurfFringe") && r.sharedMaterial.IsKeywordEnabled("_COAST_FRINGE")));
                        Assert.IsTrue(turf.All(r=>r.name.EndsWith("_LOD"+tier)));
                        int count=turf.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
                        if(tier==0){turfTriangles=count; Assert.That(count,Is.InRange(16000,46500));}
                        else Assert.That(count,Is.LessThan(turfTriangles));
                    }
                    var canopy=land.Find("Coastal canopy LOD").GetComponent<LODGroup>().GetLODs();
                    Assert.That(canopy.Length,Is.EqualTo(2));
                    Assert.That(canopy[0].screenRelativeTransitionHeight,Is.GreaterThan(lods[0].screenRelativeTransitionHeight));
                }
                var water=Sea1Builder.InScene<WaterSurfaceApplier>(sc).GetComponentInChildren<MeshRenderer>();
                Assert.IsTrue(water.sharedMaterial.IsKeywordEnabled("_COAST_TRANSMISSION"),"transmitted water column stays the base");
                Assert.IsTrue(water.sharedMaterial.IsKeywordEnabled(Sea1ShelvesBuilder.ShowcaseKeyword),"baked showcase reflections over it");
                var link=coast.Find("Keeper catwalk joining the existing jetty");
                Assert.IsNotNull(link);
                var shore = coast.parent;
                foreach (string name in new[] { link.name, "HamletTimber_LOD1", "HamletSkiffs_LOD1", "KeeperHomeIsland_LOD1",
                    "KeeperQuaySteps_LOD1", "Ch1RefArch_ArchScree_LOD0", "IslandApron_LOD0", "Sea1SandPocket",
                    "HomeJettyStructural_LOD0", "JettyStructural_LOD0", "JettyDressing_Float_LOD0", "HomeDressing_Float_LOD0" })
                {
                    var surface = shore.GetComponentsInChildren<MeshCollider>().Single(c => c.name == name);
                    Assert.AreSame(surface.GetComponent<MeshFilter>().sharedMesh, surface.sharedMesh, name);
                    Assert.IsTrue(surface.enabled && !surface.isTrigger, name);
                    Assert.Zero(surface.excludeLayers.value & LayerMask.GetMask("Boat"), name);
                    Assert.IsFalse(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer("Boat"), surface.gameObject.layer), name);
                }
                foreach (string name in new[] { "Jetty", "HomeJetty" })
                {
                    var deck = shore.Find(name).GetComponent<BoxCollider>();
                    Assert.Less(deck.bounds.min.y, 0f);
                    Assert.AreEqual(.56f, deck.bounds.max.y, .001f);
                }
                var sides = link.GetComponentsInChildren<BoxCollider>();
                Assert.AreEqual(3, sides.Length, "Keep all three boardwalk spans closed at the waterline.");
                foreach (var side in sides)
                {
                    Assert.AreEqual(~LayerMask.GetMask("Boat", "Oar"), side.excludeLayers.value);
                    Assert.IsTrue(side.enabled && !side.isTrigger);
                    Assert.AreEqual(1.38f, side.size.x, .001f, "Match the board width without blocking open water.");
                    Assert.Less(side.bounds.min.y, -.4f);
                    Assert.Greater(side.bounds.max.y, .4f);
                }
                Vector3 sill=link.Find("Scenic stair sill").position;
                var rock=coast.Find("Keeper headland").GetComponentInChildren<MeshCollider>();
                Assert.IsTrue(rock.Raycast(new Ray(sill + rock.transform.right * .02f
                    + (coast.Find("Keeper headland").forward * .14f) + Vector3.up,Vector3.down),out RaycastHit tread,2f),
                    "Scenic dock lead must join the real stone sill, not disappear behind the rocky toe");
                Assert.That(tread.point.y-sill.y,Is.InRange(-.06f,.46f));
                foreach(string name in new[]{"ReferenceBuoy","ReferenceSail"})
                {
                    var accent=coast.Find(name);
                    Assert.IsNotNull(accent.GetComponent<ReferenceCoastFloat>());
                    Assert.IsFalse(accent.GetComponent<CapsuleCollider>().isTrigger);
                    Assert.IsTrue(accent.GetComponent<Rigidbody>().isKinematic);
                }
            }
            finally{if(!already)EditorSceneManager.CloseScene(sc,true);}
        }
    }
}
