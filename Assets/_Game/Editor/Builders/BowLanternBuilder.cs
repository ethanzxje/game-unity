using MyVrGame.Boat;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    internal static class BowLanternBuilder
    {
        private const string Materials = SceneBuilder.CodeRoot + "/Art/Materials/";

        public static void Install(Transform boat)
        {
            Transform old = boat.Find("LanternPost");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var post = new GameObject("LanternPost").transform;
            post.SetParent(boat, false);
            post.localPosition = new Vector3(.33f, .59f, 1.35f);
            var ash = ChapterAssetsBuilder.Load<Material>(Materials + "M_RowingOarAsh.mat");
            void Timber(string name, Vector3 centre, Vector3 size)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.name = name;
                piece.transform.SetParent(post, false);
                piece.transform.localPosition = centre;
                piece.transform.localScale = size;
                piece.GetComponent<MeshRenderer>().sharedMaterial = ash;
            }
            Timber("Post", new Vector3(0, .105f, 0), new Vector3(.046f, .26f, .046f));
            Timber("Peg", new Vector3(-.098f, .19f, 0), new Vector3(.214f, .016f, .018f));
            var pivot = new GameObject("Bail").transform;
            pivot.SetParent(post, false);
            pivot.localPosition = new Vector3(-.17f, .20f, 0);
            pivot.gameObject.AddComponent<BowLantern>();
            var lamp = Object.Instantiate(ChapterAssetsBuilder.Load<GameObject>(Quest3ArtBuilder.OilLanternPrefab), pivot);
            lamp.name = "OilLantern";
            Sea1ModelFinishBuilder.RemoveImportedLods(lamp.transform.Find("OilLantern_Quest3"));
            // Leave clearance above the raised bow deck (0.54 m) through the sway.
            const float scale = .60f;
            lamp.transform.localScale = Vector3.one * scale;
            lamp.transform.SetLocalPositionAndRotation(Vector3.down * (.361f * scale), Quaternion.Euler(0,60,0));
            foreach (var light in lamp.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light);
            foreach (var col in lamp.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            var flame = LampRoomBuilder.FindDeep(lamp.transform, "LN_Flame_Mesh").GetComponent<Renderer>();
            flame.sharedMaterial = Flame();
            flame.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Material Flame()
        {
            const string atlas = Materials + "LanternFrames.asset";
            const string path = Materials + "M_BowFlame.mat";
            var strip = AssetDatabase.LoadAssetAtPath<Texture2D>(atlas);
            if (strip == null)
            {
                strip = new Texture2D(128, 32, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.CreateAsset(strip, atlas);
            }
            for (int x = 0; x < strip.width; x++)
            for (int y = 0; y < strip.height; y++)
            {
                float phase = (x / 16) * Mathf.PI * .25f;
                float v = y / 31f;
                float u = (x % 16 - 7.5f) / 8f - v * .35f * Mathf.Sin(phase * 3f);
                float heat = 1.2f - u * u - 2f * Mathf.Abs(v - .38f - .12f * Mathf.Sin(phase));
                strip.SetPixel(x, y, Color.Lerp(new Color(.66f,.12f,.012f), new Color(1f,.8f,.31f), heat));
            }
            strip.Apply();
            EditorUtility.SetDirty(strip);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("MyVrGame/LanternFlame"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", strip);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
