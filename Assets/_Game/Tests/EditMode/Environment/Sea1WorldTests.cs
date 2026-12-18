using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Environment.Tests
{
    /// <summary>
    /// World look pass 2026-12-15 (04-art-direction.md "Chapter 1 views"): the father's stilt house at the home jetty
    /// (S6_Back) with its realtime lights off (Quest budget: no extra per-object lights in the rowing scene), and the lamp
    /// room's sea and beam (L5_Window, L1_Lamp). Checked on the built scenes, opened additively.
    /// </summary>
    public sealed class Sea1WorldTests
    {
        [Test]
        public void ShowcaseViews_RepeatedSetup_PreservesSeatAndLandingHeights()
        {
            var views = new GameObject("CaptureViews");
            try
            {
                Sea1Builder.InstallShowcaseViews(views);
                Sea1Builder.InstallShowcaseViews(views);
                Assert.AreEqual(2, views.transform.childCount);
                Transform seat = views.transform.Find("CaptureView_S32_Seated");
                Transform landing = views.transform.Find("CaptureView_S33_Island");
                Assert.That(Vector3.Distance(seat.position,
                    Sea1Builder.Start - Sea1Builder.RouteDir * .316f + Vector3.up * .9f), Is.LessThan(.001f));
                Assert.AreEqual(22.5f, seat.eulerAngles.y, .001f);
                Assert.That(Vector3.Distance(landing.position,
                    Sea1Builder.HomeJettyRoot - Sea1Builder.RouteDir * 2.49f + Vector3.up * (1.84f + 1.6f)), Is.LessThan(.001f));
            }
            finally
            {
                Object.DestroyImmediate(views);
            }
        }

        [Test]
        public void Waterline_IntersectsGeometry_AndLeavesDeepWaterUntouched()
        {
            Assert.IsTrue(WaterSurfaceBuilder.TryWaterline(
                new Vector3(-1f, -1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(1f, -1f, 2f),
                0f, out Vector2 a, out Vector2 b));
            Assert.AreEqual(Vector2.zero, a);
            Assert.AreEqual(new Vector2(1f, 1f), b);

            var map = new byte[16 * 16];
            System.Array.Fill(map, (byte)255);
            WaterSurfaceBuilder.PaintWaterline(map, 16, -4f, 8f, 1f, a, b);
            Assert.AreEqual(0, map[8 * 16 + 8], "the diagonal crosses this texel center");
            Assert.AreEqual(255, map[0], "no effect out over deep water");
            Assert.IsFalse(WaterSurfaceBuilder.TryWaterline(Vector3.up, Vector3.up + Vector3.right,
                Vector3.up + Vector3.forward, 0f, out _, out _));
        }

        [Test]
        public void Sea1Water_UsesMetricSeabedAndBakedShowcaseReflections()
        {
            Scene scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Assert.IsNull(Find(scene, "MoonlitMooringMarkers"), "night-only landing lights cannot leak into dawn");
                GameObject surface = Find(scene, "Surface");
                Assert.IsNotNull(surface);
                Material material = surface.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual(Sea1ShelvesBuilder.ReferenceMaterialPath, AssetDatabase.GetAssetPath(material));
                Assert.AreEqual(0f,material.GetFloat("_CoastalMoon"));
                Assert.IsFalse(material.HasProperty("_ReferenceColor"),"no reference-only water grading");
                Assert.IsFalse(material.HasProperty("_ReferenceKelp"),"no decorative kelp layer");
                var dawn=AssetDatabase.LoadAssetAtPath<Material>(CoastalDawnBuilder.WaterMaterial);
                Assert.IsNotNull(dawn);
                Assert.AreSame(dawn.shader,material.shader);
                Assert.IsTrue(material.IsKeywordEnabled("_COAST_GOLD_OPTICS"));
                Assert.IsFalse(material.IsKeywordEnabled("_COAST_CLASSIC_AMBIENT"));
                Assert.IsFalse(material.IsKeywordEnabled("_COAST_OPTICS_QA"));
                Assert.IsTrue(material.IsKeywordEnabled("_COAST_TRANSMISSION"));
                Vector4 optics = material.GetVector("_ShowcaseReflect");
                Assert.AreEqual(1f, optics.x, "preserve face-on dielectric response");
                Assert.That(optics.y, Is.InRange(.45f, .65f), "keep a restrained sun path");
                Assert.AreEqual(1f, optics.z, "shore foam");
                Assert.AreEqual(1f, optics.w, "shallow caustics");
                Assert.AreEqual(1f,material.GetFloat("_TransmissionLift"),"the verified modest transmitted-water lift stays active");
                var dawnSun=System.Array.Find(scene.GetRootGameObjects(),g=>g.name=="Sun");
                Assert.IsNotNull(dawnSun);
                var coastal=dawnSun.GetComponent<MyVrGame.Environment.EnvironmentApplier>().Preset.Values;
                Assert.That(coastal.SunAzimuth,Is.EqualTo(22.5f).Within(.001f));
                Assert.That(coastal.SunElevation,Is.EqualTo(12.5f).Within(.001f));
                Assert.That(coastal.AmbientGround.grayscale,Is.GreaterThan(.39f));
                Assert.IsNull(material.GetTexture("_GiltSeaAmbient"),"production water must not sample a sky image");
                Assert.IsNull(material.GetTexture("_ClassicDawnEnv"));
                foreach(string id in new[]{"_RippleA","_RippleB","_BedGrain"})
                    Assert.AreSame(dawn.GetTexture(id),material.GetTexture(id),id+" should retain original optical inputs");
                foreach(string id in new[]{"_RippleAParams","_RippleBParams"})
                    Assert.AreEqual(dawn.GetVector(id),material.GetVector(id),id+" should retain original frequencies and normal amplitudes");
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(Sea1ShelvesBuilder.MaterialPath),"archive the day optics");
                Assert.AreEqual(Sea1ShelvesBuilder.WaterShader, material.shader.name);
                Assert.AreEqual(2490, material.renderQueue, "preserve the boat depth-mask pass before the ocean");
                var bathy = material.GetTexture("_Bathymetry") as Texture2D;
                Assert.IsNotNull(bathy);
                Assert.AreEqual(Sea1ShelvesBuilder.ReferenceAtlasPath, AssetDatabase.GetAssetPath(bathy));
                Vector3 home = Sea1ShelvesBuilder.HomeProbe;
                Color near = bathy.GetPixelBilinear((home.x - Sea1ShelvesBuilder.Min) / Sea1ShelvesBuilder.Extent,
                    (home.z - Sea1ShelvesBuilder.Min) / Sea1ShelvesBuilder.Extent);
                Color blueWater = bathy.GetPixelBilinear(.975f, .055f);
                Assert.That(near.r * near.r * Sea1ShelvesBuilder.MaxDepth, Is.InRange(.07f, 8f),
                    "the near bay has visible depth, not the uniform 30 metre open-sea constant");
                Assert.That(blueWater.r * blueWater.r * Sea1ShelvesBuilder.MaxDepth, Is.GreaterThan(22f));
                // Sea1 Showcase (decision log 2026-12-16, 04-art-direction.md "Sea"): baked, sunless reflections
                // replace the earlier no-reflection rule. No realtime probe, SSR or planar camera.
                Assert.IsTrue(material.IsKeywordEnabled(Sea1ShelvesBuilder.ShowcaseKeyword));
                Assert.AreEqual(Sea1ShelvesBuilder.ShowcaseSkyPath,AssetDatabase.GetAssetPath(material.GetTexture("_ShowcaseSky")));
                Assert.AreEqual(Sea1ShelvesBuilder.ShowcaseHomePath,AssetDatabase.GetAssetPath(material.GetTexture("_HomeEnv")));
                Assert.AreEqual(Sea1ShelvesBuilder.ShowcaseKeeperPath,AssetDatabase.GetAssetPath(material.GetTexture("_KeeperEnv")));
                foreach(string id in new[]{"_ShowcaseSky","_HomeEnv","_KeeperEnv"})
                    Assert.That(material.GetTexture(id).width,Is.LessThanOrEqualTo(Sea1ShelvesBuilder.ShowcaseHarbourSize),id+" stays a small baked cube");
                var applier = Sea1Builder.InScene<MyVrGame.Water.WaterSurfaceApplier>(scene);
                var waterSource = applier.GetComponent<MyVrGame.Water.WaterSource>();
                Assert.IsFalse(waterSource.HasCurrent);
                Assert.IsNotNull(waterSource.GetComponent<MyVrGame.Water.Sea1SwellDriver>());
                GameObject sand = Find(scene, "Sea1SandPocket");
                Assert.IsNotNull(sand, "the sandy cove has actual physical elevation geometry");
                Bounds land = sand.GetComponent<MeshRenderer>().bounds;
                Assert.That(land.max.y, Is.GreaterThan(.2f));
                Assert.That(land.min.y, Is.LessThan(-.5f));
                Assert.IsNotNull(sand.GetComponent<MeshCollider>(), "the exposed sand bank must stop the hull");
                var film = material.GetTexture("_SandFilm") as Texture2D;
                Assert.IsNotNull(film, "wet grade cannot share grain/class data");
                Assert.AreEqual(Sea1ShelvesBuilder.SandFilmPath,AssetDatabase.GetAssetPath(film));
                Assert.AreEqual(128,film.width);
                Vector4 filmRect=material.GetVector("_SandFilmRect");
                int exposedGrades = 0, submergedGrades = 0;
                foreach (Vector3 vertex in sand.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 world = sand.transform.TransformPoint(vertex);
                    float expected = waterSource.LevelY - world.y;
                    Color grade = film.GetPixelBilinear((world.x-filmRect.x)*filmRect.z,(world.z-filmRect.y)*filmRect.z);
                    float signedBed = grade.r * filmRect.w / Mathf.Max(.012f,grade.g) - Sea1ShelvesBuilder.FilmDepthOffset;
                    if (grade.g < .22f || Mathf.Abs(expected-signedBed) > .10f)
                    {
                        continue;
                    }
                    if (expected < -.07f && signedBed < 0f) exposedGrades++;
                    if (expected > .07f && signedBed > 0f) submergedGrades++;
                }
                Assert.Greater(exposedGrades, 20, "static water depth must not erase the signed grade on dry sand");
                Assert.Greater(submergedGrades, 20, "the same contour must continue underwater");
                GameObject coast = Find(scene, "CoastDressing");
                Assert.IsNotNull(coast);
                Assert.AreEqual(5,coast.GetComponentsInChildren<LODGroup>(true).Length,
                    "retain the authored original modules as an archive");
                Assert.AreEqual(1,coast.GetComponentsInChildren<LODGroup>().Length,
                    "only the original home stays visually active after replacing the keeper island");
                var reference=Find(scene,"ReferenceCoast");
                Assert.IsNotNull(reference);
                var cottage = reference.transform.Find("Keeper headland/Sea1 joinery");
                Assert.IsNotNull(cottage);
                Assert.IsNotNull(cottage.GetComponent<LODGroup>());
                Assert.AreEqual(7,reference.GetComponentsInChildren<LODGroup>().Length,
                    "four terrain/architecture groups, two independent canopies and one cottage trim group");
                foreach (string name in new[]{"Arch coastal meadow","Keeper coastal meadow"})
                {
                    Transform planted = reference.transform.Find(name);
                    Assert.IsNotNull(planted, name);
                    Assert.IsNull(planted.GetComponent<LODGroup>(), "fit each sod tier to the matching terrain tier");
                    Assert.IsEmpty(planted.GetComponentsInChildren<Collider>(true),
                        "new groundcover is a visible model, not a route blocker");
                }
                Assert.IsFalse(material.IsKeywordEnabled("_WATER_REFL_STRETCH"), "Sea1 has a separate horizon-safe lobe");
                Assert.IsNotNull(Find(scene, "KeeperHomeIsland"));
                Assert.IsFalse(coast.transform.Find("KeeperSeawardShelf").gameObject.activeSelf);
                Assert.IsFalse(coast.transform.Find("KeeperTerrace").gameObject.activeSelf);
                var shores = coast.GetComponentsInChildren<Collider>();
                Assert.AreEqual(1, shores.Length, "only the solid home island blocks the boat");
                Assert.AreEqual("KeeperHomeIsland_LOD1", shores[0].name);
                Assert.That(coast.transform.Find("KeeperSplitStack").transform.position,
                    Is.EqualTo(Sea1Builder.Start + Sea1Builder.RouteDir * 70f + Sea1Builder.RouteLeft * 37f));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void PelagicBathymetry_EncodesMetresAndKeepsTheCoastLocal()
        {
            foreach (float d in new[] { .10f, .4f, 1.2f, 2.5f, 6f, 14f, 24f })
            {
                Assert.That(Sea1ShelvesBuilder.DecodeDepth(Sea1ShelvesBuilder.EncodeDepth(d)), Is.EqualTo(d).Within(0.20f));
            }
            var distances = new float[49];
            System.Array.Fill(distances, 30f);
            distances[24] = 0f;
            Sea1ShelvesBuilder.PropagateShore(distances, 7, 0.25f);
            Assert.That(distances[22], Is.EqualTo(.50f).Within(.001f));
            Assert.That(distances[16], Is.EqualTo(.25f * Mathf.Sqrt(2f)).Within(.001f));
            Assert.That(Sea1ShelvesBuilder.Depth(Vector2.zero, 30f, 26f, .50f, .5f), Is.EqualTo(26f));
            Assert.That(Sea1ShelvesBuilder.Depth(Vector2.zero, 8f, .34f, .5f, .5f), Is.EqualTo(.34f).Within(.001f),
                "a real submerged rock face must win over procedural seabed continuation");
        }

        [Test]
        public void HomeHouse_StandsBehindTheStart_LightsOff()
        {
            Scene scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject house = Find(scene, "HomeHouse");
                Assert.IsNotNull(house, "the father's house is in Sea1");
                Assert.That(house.transform.position, Is.EqualTo(Sea1Builder.HousePosition));
                Assert.That(house.transform.position.y, Is.EqualTo(1.20f).Within(0.001f));
                Renderer isle = Find(scene, "KeeperHomeIsland_LOD0").GetComponent<Renderer>();
                Assert.AreEqual(WaterSurfaceBuilder.MaterialsDir+"/M_Sea1WetStone.mat", AssetDatabase.GetAssetPath(isle.sharedMaterial));
                Assert.AreEqual(0f,isle.sharedMaterial.GetFloat("_CoastalMoon"));
                var dayStone=AssetDatabase.LoadAssetAtPath<Material>(Quest3ArtBuilder.Sea1SlatePath);
                Assert.AreSame(dayStone.GetTexture("_BaseMap"),isle.sharedMaterial.GetTexture("_BaseMap"),"do not remove the stone surface detail");
                Assert.AreEqual("MyVrGame/Sea1Slate", isle.sharedMaterial.shader.name);
                Assert.That(isle.bounds.max.y, Is.GreaterThan(12f), "the house stands against a true rising island");
                Assert.That(isle.bounds.min.y, Is.LessThan(-0.5f), "the island shore reaches beneath the waterline");
                GameObject access = Find(scene, "HomeAccess");
                Assert.That(Vector3.Distance(access.transform.position, Sea1Builder.HomeJettyRoot), Is.LessThan(0.001f));
                Assert.AreEqual(8, access.GetComponentsInChildren<BoxCollider>().Length);
                for (int i = 0; i < Sea1Builder.QuayRisers; i++)
                {
                    BoxCollider tread = access.transform.Find("Tread_" + (i + 1)).GetComponent<BoxCollider>();
                    Assert.That(tread.bounds.max.y, Is.EqualTo(0.56f + (i + 1) * Sea1Builder.QuayRise / Sea1Builder.QuayRisers).Within(0.001f));
                }
                Vector3 doorwayFoot = house.transform.TransformPoint(Sea1Builder.HouseStairFoot);
                Assert.That(Vector3.Distance(doorwayFoot - Vector3.up * Sea1Builder.HouseIslandRise,
                    Sea1Builder.HomeJettyRoot - Sea1Builder.RouteDir * Sea1Builder.HouseSetback), Is.LessThan(0.001f));
                Assert.That(access.GetComponent<BoxCollider>().bounds.max.y, Is.EqualTo(1.84f).Within(0.001f));
                Assert.AreEqual("Assets/_Game/Prefabs/Art/WoodHouse.prefab",
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(house), "HomeHouse is the Intro's WoodHouse");
                Assert.IsTrue(System.Array.Exists(house.GetComponentsInChildren<Renderer>(true), r =>
                    System.Array.Exists(r.sharedMaterials, m => m != null && (m.name == "M_Sea1HomeSiding" ||
                        m.name == Sea1ModelFinishBuilder.Prefix + "M_Sea1HomeSiding"))), // calmer grain copy (Sea1ModelFinishBuilder)
                    "the local facade finish must not depend on a second light or change the Intro source material");
                Light[] lights = house.GetComponentsInChildren<Light>(true);
                Assert.GreaterOrEqual(lights.Length, 2, "the prefab's desk lamp and lantern");
                foreach (Light l in lights)
                {
                    Assert.IsFalse(l.enabled, l.name + " is off in Sea1");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Bug 2026-12-15 (art + code review): the lamp room's sea used M_Water_Opaque, but Water.shader puts its vertices at
        // the global _WaterLevel (Sea1's 0 m), not at the plane's height: the sea z-fought the lamp-room floor and hid the
        // ship. The sea plane must stay at SeaY and use a shader that honours its transform.
        [Test]
        public void LampRoomSea_IsAPlaneBelowTheGallery_NotTheWaterShader()
        {
            Scene scene = EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject sea = Find(scene, "Sea");
                Assert.IsNotNull(sea, "LampRoom sea plane");
                Assert.AreEqual(LampRoomBuilder.SeaY, sea.transform.position.y, 0.01f);
                Material m = sea.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(m);
                Assert.AreEqual("MyVrGame/GallerySea", m.shader.name,
                    "The gallery uses its own rippled look, never a Z override from the gameplay water shader.");
                Assert.That(sea.GetComponent<MeshRenderer>().bounds.max.y,
                    Is.EqualTo(LampRoomBuilder.SeaY).Within(.01f), "The far visual plane remains below the fixed gallery.");
                Assert.AreEqual(1, m.passCount, "The exterior water must use one display pass.");
                Assert.Less(m.renderQueue,(int)UnityEngine.Rendering.RenderQueue.Transparent);
                Assert.IsNull(sea.GetComponent<Collider>(), "Exterior appearance does not add a new collision surface.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void MemoryStill_UsesFullEquirectangularArtwork()
        {
            var still = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Video360/Still_Memory.png");
            Assert.IsNotNull(still);
            Assert.AreEqual(3840, still.width);
            Assert.AreEqual(still.width / 2, still.height);
        }

        [Test]
        public void LampRoomRays_UseSoftShell_AndPuzzleCardsLeaveTheWorkAreaClear()
        {
            Scene scene = EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject sun = Find(scene, "SunShaft");
                GameObject reflected = Find(scene, "ReflectedBeam");
                foreach (GameObject ray in new[] { sun, reflected.transform.Find("Core").gameObject })
                {
                    Assert.AreEqual("MyVrGame/SoftRay", ray.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
                    Assert.AreEqual(56, ray.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3);
                    Assert.IsNull(ray.GetComponent<Collider>());
                }
                var card = AssetDatabase.LoadAssetAtPath<MyVrGame.UI.GuideCardDefinition>("Assets/_Game/Data/UI/GuideCards/G05.asset");
                Assert.IsNotNull(card, "mirror instruction is still present");
                Assert.That(card.TimeoutSeconds, Is.InRange(2f, 4f), "clear the beam while aiming");
                Assert.LessOrEqual(card.YawOffsetDegrees, -15f);
                Assert.Less(card.DegreesBelowEye, 0f, "guide hangs above the interaction area");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // World look pass 2026-12-15 (art-reviewer: the lamp beam was one hard-edged additive polygon): nested shells with
        // a length fade texture, still one renderer; only two shells (additive overdraw on the tile GPU).
        [Test]
        public void LampBeam_IsSoftNestedShells_FadingAlongItsLength()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(LampRoomBuilder.MaterialsDir + "/BeamCone.asset");
            Assert.IsNotNull(mesh, "LampRoom not built (run the scene builder)");
            Assert.AreEqual(LampRoomBuilder.BeamShells.Length * 32 * 2, mesh.vertexCount, "shells x 32 sides x 2 rings");
            Assert.LessOrEqual(LampRoomBuilder.BeamShells.Length, 2, "overdraw");
            Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LampRoomBuilder.MaterialsDir + "/M_BeamCone.mat");
            Assert.IsNotNull(mat);
            Assert.IsNotNull(mat.GetTexture("_BaseMap"), "length fade");
            Assert.LessOrEqual(mat.GetColor("_BaseColor").a, 0.08f, "each shell faint; the core adds up");
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t.gameObject;
                    }
                }
            }
            return null;
        }
    }
}
