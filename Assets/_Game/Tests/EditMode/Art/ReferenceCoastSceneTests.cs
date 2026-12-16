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
        public void TheScenicCoastKeepsTheOriginalBoatAndPlayableLane_AndHintsHaveNoVisibleRadio()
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
                        if(!m.name.StartsWith("M_GiltMatteDock_"))continue;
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
                var mountedRadio=vis.Find("Radio_Mount");
                Assert.IsNotNull(mountedRadio,"do not remove the legacy radio from the shared model");
                Assert.IsFalse(mountedRadio.gameObject.activeInHierarchy);
                foreach(var part in mountedRadio.GetComponentsInChildren<Renderer>(true))
                    Assert.IsFalse(part.enabled||part.gameObject.activeInHierarchy,"no visible radio, screen or outline");
                foreach(var part in mountedRadio.GetComponentsInChildren<Collider>(true))
                    Assert.IsFalse(part.enabled||part.gameObject.activeInHierarchy,"no invisible radio blocker");
                var hint=boat.transform.Find("Sea1 Hint Audio").GetComponent<RadioSpeaker>();
                Assert.IsTrue(hint.isActiveAndEnabled);
                Assert.IsNotNull(hint.Source);
                Assert.That(hint.Source.spatialBlend,Is.EqualTo(1f));
                Assert.IsEmpty(hint.GetComponentsInChildren<Renderer>(true));
                Assert.IsEmpty(hint.GetComponentsInChildren<Collider>(true));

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
                            string historic="Art/textures/RowBoatEdit1/original/"+Path.GetFileName(path);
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
                Assert.IsTrue(water.sharedMaterial.IsKeywordEnabled("_COAST_TRANSMISSION"),"no image reflections in the Sea1 production water");
                var link=coast.Find("Keeper catwalk joining the existing jetty");
                Assert.IsNotNull(link);
                Assert.IsEmpty(link.GetComponentsInChildren<Collider>(true));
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
                    Assert.IsEmpty(accent.GetComponentsInChildren<Collider>(true));
                }
            }
            finally{if(!already)EditorSceneManager.CloseScene(sc,true);}
        }
    }
}
