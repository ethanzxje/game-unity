using System;
using System.Text;
using MyVrGame.Puzzle;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Hand surfaces: the colliders the drawn hands stop at (02-gameplay.md controls "Hand visual vs. world", decision
    /// log 2026-12-12; runtime: <see cref="MyVrGame.Controls.HandVisualClamp"/>). They live on their own layer
    /// <see cref="HandSurfaceLayer"/>, which collides with nothing in the layer matrix: the walking body, the boat and
    /// rigidbodies pass as before, only the hands' sphere casts see them. Each surface is a child named
    /// <see cref="ChildName"/> under the object it covers, so it moves and hides with it.
    /// The rooms' furniture is merged into one static mesh each (LampRoom Room_Static: shelf, display table, lamp pedestal, sills,
    /// walls; WoodHouse WH_House_LOD0: desk, shelves, stove, beds), so the surface is that visible mesh itself rather
    /// than hand-measured boxes; single props get a box. Loose props use triggers seen only by other prop sweeps.
    /// </summary>
    public static class FurnitureColliders
    {
        public const string HandSurfaceLayer = "HandSurface";
        public const string ChildName = "HandSurface";

        /// <summary>
        /// LampRoom scene objects that get a surface: the static room mesh (v3: floor, walls, pedestal, the shelf and the
        /// display table with the loose lens panels, all part of Room_Static), then single props (their own box): our
        /// repair tables. The turned pedestals under the mirror and the music box get their own mesh surface when
        /// LampRoomBuilder places them (world look pass 2026-12-15).
        /// </summary>
        public const string LampRoomMesh = "Room_Static";
        private static readonly string[] LampRoomProps =
        {
            "Door_Mesh", "RepairTable", "LensTable",
        };

        /// <summary>WoodHouse prefab: the visible house mesh (furniture included), then objects that copy their collider.</summary>
        public const string WoodHouseMesh = "WH_House_LOD0";
        private static readonly string[] WoodHouseProps = { "WH_Dock_LOD0", "WH_Door_Mesh" };

        /// <summary>
        /// The hand surface layer: existing, or the first free user layer. It ignores every layer (itself included), so
        /// nothing is ever pushed by a hand surface. Returns the layer index.
        /// </summary>
        public static int EnsureLayer()
        {
            int layer = LayerMask.NameToLayer(HandSurfaceLayer);
            if (layer < 0)
            {
                UnityEngine.Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
                var so = new SerializedObject(tagManager);
                SerializedProperty layers = so.FindProperty("layers");
                for (int i = 6; i < layers.arraySize && layer < 0; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(slot.stringValue))
                    {
                        slot.stringValue = HandSurfaceLayer;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        layer = i;
                    }
                }
                if (layer < 0)
                {
                    throw new InvalidOperationException($"No free layer for '{HandSurfaceLayer}'.");
                }
            }
            for (int other = 0; other < 32; other++)
            {
                Physics.IgnoreLayerCollision(layer, other, true);
            }
            return layer;
        }

        /// <summary>Hand surfaces of the LampRoom scene; <paramref name="present"/> is the scene's visible root.</summary>
        public static void LampRoom(Transform present, StringBuilder log)
        {
            int layer = EnsureLayer();
            int count = 0;
            foreach (string name in new[] { LampRoomMesh, "Lens_Glass", "Lens_Frame" })
            {
                Transform node = Find(present, name);
                if (node == null || AddMesh(node, RenderMesh(node), layer) == 0)
                {
                    log.AppendLine($"WARNING: [HandSurface] LampRoom has no mesh surface for {name}");
                    continue;
                }
                count++;
            }
            count += AddProps(present, LampRoomProps, layer, log, "LampRoom");
            // The radio, music box, lid and winding key block props without changing how hands operate them.
            foreach (string name in new[] { "Radio", LampRoomBuilder.KeepsakeName })
            {
                Transform obstacle = present.Find(name);
                if (obstacle == null)
                {
                    log.AppendLine($"WARNING: [HandSurface] LampRoom has no {name}");
                    continue;
                }
                foreach (BoxCollider part in obstacle.GetComponentsInChildren<BoxCollider>(true))
                {
                    if (!part.isTrigger)
                    {
                        PropBox(part.transform, new Bounds(part.center, part.size), layer);
                    }
                }
            }
            log.AppendLine($"[HandSurface] LampRoom: {count} surface(s) on layer {layer} ({HandSurfaceLayer}): {LampRoomMesh} mesh + props");
        }

        /// <summary>Hand surfaces of the WoodHouse prefab while it is built; <paramref name="root"/> is the prefab root.</summary>
        public static void WoodHouse(GameObject root, StringBuilder log)
        {
            int layer = EnsureLayer();
            int count = 0;
            Transform house = Find(root.transform, WoodHouseMesh);
            if (house != null)
            {
                count += AddMesh(house, RenderMesh(house), layer);
            }
            else
            {
                log.AppendLine($"WARNING: [HandSurface] WoodHouse has no {WoodHouseMesh}; hands pass through the house");
            }
            count += AddProps(root.transform, WoodHouseProps, layer, log, "WoodHouse");
            // The floor panel is the FloorCrack model (one stage active at a time, each with the same box).
            count += AddProps(root.transform, Quest3ArtBuilder.FloorCrackStages, layer, log, "WoodHouse");
            log.AppendLine($"[HandSurface] WoodHouse: {count} surface(s) on layer {layer} ({HandSurfaceLayer}): {WoodHouseMesh} mesh + props");
        }

        private static int AddProps(Transform root, string[] names, int layer, StringBuilder log, string owner)
        {
            int count = 0;
            foreach (string name in names)
            {
                Transform t = Find(root, name);
                if (t == null)
                {
                    log.AppendLine($"WARNING: [HandSurface] {owner} has no '{name}'; no hand surface for it");
                    continue;
                }
                count += AddFor(t, layer);
            }
            return count;
        }

        /// <summary>
        /// Surface for one object: a copy of each of its own box / mesh colliders, or — when it has none — the box of
        /// its mesh bounds. Returns the number of colliders added.
        /// </summary>
        public static int AddFor(Transform t, int layer)
        {
            int count = 0;
            foreach (Collider c in t.GetComponents<Collider>())
            {
                if (c.isTrigger)
                {
                    continue;
                }
                var box = c as BoxCollider;
                var mesh = c as MeshCollider;
                if (box != null)
                {
                    BoxCollider copy = Child(t, layer).AddComponent<BoxCollider>();
                    copy.center = box.center;
                    copy.size = box.size;
                    count++;
                }
                else if (mesh != null && mesh.sharedMesh != null)
                {
                    count += AddMesh(t, mesh.sharedMesh, layer);
                }
            }
            if (count == 0)
            {
                Mesh own = RenderMesh(t);
                if (own != null)
                {
                    BoxCollider copy = Child(t, layer).AddComponent<BoxCollider>();
                    copy.center = own.bounds.center;
                    copy.size = own.bounds.size;
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// A hand surface from <paramref name="mesh"/> under <paramref name="t"/> (moves with it), for a grabbable the hands
        /// must not pass through (the mirror glass, user 2026-12-12). Returns the number of colliders added.
        /// </summary>
        public static int AddMeshSurface(Transform t, Mesh mesh)
        {
            return AddMesh(t, mesh, EnsureLayer());
        }

        /// <summary>Query-only prop shape, in the grabbable's local frame. Hand casts ignore triggers.</summary>
        public static void HeldBox(Grabbable prop, Bounds local, Transform movingHome = null)
        {
            BuilderUtil.SetRef(prop, "sweepBox", PropBox(prop.transform, local, EnsureLayer()));
            if (movingHome != null)
            {
                Transform anchor = new GameObject("MatchHome").transform;
                anchor.SetParent(movingHome, false);
                anchor.SetPositionAndRotation(prop.transform.position, prop.transform.rotation);
                BuilderUtil.SetRef(prop, "homeAnchor", anchor);
            }
        }

        private static BoxCollider PropBox(Transform parent, Bounds local, int layer)
        {
            var box = Child(parent, layer).AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = local.center;
            box.size = local.size;
            return box;
        }

        private static int AddMesh(Transform t, Mesh mesh, int layer)
        {
            if (mesh == null)
            {
                return 0;
            }
            Child(t, layer).AddComponent<MeshCollider>().sharedMesh = mesh;
            return 1;
        }

        private static Mesh RenderMesh(Transform t)
        {
            MeshFilter filter = t.GetComponent<MeshFilter>();
            return filter != null ? filter.sharedMesh : null;
        }

        /// <summary>The surface child of <paramref name="t"/> (same frame as its parent, so shapes copy over unchanged).</summary>
        private static GameObject Child(Transform t, int layer)
        {
            Transform existing = t.Find(ChildName);
            if (existing != null)
            {
                return existing.gameObject;
            }
            var go = new GameObject(ChildName) { layer = layer };
            go.transform.SetParent(t, false);
            return go;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            return null;
        }
    }
}
