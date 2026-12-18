using System.IO;
using System.Text;
using MyVrGame.Controls;
using MyVrGame.Core.Comfort;
using MyVrGame.Core.Events;
using MyVrGame.Core.Pause;
using MyVrGame.Core.Settings;
using MyVrGame.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SettingsService = MyVrGame.Core.Settings.SettingsService;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds the pause menu and the guide cards (06-ui-ux.md "Visual language", "Screens and panels", "Guide cards";
    /// references Menu1.png and the sheet's "Talk to father" card): generated UI sprites, the two UI materials
    /// (MyVrGame/UIPanel, MyVrGame/UIText on the static LiberationSans_VI SDF atlas), the illustrated guide cards
    /// G00–G09, the channels, and the prefabs PauseMenu / GuideCard.
    /// <see cref="AddToPersistent"/> places and wires them in the persistent scene. Idempotent.
    /// Canvas units are millimetres (canvas scale 0.001).
    /// </summary>
    public static class MenuBuilder
    {
        public const string UiArtDir = SceneBuilder.CodeRoot + "/Art/UI";
        public const string UiDataDir = SceneBuilder.CodeRoot + "/Data/UI";
        public const string PrefabDir = SceneBuilder.CodeRoot + "/Prefabs/UI";
        public const string MenuPrefabPath = PrefabDir + "/PauseMenu.prefab";
        public const string CardPrefabPath = PrefabDir + "/GuideCard.prefab";
        public const string PanelMaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_UI_Panel.mat";
        public const string TextMaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_UI_Text.mat";
        /// <summary>Static ASCII and Vietnamese SDF atlas. Glyphs are ready before play begins.</summary>
        public const string FontPath = UiArtDir + "/Fonts/LiberationSans_VI SDF.asset";
        public const string FontSourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        /// <summary>Unicode ranges that hold every Vietnamese letter in both cases (Latin-1 accented vowels, a/A breve, d/D stroke, i/u tilde, o/u horn,
        /// and the Latin Extended Additional block U+1EA0–U+1EF9).</summary>
        private static readonly int[] VietnameseRanges =
        {
            0x00C0, 0x00FF, 0x0102, 0x0103, 0x0110, 0x0111, 0x0128, 0x0129, 0x0168, 0x0169, 0x01A0, 0x01A1, 0x01AF, 0x01B0,
            0x1EA0, 0x1EF9,
        };
        /// <summary>Every character the UI font holds: printable ASCII, the Vietnamese ranges, a few typographic marks.</summary>
        public static readonly string FontCharacters = BuildFontCharacters();
        public const string CardSetPath = UiDataDir + "/GuideCards.asset";
        public const string UiTextPath = UiDataDir + "/UiText.asset";

        private const float CanvasScale = 0.001f;

        // 06-ui-ux.md "Visual language".
        private static readonly Color PanelBg = Hex("0E2A30", 0.94f);
        private static readonly Color PanelBorder = Hex("7FC8CC", 0.55f);
        private static readonly Color Glow = Hex("7FC8CC", 0.30f);
        private static readonly Color CardBg = Hex("0A3031", 0.97f);
        private static readonly Color CardBorder = Hex("A6D1CE", 0.85f);
        private static readonly Color CardGold = Hex("FFCA49", 1f);
        private static readonly Color Gold = Hex("F4C66B", 1f);
        private static readonly Color Cream = Hex("F3EBDD", 1f);
        private static readonly Color Grey = Hex("B9C2C8", 1f);
        private static readonly Color RowFill = Hex("133940", 1f);
        private static readonly Color RowBorder = Hex("2F5C63", 1f);
        private static readonly Color TrackBg = Hex("2B3E42", 1f);
        private static readonly Color Faint = new Color(0.953f, 0.922f, 0.867f, 0.16f);

        private static Sprite roundSprite;
        private static Sprite outlineSprite;
        private static Sprite circleSprite;
        private static Sprite glowSprite;
        private static Material panelMaterial;
        private static Material textMaterial;
        private static TMP_FontAsset font;

        /// <summary>Assets and prefabs (no scene).</summary>
        public static void Build(StringBuilder log)
        {
            LoadOrBuildArt();
            BuildChannels();
            BuildData();
            BuildCardPrefab();
            BuildMenuPrefab();
            log.AppendLine($"ui: {MenuPrefabPath}, {CardPrefabPath}, {CardSetPath} (G00–G09), {UiTextPath}");
        }

        /// <summary>Place the settings service, guide director + card and pause menu in the persistent scene.</summary>
        public static void AddToPersistent(Scene scene, Camera eye, PauseController pause, MyVrGame.Core.Flow.GameFlow flow, string firstScene, StringBuilder log)
        {
            Transform rigRoot = eye.transform.root;
            var settingsAnchor = BuilderUtil.LoadOrCreate<GameSettingsAnchor>(RigBuilder.SettingsAnchorPath);
            var inputAnchor = BuilderUtil.LoadOrCreate<InputGatewayAnchor>(RigBuilder.InputAnchorPath);

            var settingsGo = new GameObject("SettingsService");
            SceneManager.MoveGameObjectToScene(settingsGo, scene);
            SettingsService service = settingsGo.AddComponent<SettingsService>();
            BuilderUtil.SetRef(service, "anchor", settingsAnchor);
            BuilderUtil.SetRef(service, "fader", eye.GetComponentInChildren<MyVrGame.Core.Flow.ScreenFader>(true));
            ComfortVignette vignette = rigRoot.GetComponentInChildren<ComfortVignette>(true);
            if (vignette != null)
            {
                BuilderUtil.SetRef(service, "walkingVignette", vignette);
            }

            var card = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath), scene);
            var directorGo = new GameObject("GuideCardDirector");
            SceneManager.MoveGameObjectToScene(directorGo, scene);
            GuideCardDirector director = directorGo.AddComponent<GuideCardDirector>();
            BuilderUtil.SetRef(director, "cards", AssetDatabase.LoadAssetAtPath<GuideCardSet>(CardSetPath));
            BuilderUtil.SetRef(director, "view", card.GetComponent<GuideCardView>());
            BuilderUtil.SetRef(director, "guideRequested", Channel<StringEventChannel>("GuideRequested"));
            BuilderUtil.SetRef(director, "guideDone", Channel<StringEventChannel>("GuideDone"));
            BuilderUtil.SetRef(director, "pauseChanged", Channel<BoolEventChannel>("PauseChanged"));
            BuilderUtil.SetRef(director, "inputAnchor", inputAnchor);
            BuilderUtil.SetRef(director, "head", eye.transform);
            BuilderUtil.SetRef(director, "rigRoot", rigRoot);
            BuilderUtil.SetRef(director, "recenterApplied", Channel<VoidEventChannel>("RecenterApplied"));

            var menu = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefabPath), scene);
            PauseMenuView view = menu.GetComponent<PauseMenuView>();
            BuilderUtil.SetRef(view, "pause", pause);
            BuilderUtil.SetRef(view, "flow", flow);
            BuilderUtil.SetRef(view, "settings", service);
            BuilderUtil.SetRef(view, "guides", director);
            BuilderUtil.SetRef(view, "inputAnchor", inputAnchor);
            BuilderUtil.SetRef(view, "head", eye.transform);
            BuilderUtil.SetString(view, "firstScene", firstScene);
            log.AppendLine("persistent: SettingsService, GuideCardDirector + GuideCard, PauseMenu");
        }

        // ------------------------------------------------------------------ assets

        private static void LoadOrBuildArt()
        {
            BuilderUtil.EnsureFolder(UiArtDir);
            // 128 px sprites, 1 px = 1 mm on the canvas (pixels per unit 100 = the canvas reference).
            roundSprite = SpriteAsset("UI_RoundRect", 128, 36f, 0f, 40, false);
            outlineSprite = SpriteAsset("UI_RoundOutline", 128, 36f, 3f, 40, false);
            circleSprite = SpriteAsset("UI_Circle", 64, 32f, 0f, 0, false);
            glowSprite = SpriteAsset("UI_Glow", 128, 36f, 0f, 60, true);

            font = UiFont();
            panelMaterial = MaterialAsset(PanelMaterialPath, "MyVrGame/UIPanel", null);
            textMaterial = MaterialAsset(TextMaterialPath, "MyVrGame/UIText", font.material);
        }

        private static string BuildFontCharacters()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++)
            {
                sb.Append(c);
            }
            for (int r = 0; r < VietnameseRanges.Length; r += 2)
            {
                for (int c = VietnameseRanges[r]; c <= VietnameseRanges[r + 1]; c++)
                {
                    sb.Append((char)c);
                }
            }
            sb.Append("\u2026\u2013\u2014\u2018\u2019\u201C\u201D\u00B7");
            return sb.ToString();
        }

        /// <summary>
        /// The UI font asset (<see cref="FontPath"/>), made from <see cref="FontSourcePath"/> when it is missing or lacks
        /// one of <see cref="FontCharacters"/>: SDFAA, 56 pt, padding 6, one 2048 x 1024 Alpha8 atlas (2 MB), static.
        /// </summary>
        public static TMP_FontAsset UiFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null && existing.atlasPopulationMode == AtlasPopulationMode.Static
                && MissingCharacters(existing).Length == 0)
            {
                return existing;
            }
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            if (source == null)
            {
                throw new System.InvalidOperationException($"{FontSourcePath} missing: import TMP Essential Resources (06-ui-ux.md).");
            }
            // A rebuild goes to a temporary path first and is then copied over the old file, which keeps its .meta and
            // so its GUID: scenes and prefabs not rebuilt in the same run keep their reference.
            string buildPath = existing != null ? UiArtDir + "/Fonts/_rebuild_UiFont.asset" : FontPath;
            BuilderUtil.EnsureFolder(UiArtDir + "/Fonts");
            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(source, 56, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                2048, 1024, AtlasPopulationMode.Dynamic, false);
            if (fa == null)
            {
                throw new System.InvalidOperationException($"Could not load the font face of {FontSourcePath}.");
            }
            fa.name = Path.GetFileNameWithoutExtension(FontPath);
            // Same order as TMP's own "Create Font Asset" menu: the asset first, then its atlas and material inside it.
            AssetDatabase.CreateAsset(fa, buildPath);
            fa.atlasTexture.name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            if (!fa.TryAddCharacters(FontCharacters, out string missing))
            {
                throw new System.InvalidOperationException($"{FontPath}: characters not added (atlas full or not in the font): '{missing}'.");
            }
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(fa.atlasTexture);
            EditorUtility.SetDirty(fa.material);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            if (buildPath != FontPath)
            {
                string root = Path.GetDirectoryName(Application.dataPath);
                File.Copy(Path.Combine(root, buildPath), Path.Combine(root, FontPath), true);
                AssetDatabase.DeleteAsset(buildPath);
                AssetDatabase.ImportAsset(FontPath, ImportAssetOptions.ForceUpdate);
                fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            }
            string left = MissingCharacters(fa);
            if (left.Length > 0)
            {
                throw new System.InvalidOperationException($"{FontPath}: missing after the build: '{left}'.");
            }
            return fa;
        }

        /// <summary>
        /// What is wrong with the saved UI font asset, empty when it is fine: missing, not static, or missing characters
        /// (for tests; does not build anything).
        /// </summary>
        public static string UiFontProblems()
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (fa == null)
            {
                return FontPath + " missing (run MenuBuilder / BuildAll)";
            }
            if (fa.atlasPopulationMode != AtlasPopulationMode.Static)
            {
                return FontPath + " is " + fa.atlasPopulationMode + ", not Static";
            }
            string missing = MissingCharacters(fa);
            return missing.Length > 0 ? FontPath + " lacks '" + missing + "'" : "";
        }

        /// <summary>Characters of <see cref="FontCharacters"/> the font asset does not hold.</summary>
        public static string MissingCharacters(TMP_FontAsset fa)
        {
            var sb = new StringBuilder();
            foreach (char c in FontCharacters)
            {
                if (fa.characterLookupTable == null || !fa.characterLookupTable.ContainsKey(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static Material MaterialAsset(string path, string shaderName, Material copyFrom)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException($"Shader {shaderName} not found.");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (copyFrom != null)
            {
                // Atlas and SDF scale values of the font (TMP reads them from the material).
                foreach (string p in new[] { "_GradientScale", "_TextureWidth", "_TextureHeight", "_WeightNormal", "_WeightBold", "_ScaleRatioA", "_ScaleRatioB", "_ScaleRatioC" })
                {
                    if (copyFrom.HasProperty(p))
                    {
                        mat.SetFloat(p, copyFrom.GetFloat(p));
                    }
                }
                mat.SetTexture("_MainTex", copyFrom.GetTexture("_MainTex"));
                mat.SetColor("_FaceColor", Color.white);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>White rounded-rect sprite (filled, outline or soft glow) as a 9-slice PNG, written only when it changed.</summary>
        private static Sprite SpriteAsset(string name, int size, float radius, float line, int border, bool glow)
        {
            string path = UiArtDir + "/" + name + ".png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float pad = glow ? 24f : 0.5f;
            float half = size * 0.5f - pad;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - size * 0.5f) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - size * 0.5f) - (half - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float a;
                    if (glow)
                    {
                        a = outside <= 0f ? 1f : Mathf.Exp(-(outside * outside) / (2f * 9f * 9f));
                    }
                    else if (line > 0f)
                    {
                        a = Mathf.Clamp01(0.5f - outside) * Mathf.Clamp01(outside + line + 0.5f);
                    }
                    else
                    {
                        a = Mathf.Clamp01(0.5f - outside);
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            return LoadSprite(path, border, false);
        }

        private static Sprite LoadSprite(string path, int border, bool mipmaps)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("UI sprite missing", path);
            bool dirty = importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != new Vector4(border, border, border, border)
                || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled != mipmaps
                || !importer.alphaIsTransparency || importer.spritePixelsPerUnit != 100f;
            if (dirty)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(border, border, border, border);
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = mipmaps;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidDataException($"Could not import {path} as a sprite.");
        }

        private static void BuildChannels()
        {
            BuilderUtil.LoadOrCreate<BoolEventChannel>(RigBuilder.Channel("MenuOpenChanged"));
            BuilderUtil.LoadOrCreate<StringEventChannel>(RigBuilder.Channel("GuideRequested"));
            BuilderUtil.LoadOrCreate<StringEventChannel>(RigBuilder.Channel("GuideDone"));
        }

        private static T Channel<T>(string name) where T : ScriptableObject
        {
            return BuilderUtil.LoadOrCreate<T>(RigBuilder.Channel(name));
        }

        public const float PuzzleGuideYaw = -18f;
        public const float PuzzleGuideBelowEye = -7f;

        public static string RefreshPuzzleGuidePlacement()
        {
            BuilderUtil.RefuseDirtyScenes();
            BuildData();
            AssetDatabase.SaveAssets();
            return $"Guide cards refreshed. Puzzle placement {PuzzleGuideYaw}° yaw / {PuzzleGuideBelowEye}° below eye.";
        }

        private static void BuildData()
        {
            BuilderUtil.LoadOrCreate<UiText>(UiTextPath);
            // The box and book prompts appear once the player is holding the object. Show the free hand's next action.
            var cards = new[]
            {
                Card("G00", "GRIP", "BOTH HANDS", "TAKE THE OARS", "Hold both grips as you row.", 6f),
                Card("G01", "A", "RIGHT HAND", "TALK TO FATHER", "Hold to talk. Release to send.", 10f, GuideDoneRule.RightPrimaryHoldRelease),
                Card("G02", "GRIP", "EITHER HAND", "PICK UP", "Hold to grab. Release to drop."),
                Card("G03", "TRIGGER", "FREE HAND", "OPEN MATCHBOX", "Pull the tray. Take a match."),
                Card("G04", "TRIGGER", "MATCH HAND", "STRIKE A MATCH", "Hold and swipe along the strip."),
                Card("G05", "GRIP", "EITHER HAND", "TILT THE MIRROR", "Drag the rim. Aim at the wick.", 3f),
                Card("G06", "GRIP", "EITHER HAND", "FIT THE LENS RING", "Align with the groove. Release."),
                Card("G07", "GRIP", "EITHER HAND", "TURN THE LENS", "Follow the arrow until it locks."),
                Card("G08", "TRIGGER", "FREE HAND", "READ LOGBOOK", "Tap the left or right page."),
                Card("G09", "TRIGGER", "EITHER HAND", "WIND THE KEY", "Hold Trigger or Grip. Twist a bit."),
            };
            var set = BuilderUtil.LoadOrCreate<GuideCardSet>(CardSetPath);
            var so = new SerializedObject(set);
            SerializedProperty list = so.FindProperty("cards");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GuideCardDefinition Card(string id, string chip, string hand, string title, string main,
            float timeout = 0f, GuideDoneRule rule = GuideDoneRule.External)
        {
            var card = BuilderUtil.LoadOrCreate<GuideCardDefinition>(UiDataDir + "/GuideCards/" + id + ".asset");
            var so = new SerializedObject(card);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("chip").stringValue = chip;
            so.FindProperty("hand").stringValue = hand;
            so.FindProperty("title").stringValue = title;
            so.FindProperty("mainLine").stringValue = main;
            so.FindProperty("controllerArt").objectReferenceValue = LoadSprite(UiArtDir + "/Guides/" + id + ".png", 0, true);
            so.FindProperty("doneRule").enumValueIndex = (int)rule;
            so.FindProperty("timeoutSeconds").floatValue = timeout;
            bool puzzle = id != "G00" && id != "G01";
            so.FindProperty("yawOffsetDegrees").floatValue = puzzle ? PuzzleGuideYaw : -15f;
            so.FindProperty("degreesBelowEye").floatValue = puzzle ? PuzzleGuideBelowEye : 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        // ------------------------------------------------------------------ guide card

        private static void BuildCardPrefab()
        {
            var root = new GameObject("GuideCard", typeof(RectTransform));
            try
            {
                var size = new Vector2(700f, 208f);
                Canvas canvas = MakeCanvas(root, size);
                CanvasGroup group = root.AddComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                Transform t = root.transform;

                Img(t, "Background", Vector2.zero, size, roundSprite, CardBg, 1.3f);
                Img(t, "Border", Vector2.zero, size, outlineSprite, CardBorder, 1.3f);
                Image art = Img(t, "ControllerArt", new Vector2(-236f, 0f), new Vector2(208f, 156f), null, Color.white, 1f);
                art.preserveAspect = true;
                art.enabled = false;
                Img(t, "Divider", new Vector2(-124f, 0f), new Vector2(2f, 152f), null, Hex("A6D1CE", .5f), 1f);

                Image chipBg = Img(t, "Button", new Vector2(-42f, 62f), new Vector2(120f, 36f), roundSprite, CardGold, 2.2f);
                TextMeshProUGUI chip = Txt(chipBg.transform, "Chip", Vector2.zero, new Vector2(112f, 32f), "A", 20f, CardBg, TextAlignmentOptions.Center, 1f, FontStyles.Bold);
                Img(t, "Dot", new Vector2(34f, 62f), new Vector2(5f, 5f), circleSprite, Cream, 1f);
                TextMeshProUGUI label = Txt(t, "ButtonLabel", new Vector2(189f, 62f), new Vector2(278f, 32f), "RIGHT HAND", 21f, CardGold, TextAlignmentOptions.Left, 5f, FontStyles.Bold);
                TextMeshProUGUI title = Txt(t, "Title", new Vector2(113f, 14f), new Vector2(430f, 50f), "TALK TO FATHER", 38f, Cream, TextAlignmentOptions.Left, 1f, FontStyles.Bold);
                Img(t, "Rule", new Vector2(113f, -19f), new Vector2(430f, 2.5f), null, CardGold, 1f);
                TextMeshProUGUI main = Txt(t, "MainLine", new Vector2(113f, -53f), new Vector2(430f, 48f), "Hold to talk. Release to send.", 27f, Hex("FFF5DF", 1f), TextAlignmentOptions.Left, 0f, FontStyles.Normal);

                GuideCardView view = root.AddComponent<GuideCardView>();
                BuilderUtil.SetRef(view, "canvas", canvas);
                BuilderUtil.SetRef(view, "group", group);
                BuilderUtil.SetRef(view, "chipSmall", chip);
                BuilderUtil.SetRef(view, "buttonLabel", label);
                BuilderUtil.SetRef(view, "title", title);
                BuilderUtil.SetRef(view, "mainLine", main);
                BuilderUtil.SetRef(view, "art", art);
                SavePrefab(root, CardPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ pause menu

        private static void BuildMenuPrefab()
        {
            var root = new GameObject("PauseMenu");
            try
            {
                PauseMenuView view = root.AddComponent<PauseMenuView>();
                var panelGo = new GameObject("Panel", typeof(RectTransform));
                panelGo.transform.SetParent(root.transform, false);
                MakeCanvas(panelGo, new Vector2(1200f, 680f));
                Transform p = panelGo.transform;
                var controls = new System.Collections.Generic.List<MenuControl>();

                Img(p, "Glow", Vector2.zero, new Vector2(1248f, 728f), glowSprite, Glow, 1f);
                Img(p, "Background", Vector2.zero, new Vector2(1200f, 680f), roundSprite, PanelBg, 1f);
                Img(p, "Border", Vector2.zero, new Vector2(1200f, 680f), outlineSprite, PanelBorder, 1.5f);

                // Left column: title and navigation (Menu1.png, Map → Controls).
                TextMeshProUGUI gameTitle = Txt(p, "Title", new Vector2(-385f, 260f), new Vector2(400f, 60f), "THE SEVEN LIGHTS", 44f, Cream, TextAlignmentOptions.Center, 2f, FontStyles.Bold);
                gameTitle.textWrappingMode = TextWrappingModes.NoWrap;
                gameTitle.enableAutoSizing = true;
                gameTitle.fontSizeMin = 32f;
                gameTitle.fontSizeMax = 34f;
                Txt(p, "TitleLine2", new Vector2(-385f, 214f), new Vector2(420f, 34f), EndingCardsBuilder.TitleLine2, 22f, Gold, TextAlignmentOptions.Center, 12f, FontStyles.Normal);
                Divider(p, new Vector2(-385f, 182f), 340f, 0.8f);
                // Start shares Continue's slot. Keep each target at least 62 mm tall at 1.4 m.
                string[] nav = { "Continue", "Settings", "Graphics", "Controls", "Restart Checkpoint", "New Journey", "Quit" };
                MenuControlId[] navIds = { MenuControlId.Continue, MenuControlId.Settings, MenuControlId.Graphics, MenuControlId.Controls,
                    MenuControlId.RestartCheckpoint, MenuControlId.NewJourney, MenuControlId.Quit };
                for (int i = 0; i < nav.Length; i++)
                {
                    controls.Add(Button(p, navIds[i], new Vector2(-385f, NavTop - NavStep * i), new Vector2(360f, 62f), nav[i], 30f, 1f));
                }
                controls.Add(Button(p, MenuControlId.Start, new Vector2(-385f, NavTop), new Vector2(360f, 62f), "Start", 30f, 1f));
                Img(p, "Separator", new Vector2(-165f, 0f), new Vector2(2f, 560f), null, Faint, 1f);

                // Right pane header.
                TextMeshProUGUI header = Txt(p, "PageHeader", new Vector2(40f, 266f), new Vector2(320f, 56f), "Settings", 42f, Cream, TextAlignmentOptions.Left, 2f, FontStyles.Bold);
                Img(p, "HeaderRule", new Vector2(390f, 262f), new Vector2(330f, 2f), null, Gold, 1f);
                Divider(p, new Vector2(215f, -278f), 700f, 0.6f);
                TextMeshProUGUI status = Txt(p, "Status", new Vector2(215f, -308f), new Vector2(700f, 28f), "", 20f, Gold, TextAlignmentOptions.Center, 0f, FontStyles.Normal);

                // Settings page.
                GameObject settingsPage = Group(p, "SettingsPage");
                Transform s = settingsPage.transform;
                string[] sliderNames = { "Master Volume", "Music", "Effects", "Voice" };
                MenuControlId[] sliderIds = { MenuControlId.MasterVolume, MenuControlId.MusicVolume, MenuControlId.EffectsVolume, MenuControlId.VoiceVolume };
                for (int i = 0; i < sliderNames.Length; i++)
                {
                    controls.Add(Slider(s, sliderIds[i], 176f - 54f * i, sliderNames[i]));
                }
                Img(s, "AudioRule", new Vector2(215f, 120f), new Vector2(680f, 2f), null, Faint, 1f);
                RowLabel(s, "Rowing", 76f);
                controls.Add(Button(s, MenuControlId.RowingEasy, new Vector2(280f, 76f), new Vector2(184f, 62f), "Easy", 26f, 1.5f));
                controls.Add(Button(s, MenuControlId.RowingRealistic, new Vector2(473f, 76f), new Vector2(184f, 62f), "Realistic", 26f, 1.5f));
                RowLabel(s, "Boat motion", 2f);
                controls.Add(Button(s, MenuControlId.BoatMotionNone, new Vector2(280f, 2f), new Vector2(184f, 62f), "None", 26f, 1.5f));
                controls.Add(Button(s, MenuControlId.BoatMotionSubtle, new Vector2(473f, 2f), new Vector2(184f, 62f), "Subtle", 26f, 1.5f));
                TextMeshProUGUI VignetteRow(string label, string name, float y, MenuControlId previous, MenuControlId next, string initial)
                {
                    RowLabel(s, label, y);
                    controls.Add(Button(s, previous, new Vector2(219f, y), new Vector2(62f, 62f), "<", 28f, 1.5f));
                    var value = Txt(s, name, new Vector2(377f, y), new Vector2(220f, 44f), initial, 26f, Cream, TextAlignmentOptions.Center, 0f, FontStyles.Normal);
                    controls.Add(Button(s, next, new Vector2(534f, y), new Vector2(62f, 62f), ">", 28f, 1.5f));
                    return value;
                }
                var boatVignetteValue = VignetteRow("Boat vignette", "BoatVignetteValue", -72f,
                    MenuControlId.BoatVignettePrevious, MenuControlId.BoatVignetteNext, "Off");
                var vignetteValue = VignetteRow("Walking vignette", "VignetteValue", -146f,
                    MenuControlId.VignettePrevious, MenuControlId.VignetteNext, "Low");
                RowLabel(s, "Height & recenter", -220f);
                controls.Add(Button(s, MenuControlId.Calibrate, new Vector2(377f, -220f), new Vector2(376f, 62f), "Calibrate", 26f, 1.5f));

                // Controls page: the guide cards seen this run.
                GameObject controlsPage = Group(p, "ControlsPage");
                int rowCount = AssetDatabase.LoadAssetAtPath<GuideCardSet>(CardSetPath).Count;
                var rows = new GameObject[rowCount];
                var rowArt = new Image[rowCount];
                var rowLabels = new TMP_Text[rowCount];
                var rowTitles = new TMP_Text[rowCount];
                var rowLines = new TMP_Text[rowCount];
                for (int i = 0; i < rowCount; i++)
                {
                    RectTransform row = Rect(controlsPage.transform, "Row" + (i + 1), new Vector2(215f, 217f - 49f * i), new Vector2(700f, 50f));
                    rows[i] = row.gameObject;
                    rowArt[i] = Img(row, "ControllerArt", new Vector2(-317f, 0f), new Vector2(56f, 42f), null, Color.white, 1f);
                    rowArt[i].preserveAspect = true;
                    rowLabels[i] = Txt(row, "ButtonLabel", new Vector2(-119f, 12f), new Vector2(316f, 24f), "", 17f, Gold, TextAlignmentOptions.Left, 1f, FontStyles.Bold);
                    rowTitles[i] = Txt(row, "Title", new Vector2(192f, 12f), new Vector2(306f, 26f), "", 22f, Cream, TextAlignmentOptions.Left, 1f, FontStyles.Bold);
                    rowLines[i] = Txt(row, "MainLine", new Vector2(33f, -13f), new Vector2(620f, 24f), "", 19f, Grey, TextAlignmentOptions.Left, 0f, FontStyles.Normal);
                }
                TextMeshProUGUI empty = Txt(controlsPage.transform, "Empty", new Vector2(215f, 120f), new Vector2(640f, 80f), "", 24f, Grey, TextAlignmentOptions.Center, 0f, FontStyles.Normal);

                // Graphics page: quality tier (09-performance.md "Quality tiers"; High hidden on Quest 3S).
                GameObject graphicsPage = Group(p, "GraphicsPage");
                Transform g = graphicsPage.transform;
                RowLabel(g, "Quality", 196f);
                controls.Add(Button(g, MenuControlId.QualityLow, new Vector2(174f, 196f), new Vector2(150f, 50f), "Low", 26f, 1.5f));
                controls.Add(Button(g, MenuControlId.QualityMedium, new Vector2(334f, 196f), new Vector2(150f, 50f), "Medium", 26f, 1.5f));
                controls.Add(Button(g, MenuControlId.QualityHigh, new Vector2(494f, 196f), new Vector2(150f, 50f), "High", 26f, 1.5f));
                Txt(g, "QualityNote", new Vector2(215f, 120f), new Vector2(680f, 70f), "Low draws fewer pixels for a steadier frame rate. Medium is the default.", 22f, Grey, TextAlignmentOptions.TopLeft, 0f, FontStyles.Normal);

                // Confirm before losing progress.
                GameObject confirmPage = Group(p, "ConfirmPage");
                TextMeshProUGUI confirm = Txt(confirmPage.transform, "Question", new Vector2(215f, 70f), new Vector2(640f, 120f), "", 30f, Cream, TextAlignmentOptions.Center, 0f, FontStyles.Normal);
                controls.Add(Button(confirmPage.transform, MenuControlId.ConfirmYes, new Vector2(110f, -40f), new Vector2(200f, 70f), "Yes", 30f, 1f));
                controls.Add(Button(confirmPage.transform, MenuControlId.ConfirmNo, new Vector2(320f, -40f), new Vector2(200f, 70f), "No", 30f, 1f));

                // Footer pill under the panel (Menu1.png "A Select · B Back", ray input).
                Img(p, "FooterBg", new Vector2(0f, -385f), new Vector2(460f, 60f), roundSprite, PanelBg, 1f);
                Img(p, "FooterBorder", new Vector2(0f, -385f), new Vector2(460f, 60f), outlineSprite, PanelBorder, 1.5f);
                Txt(p, "Footer", new Vector2(0f, -385f), new Vector2(440f, 44f), "<color=#F4C66B>Trigger</color>  Select      <color=#F4C66B>B</color>  Back", 26f, Cream, TextAlignmentOptions.Center, 0f, FontStyles.Normal);

                Image cursor = Img(p, "Cursor", Vector2.zero, new Vector2(16f, 16f), circleSprite, Cream, 1f);
                cursor.gameObject.SetActive(false); // shown by the view only while the ray is on the panel

                // Ray: thin gold line from the controller.
                var rayGo = new GameObject("Ray");
                rayGo.transform.SetParent(root.transform, false);
                LineRenderer ray = rayGo.AddComponent<LineRenderer>();
                ray.useWorldSpace = true;
                ray.positionCount = 2;
                ray.startWidth = 0.004f;
                ray.endWidth = 0.002f;
                ray.sharedMaterial = panelMaterial;
                ray.startColor = new Color(Gold.r, Gold.g, Gold.b, 0.9f);
                ray.endColor = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
                ray.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ray.receiveShadows = false;
                ray.enabled = false;

                var so = new SerializedObject(view);
                so.FindProperty("panel").objectReferenceValue = panelGo;
                so.FindProperty("canvasRect").objectReferenceValue = panelGo.transform;
                SetArray(so.FindProperty("controls"), controls.ToArray());
                so.FindProperty("settingsPage").objectReferenceValue = settingsPage;
                so.FindProperty("controlsPage").objectReferenceValue = controlsPage;
                so.FindProperty("confirmPage").objectReferenceValue = confirmPage;
                so.FindProperty("graphicsPage").objectReferenceValue = graphicsPage;
                // Applied, not Changed: the start screen opens once its scene is loaded (review 2026-12-14).
                so.FindProperty("chapterStateChanged").objectReferenceValue = BuilderUtil.LoadOrCreate<IntEventChannel>(ChapterAssetsBuilder.Channel(ChapterAssetsBuilder.ChapterStateApplied));
                so.FindProperty("startRequested").objectReferenceValue = BuilderUtil.LoadOrCreate<VoidEventChannel>(ChapterAssetsBuilder.Channel(ChapterAssetsBuilder.StartRequested));
                so.FindProperty("newJourneyRequested").objectReferenceValue = BuilderUtil.LoadOrCreate<VoidEventChannel>(ChapterAssetsBuilder.Channel(ChapterAssetsBuilder.NewJourneyRequested));
                so.FindProperty("restartCheckpointRequested").objectReferenceValue = BuilderUtil.LoadOrCreate<VoidEventChannel>(ChapterAssetsBuilder.Channel(ChapterAssetsBuilder.RestartCheckpointRequested));
                so.FindProperty("pageHeader").objectReferenceValue = header;
                so.FindProperty("confirmText").objectReferenceValue = confirm;
                so.FindProperty("boatVignetteValue").objectReferenceValue = boatVignetteValue;
                so.FindProperty("vignetteValue").objectReferenceValue = vignetteValue;
                so.FindProperty("controlsEmpty").objectReferenceValue = empty;
                SetArray(so.FindProperty("controlsRows"), rows);
                SetArray(so.FindProperty("controlsRowArt"), rowArt);
                SetArray(so.FindProperty("controlsRowLabel"), rowLabels);
                SetArray(so.FindProperty("controlsRowTitle"), rowTitles);
                SetArray(so.FindProperty("controlsRowLine"), rowLines);
                so.FindProperty("ray").objectReferenceValue = ray;
                so.FindProperty("cursor").objectReferenceValue = cursor.rectTransform;
                so.FindProperty("text").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UiText>(UiTextPath);
                so.FindProperty("menuOpenChanged").objectReferenceValue = Channel<BoolEventChannel>("MenuOpenChanged");
                so.FindProperty("recenterRequested").objectReferenceValue = Channel<VoidEventChannel>("RecenterRequested");
                so.FindProperty("loadSceneRequested").objectReferenceValue = Channel<StringEventChannel>("LoadSceneRequested");
                so.FindProperty("sceneLoaded").objectReferenceValue = Channel<StringEventChannel>("SceneLoaded");
                so.FindProperty("recenterApplied").objectReferenceValue = Channel<VoidEventChannel>("RecenterApplied");
                so.FindProperty("statusText").objectReferenceValue = status;
                so.FindProperty("hapticRequested").objectReferenceValue = Channel<HapticRequestEventChannel>("HapticRequested");
                so.FindProperty("rowFill").colorValue = RowFill;
                so.FindProperty("rowBorder").colorValue = RowBorder;
                so.FindProperty("gold").colorValue = Gold;
                so.FindProperty("cream").colorValue = Cream;
                so.ApplyModifiedPropertiesWithoutUndo();
                SavePrefab(root, MenuPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private const float NavTop = 126f;
        private const float NavStep = 69f;

        private static MenuControl Button(Transform parent, MenuControlId id, Vector2 pos, Vector2 size, string label, float fontSize, float ppuMultiplier)
        {
            RectTransform rt = Rect(parent, id.ToString(), pos, size);
            Image fill = Img(rt, "Fill", Vector2.zero, size, roundSprite, RowFill, ppuMultiplier);
            Image outline = Img(rt, "Outline", Vector2.zero, size, outlineSprite, RowBorder, ppuMultiplier);
            TextMeshProUGUI text = Txt(rt, "Label", Vector2.zero, size - new Vector2(16f, 8f), label, fontSize, Cream, TextAlignmentOptions.Center, 0f, FontStyles.Normal);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            MenuControl c = rt.gameObject.AddComponent<MenuControl>();
            var so = new SerializedObject(c);
            so.FindProperty("id").enumValueIndex = (int)id;
            so.FindProperty("fill").objectReferenceValue = fill;
            so.FindProperty("outline").objectReferenceValue = outline;
            so.FindProperty("label").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
            return c;
        }

        /// <summary>The track and its knob have a separate hit area between the label and the percentage.</summary>
        private static MenuControl Slider(Transform parent, MenuControlId id, float y, string name)
        {
            TextMeshProUGUI label = RowLabel(parent, name, y);
            RectTransform rt = Rect(parent, id.ToString(), new Vector2(327f, y), new Vector2(278f, 62f));
            RectTransform track = Img(rt, "Track", Vector2.zero, new Vector2(250f, 10f), roundSprite, TrackBg, 4f).rectTransform;
            Image fill = Img(track, "Fill", Vector2.zero, Vector2.zero, roundSprite, Gold, 4f);
            RectTransform fillRt = fill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0.8f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            RectTransform knob = Img(track, "Knob", Vector2.zero, new Vector2(28f, 28f), circleSprite, Cream, 1f).rectTransform;
            knob.anchorMin = new Vector2(0.8f, 0.5f);
            knob.anchorMax = new Vector2(0.8f, 0.5f);
            knob.anchoredPosition = Vector2.zero;
            TextMeshProUGUI value = Txt(rt, "Value", new Vector2(193f, 0f), new Vector2(90f, 40f), "80%", 24f, Grey, TextAlignmentOptions.Right, 0f, FontStyles.Normal);
            MenuControl c = rt.gameObject.AddComponent<MenuControl>();
            var so = new SerializedObject(c);
            so.FindProperty("id").enumValueIndex = (int)id;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("track").objectReferenceValue = track;
            so.FindProperty("trackFill").objectReferenceValue = fillRt;
            so.FindProperty("knob").objectReferenceValue = knob;
            so.FindProperty("valueLabel").objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return c;
        }

        private static TextMeshProUGUI RowLabel(Transform parent, string text, float y)
        {
            var label = Txt(parent, "Label_" + text.Replace(' ', '_'), new Vector2(20f, y), new Vector2(280f, 44f), text, 28f, Cream, TextAlignmentOptions.Left, 0f, FontStyles.Normal);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private static void Divider(Transform parent, Vector2 pos, float width, float alpha)
        {
            Img(parent, "Divider", pos, new Vector2(width, 2f), null, new Color(Gold.r, Gold.g, Gold.b, alpha), 1f);
            Image diamond = Img(parent, "Diamond", pos, new Vector2(12f, 12f), null, Gold, 1f);
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // ------------------------------------------------------------------ helpers

        private static Canvas MakeCanvas(GameObject go, Vector2 size)
        {
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * CanvasScale;
            return canvas;
        }

        private static GameObject Group(Transform parent, string name)
        {
            RectTransform rt = Rect(parent, name, Vector2.zero, Vector2.zero);
            return rt.gameObject;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image Img(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color color, float ppuMultiplier)
        {
            RectTransform rt = Rect(parent, name, pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = color;
            img.material = panelMaterial;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI Txt(Transform parent, string name, Vector2 pos, Vector2 size, string text, float fontSize,
            Color color, TextAlignmentOptions align, float spacing, FontStyles style)
        {
            RectTransform rt = Rect(parent, name, pos, size);
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSharedMaterial = textMaterial;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.characterSpacing = spacing;
            t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SavePrefab(GameObject root, string path)
        {
            BuilderUtil.EnsureFolder(PrefabDir);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            if (!ok || saved == null)
            {
                throw new System.InvalidOperationException($"Could not save {path}.");
            }
        }

        private static Color Hex(string rgb, float alpha)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out Color c);
            c.a = alpha;
            return c;
        }
    }
}
