using System.IO;
using System.Text;
using MyVrGame.Controls;
using MyVrGame.Puzzle;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// The lamp room's decoration the player may pick up (03-content.md §3): the keeper's logbook (red herring: Grip holds,
    /// the other hand's Trigger turns pages) and the oil can (decoration only). Kept in its own file so the main builder
    /// only gets one call. The room model's own <c>Prop_Logbook</c> / <c>Prop_OilCan</c> are moved onto the repair table;
    /// the page spread is a generated placeholder texture (no text, no puzzle hints).
    /// </summary>
    public static partial class LampRoomBuilder
    {
        public const string LogbookTexturesDir = SceneBuilder.CodeRoot + "/Art/Textures/Logbook";
        public const int LogbookPageCount = 4;
        private const string PageSoundName = "SFX_PageTurn";
        private const string CanSoundName = "SFX_CanClink";

        /// <summary>Offsets on the repair table in its frame (x right, z toward the lens), m.</summary>
        private static readonly Vector3 MatchboxOnTable = new Vector3(-0.12f, 0f, 0.12f);
        private static readonly Vector3 LogbookOnTable = new Vector3(0.17f, 0f, 0.12f);
        private static readonly Vector3 OilCanOnTable = new Vector3(0.2f, 0f, -0.12f);

        private static void BuildDecor(Transform present, Transform logic, Transform roomT, Transform eye, PuzzleTuning tuning,
            InputGatewayAnchor gatewayAnchor, HapticRequestEventChannel haptics, StringBuilder log,
            out Grabbable logbookGrab, out LogbookController logbookCtl, out Grabbable oilCanGrab)
        {
            // The repair table's top surface is 0.02 m above LampRoomLayout.RepairTable (the centre of its top).
            Vector3 surface = LampRoomLayout.RepairTable + Vector3.up * 0.02f;
            AudioClip pageSound = OptionalClip(PageSoundName, log);
            AudioClip canSound = OptionalClip(CanSoundName, log);

            // --- keeper's logbook
            GameObject book = TakeRoomProp(present, roomT, "Logbook", "Prop_Logbook", out Vector3 bookSize, log);
            if (book == null)
            {
                book = new GameObject("Logbook");
                book.transform.SetParent(present, false);
                bookSize = new Vector3(0.24f, 0.022f, 0.17f);
                Prim(PrimitiveType.Cube, book.transform, "LogbookGreybox", Vector3.zero, bookSize, Lit("M_LogbookGreybox", new Color32(0x4A, 0x33, 0x22, 0xFF), 0.8f), false);
                log.AppendLine("[LampRoom] Prop_Logbook missing in the room model: greybox logbook (greybox)");
            }
            else
            {
                // The room mesh has a baked-in tilt across the table. Fit the open spread and grab box to its cover.
                var cover = book.GetComponentInChildren<MeshFilter>(true);
                Transform model = cover.transform;
                model.localRotation = Quaternion.Euler(0f, 59f, 0f) * model.localRotation;
                model.localScale *= 0.7f;
                model.localPosition = Vector3.zero;
                var bounds = new Bounds();
                foreach (Vector3 vertex in cover.sharedMesh.vertices)
                {
                    bounds.Encapsulate(book.transform.InverseTransformPoint(model.TransformPoint(vertex)));
                }
                model.localPosition = -bounds.center;
                bookSize = bounds.size;
            }
            PlaceOnTable(book.transform, surface, LogbookOnTable, bookSize.y);
            Material[] pages = LogbookPageMaterials();
            GameObject spread = Prim(PrimitiveType.Quad, book.transform, "Pages", new Vector3(0f, bookSize.y * 0.5f + 0.0015f, 0f),
                new Vector3(bookSize.x * 0.96f, bookSize.z * 0.96f, 1f), pages[0], false);
            // The reader stands at the +Z edge of the table.
            spread.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
            logbookGrab = book.AddComponent<Grabbable>();
            SetGrab(logbookGrab, GrabMode.Free, GrabButton.Grip, null, extraReach: .03f);
            FurnitureColliders.HeldBox(logbookGrab, new Bounds(Vector3.zero, bookSize));
            AudioSource paper = ChapterAssetsBuilder.Source(book.transform, "PaperSfx", pageSound, true, minDistance: 0.5f, maxDistance: 5f, volume: 0.6f);
            logbookCtl = book.AddComponent<LogbookController>();
            BuilderUtil.SetRef(logbookCtl, "logbook", logbookGrab);
            BuilderUtil.SetRef(logbookCtl, "gatewayAnchor", gatewayAnchor);
            BuilderUtil.SetRef(logbookCtl, "hapticRequested", haptics);
            BuilderUtil.SetRef(logbookCtl, "pageRenderer", spread.GetComponent<Renderer>());
            SetArray(logbookCtl, "pageMaterials", pages);
            BuilderUtil.SetRef(logbookCtl, "sfx", paper);
            if (pageSound != null)
            {
                BuilderUtil.SetRef(logbookCtl, "pageSound", pageSound);
            }
            AddDecorProp(book, logbookGrab, tuning, eye, gatewayAnchor, null, null);

            // --- oil can (decoration only)
            GameObject can = TakeRoomProp(present, roomT, "OilCan", "Prop_OilCan", out Vector3 canSize, log);
            if (can == null)
            {
                can = new GameObject("OilCan");
                can.transform.SetParent(present, false);
                canSize = new Vector3(0.09f, 0.14f, 0.09f);
                Material tin = Lit("M_OilCanTin", new Color32(0x7A, 0x6E, 0x5A, 0xFF), 0.45f, 0.6f);
                Prim(PrimitiveType.Cylinder, can.transform, "CanBody", Vector3.zero, new Vector3(canSize.x, canSize.y * 0.5f, canSize.z), tin, false);
                GameObject spout = Prim(PrimitiveType.Cylinder, can.transform, "CanSpout", new Vector3(canSize.x * 0.6f, canSize.y * 0.3f, 0f),
                    new Vector3(0.015f, 0.05f, 0.015f), tin, false);
                spout.transform.localRotation = Quaternion.Euler(0f, 0f, -55f);
                log.AppendLine("[LampRoom] Prop_OilCan missing in the room model: greybox oil can (greybox)");
            }
            PlaceOnTable(can.transform, surface, OilCanOnTable, canSize.y);
            oilCanGrab = can.AddComponent<Grabbable>();
            SetGrab(oilCanGrab, GrabMode.Free, GrabButton.Grip, null);
            FurnitureColliders.HeldBox(oilCanGrab, new Bounds(Vector3.zero, canSize));
            AudioSource clink = ChapterAssetsBuilder.Source(can.transform, "ClinkSfx", canSound, true, minDistance: 0.5f, maxDistance: 5f, volume: 0.5f);
            AddDecorProp(can, oilCanGrab, tuning, eye, gatewayAnchor, clink, canSound);
        }

        private static void AddDecorProp(GameObject go, Grabbable grab, PuzzleTuning tuning, Transform eye, InputGatewayAnchor gatewayAnchor,
            AudioSource sfx, AudioClip releaseSound)
        {
            DecorProp prop = go.AddComponent<DecorProp>();
            BuilderUtil.SetRef(prop, "grabbable", grab);
            BuilderUtil.SetRef(prop, "tuning", tuning);
            BuilderUtil.SetRef(prop, "seatEye", eye);
            BuilderUtil.SetRef(prop, "gatewayAnchor", gatewayAnchor); // reach is measured from the player's head
            if (sfx != null)
            {
                BuilderUtil.SetRef(prop, "sfx", sfx);
            }
            if (releaseSound != null)
            {
                BuilderUtil.SetRef(prop, "releaseSound", releaseSound);
            }
        }

        /// <summary>
        /// Moves a room-model node under a new root centred on its bounds (so the root is the grab point and pivot), drops
        /// its colliders and returns the root; null when the node does not exist. <paramref name="size"/> = world bounds size.
        /// </summary>
        private static GameObject TakeRoomProp(Transform present, Transform roomT, string rootName, string nodeName, out Vector3 size, StringBuilder log)
        {
            size = Vector3.zero;
            Transform node = FindDeep(roomT, nodeName);
            if (node == null)
            {
                return null;
            }
            Renderer[] renderers = node.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return null;
            }
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            var root = new GameObject(rootName);
            root.transform.SetParent(present, false);
            root.transform.position = b.center;
            node.SetParent(root.transform, true);
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
            size = b.size;
            log.AppendLine($"[LampRoom] {nodeName} moved onto the repair table, size {size.x:F2} x {size.y:F2} x {size.z:F2} m");
            return root;
        }

        /// <summary>Stand the prop on the table top at an offset in the table's frame, upright, turned like the player who looks at the table from the lens side.</summary>
        private static void PlaceOnTable(Transform root, Vector3 surface, Vector3 tableOffset, float height)
        {
            Vector3 p = surface + TableDir(new Vector3(tableOffset.x, 0f, tableOffset.z)) + Vector3.up * (height * 0.5f);
            root.SetPositionAndRotation(p, Quaternion.Euler(0f, TableYaw, 0f)); // same facing as the old seated player
        }

        private static AudioClip OptionalClip(string name, StringBuilder log)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ChapterAssetsBuilder.AudioDir + "/" + name + ".wav");
            if (clip == null)
            {
                log.AppendLine($"[LampRoom] {name}.wav not in the audio folder yet: the prop is silent until it exists (05-audio.md)");
            }
            return clip;
        }

        // ---------------------------------------------------------------- generated placeholder pages

        private static Material[] LogbookPageMaterials()
        {
            BuilderUtil.EnsureFolder(LogbookTexturesDir);
            var materials = new Material[LogbookPageCount];
            for (int i = 0; i < LogbookPageCount; i++)
            {
                string path = LogbookTexturesDir + "/LB_Page_0" + (i + 1) + ".png";
                if (!File.Exists(Path.GetFullPath(path)))
                {
                    File.WriteAllBytes(Path.GetFullPath(path), PageSpreadPng(i));
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Material m = MaterialAsset("M_LogbookPage_0" + (i + 1), "Universal Render Pipeline/Lit");
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", tex);
                m.SetFloat("_Smoothness", 0.1f);
                m.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(m);
                materials[i] = m;
            }
            return materials;
        }

        /// <summary>
        /// Two aged pages with ruled lines and wavy "handwriting" strokes (no letters, so no text and no puzzle hints).
        /// Deterministic per page index.
        /// </summary>
        private static byte[] PageSpreadPng(int index)
        {
            const int w = 512;
            const int h = 384;
            var px = new Color32[w * h];
            var rnd = new System.Random(7001 + index * 131);
            for (int i = 0; i < px.Length; i++)
            {
                int n = rnd.Next(-6, 7);
                px[i] = new Color32((byte)(214 + n), (byte)(199 + n), (byte)(162 + n), 255);
            }
            var ink = new Color32(52, 40, 34, 255);
            var rule = new Color32(172, 168, 150, 255);
            const int margin = 28;
            const int lineStep = 24;
            for (int page = 0; page < 2; page++)
            {
                int x0 = page == 0 ? margin : w / 2 + margin / 2;
                int x1 = page == 0 ? w / 2 - margin / 2 : w - margin;
                for (int line = 0; line < 14; line++)
                {
                    int y = h - margin - 10 - line * lineStep;
                    for (int x = x0; x < x1; x++)
                    {
                        px[y * w + x] = rule;
                    }
                    if (rnd.Next(100) < 12)
                    {
                        continue; // blank line
                    }
                    int end = rnd.Next(100) < 20 ? x0 + rnd.Next(40, x1 - x0) : x1 - rnd.Next(0, 12);
                    int cx = x0 + rnd.Next(0, 18);
                    while (cx < end - 12)
                    {
                        int word = rnd.Next(18, 64);
                        float phase = (float)rnd.NextDouble() * 6f;
                        float amp = 1.5f + (float)rnd.NextDouble() * 2.5f;
                        for (int s = 0; s < word && cx + s < end; s++)
                        {
                            int yy = y + 4 + Mathf.RoundToInt(Mathf.Sin(s * 0.9f + phase) * amp);
                            Plot(px, w, h, cx + s, yy, ink);
                            if (s % 7 == 3)
                            {
                                int tick = rnd.Next(3, 9);
                                for (int t = 0; t < tick; t++)
                                {
                                    Plot(px, w, h, cx + s, yy + t, ink);
                                }
                            }
                        }
                        cx += word + rnd.Next(9, 20);
                    }
                }
            }
            // Gutter shadow between the two pages.
            for (int y = 0; y < h; y++)
            {
                for (int d = -10; d <= 10; d++)
                {
                    int i = y * w + w / 2 + d;
                    float k = 1f - Mathf.Abs(d) / 11f;
                    Color32 c = px[i];
                    px[i] = new Color32((byte)(c.r * (1f - 0.35f * k)), (byte)(c.g * (1f - 0.35f * k)), (byte)(c.b * (1f - 0.35f * k)), 255);
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }

        private static void Plot(Color32[] px, int w, int h, int x, int y, Color32 c)
        {
            if (x < 0 || x >= w || y < 0 || y >= h)
            {
                return;
            }
            px[y * w + x] = c;
            if (y + 1 < h)
            {
                px[(y + 1) * w + x] = c;
            }
        }
    }
}
