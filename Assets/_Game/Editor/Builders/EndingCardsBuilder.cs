using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// World-space cards of scene 9 in the lamp room (16-scene-script.md scene 9; 06-ui-ux.md visual language): the
    /// title card that shows the game's name as text, and the two credits pages shown after it (the team, then the
    /// CC-BY sound credits of 13-assets-list.md). Text is written here, like the menu's static labels (MenuBuilder),
    /// until Unity Localization is installed. LiberationSans SDF only (06-ui-ux.md: no extra fonts).
    /// </summary>
    public static class EndingCardsBuilder
    {
        public const string GameTitle = "THE SEVEN LIGHTS";
        public const string TitleLine2 = "A KEEPER'S STORY";

        private static readonly Color PanelBg = new Color(0.055f, 0.165f, 0.188f, 1f); // #0E2A30
        private static readonly Color Gold = new Color(0.957f, 0.776f, 0.420f, 1f);    // #F4C66B
        private static readonly Color Cream = new Color(0.953f, 0.922f, 0.867f, 1f);   // #F3EBDD
        private static readonly Color Grey = new Color(0.725f, 0.761f, 0.784f, 1f);    // #B9C2C8

        /// <summary>Title card, 0.9 × 0.42 m, at <paramref name="position"/> facing <paramref name="eye"/>; inactive until the cue.</summary>
        public static GameObject Title(Transform parent, Vector3 position, Vector3 eye)
        {
            GameObject root = Card(parent, "TitleCard", position, eye, new Vector2(0.9f, 0.42f));
            Text(root.transform, "Title", new Vector3(0f, 0.07f, -0.005f), new Vector2(0.8f, 0.13f), GameTitle, Cream, FontStyles.Bold, 0.5f);
            Rule(root.transform, new Vector3(0f, -0.02f, -0.004f), 0.5f);
            Text(root.transform, "TitleLine2", new Vector3(0f, -0.09f, -0.005f), new Vector2(0.6f, 0.06f), TitleLine2, Gold, FontStyles.Normal, 0.3f);
            return root;
        }

        /// <summary>Credits page: a heading and lines, 0.9 × 0.5 m, facing <paramref name="eye"/>.</summary>
        public static GameObject CreditsPage(Transform parent, string name, Vector3 position, Vector3 eye, string heading, string body)
        {
            GameObject root = Card(parent, name, position, eye, new Vector2(0.9f, 0.5f));
            Text(root.transform, "Heading", new Vector3(0f, 0.17f, -0.005f), new Vector2(0.8f, 0.07f), heading, Gold, FontStyles.Bold, 0.3f);
            Rule(root.transform, new Vector3(0f, 0.12f, -0.004f), 0.6f);
            TextMeshPro t = Text(root.transform, "Body", new Vector3(0f, -0.07f, -0.005f), new Vector2(0.8f, 0.34f), body, Cream, FontStyles.Normal, 0f);
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.05f;
            t.fontSizeMax = 0.42f;
            t.lineSpacing = 8f;
            return root;
        }

        /// <summary>Team page text (team-sheet README roles).</summary>
        public const string TeamHeading = "A GAME BY THE KERNELS";
        public const string TeamBody =
            "Lead, game design: Kaitlyn\nStory, script, sound: Noora\nArt, 3D, 360°: Rose\nDevelopment: Ethan"; // lint-ignore CS032 a team member's own name, not translated

        /// <summary>Sound credits (CC BY 4.0 authors named, 11-open-questions.md "Credits for CC-BY audio").</summary>
        public const string SoundHeading = "SOUNDS (CC BY 4.0, FREESOUND)";
        public const string SoundBody =
            "Bell: bob.burgess\nMusic box key: PatrickLieberkind\nShip horn: inchadney\nThank you for playing.";

        private static GameObject Card(Transform parent, string name, Vector3 position, Vector3 eye, Vector2 size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(position - eye);
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(root.transform, false);
            panel.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = panel.GetComponent<MeshRenderer>();
            r.sharedMaterial = UiMaterial("M_EndingCard_UI", PanelBg);
            // An off-axis heading can sort behind the panel when they share a queue.
            r.sharedMaterial.renderQueue = (int)RenderQueue.Overlay + 19;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// A MyVrGame/UIPanel material tinted <paramref name="color"/> (same draw rules as the menu panel: drawn over the
        /// world, XR-safe), saved next to the other chapter materials.
        /// </summary>
        public static Material UiMaterial(string name, Color color)
        {
            string path = SceneBuilder.CodeRoot + "/Art/Materials/Chapter1/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("MyVrGame/UIPanel");
            if (m == null)
            {
                BuilderUtil.EnsureFolder(SceneBuilder.CodeRoot + "/Art/Materials/Chapter1");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Rule(Transform parent, Vector3 local, float width)
        {
            GameObject rule = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rule.name = "GoldRule";
            Object.DestroyImmediate(rule.GetComponent<Collider>());
            rule.transform.SetParent(parent, false);
            rule.transform.localPosition = local;
            rule.transform.localScale = new Vector3(width, 0.004f, 1f);
            var r = rule.GetComponent<MeshRenderer>();
            r.sharedMaterial = UiMaterial("M_EndingCardRule_UI", Gold);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static TextMeshPro Text(Transform parent, string name, Vector3 local, Vector2 size, string text, Color color,
            FontStyles style, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.localPosition = local;
            rt.sizeDelta = size;
            TextMeshPro t = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = MenuBuilder.UiFont();
            if (font != null)
            {
                t.font = font;
            }
            // Inactive TMP labels otherwise retain the -99 sentinel and reload default 18–72 pt
            // limits on first enable, replacing our metre-scale bounds.
            t.fontSize = .75f;
            t.text = text;
            t.color = color;
            t.fontStyle = style;
            t.characterSpacing = spacing * 10f;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.05f;
            t.fontSizeMax = 2f;
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            UseUiTextMaterial(t);
            return t;
        }

        /// <summary>
        /// The UI text shader (XR-safe, drawn over the world like every panel): TMP's default material draws nothing in
        /// XR. Set last, after every property that can make TMP re-pick its material, and on the renderer too.
        /// </summary>
        public static void UseUiTextMaterial(TextMeshPro t)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MenuBuilder.TextMaterialPath);
            if (mat == null)
            {
                throw new System.InvalidOperationException(MenuBuilder.TextMaterialPath + " missing: run MenuBuilder first.");
            }
            t.fontSharedMaterial = mat;
            t.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var so = new SerializedObject(t);
            so.FindProperty("m_sharedMaterial").objectReferenceValue = mat;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
