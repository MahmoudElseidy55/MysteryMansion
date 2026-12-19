using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace CrystalQuest.Editor
{
    /// <summary>
    /// Central asset lookup used by all builder steps.
    /// - Configures TextureImporters (PPU per folder, UI nine-slice borders)
    /// - Slices spritesheet-characters-default.png from its XML atlas data
    ///   (the "Sprite Editor slicing" step, done reproducibly in code)
    /// - Registers the custom Tags / Layers / Sorting Layers in TagManager
    /// </summary>
    public static class AssetFinder
    {
        public const string PlayerFolder = "Assets/Art/Player";
        public const string EnemiesFolder = "Assets/Art/Enemies";
        public const string TilesFolder = "Assets/Art/Environment/Tiles";
        public const string BackgroundsFolder = "Assets/Art/Environment/Backgrounds";
        public const string FurnitureFolder = "Assets/Art/Environment/Furniture";
        public const string IconsFolder = "Assets/Art/Icons";
        public const string SheetsFolder = "Assets/Art/Spritesheets";
        public const string UiFolder = "Assets/Art/UI Elements";
        public const string FontsFolder = "Assets/Art/UI Elements/Fonts";
        public const string AnimationsFolder = "Assets/Art/Animations";
        public const string SfxFolder = "Assets/Audio/SFX";
        public const string MusicFolder = "Assets/Audio/Music";
        public const string AudioUiFolder = "Assets/Audio/UI";

        public const int GroundLayerIndex = 8;
        public const int PlayerLayerIndex = 9;
        public const int EnemyLayerIndex = 10;
        public const int InteractableLayerIndex = 11;

        private static readonly Dictionary<string, Sprite> Sprites =
            new Dictionary<string, Sprite>();

        public static Sprite SpriteByName(string name)
        {
            return Sprites.TryGetValue(name, out var sprite) ? sprite : null;
        }

        public static AudioClip LoadClip(string folder, string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/{name}");
        }

        public static Object LoadAt(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Object>(path);
        }

        // ------------------------------------------------------------------
        // Importers
        // ------------------------------------------------------------------
        public static void ConfigureImporters()
        {
            ConfigureFolder(PlayerFolder, 96f, SpriteImportMode.Single, false);
            foreach (string variant in new[] { "navy", "olive", "purple", "teal", "brown", "charcoal" })
                ConfigureFolder($"{PlayerFolder}/Variants/{variant}", 96f, SpriteImportMode.Single, false);
            ConfigureFolder(EnemiesFolder, 64f, SpriteImportMode.Single, false);
            ConfigureFolder(TilesFolder, 314f, SpriteImportMode.Single, false);
            ConfigureFolder(FurnitureFolder, 128f, SpriteImportMode.Single, false);
            ConfigureFolder(IconsFolder, 100f, SpriteImportMode.Single, false);
            ConfigureFolder(BackgroundsFolder, 64f, SpriteImportMode.Single, false);
            ConfigureFolder(UiFolder, 100f, SpriteImportMode.Single, true); // UI: nine-slice borders
            SliceCharactersSpritesheet();
            SliceInvestigatorAtlas();
            AssetDatabase.Refresh();
        }

        private static void ConfigureFolder(string folder, float ppu, SpriteImportMode mode, bool nineSlice)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                if (!path.StartsWith(folder)) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = mode;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;

                bool isButton = Path.GetFileNameWithoutExtension(path).StartsWith("button_");
                bool isPanel = Path.GetFileNameWithoutExtension(path).StartsWith("panel_");
                if (nineSlice && (isButton || isPanel))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    int w = tex != null ? tex.width : 64;
                    int h = tex != null ? tex.height : 64;
                    float border = Mathf.Max(2f, Mathf.Min(w, h) * (isPanel ? 0.12f : 0.28f));
                    importer.spriteBorder = new Vector4(border, border, border, border);
                }
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Reads spritesheet-characters-default.xml (TexturePacker format:
        /// x/y measured from the top-left corner) and writes the matching
        /// SpriteMetaData rects (Unity rects are measured from bottom-left).
        /// </summary>
        public static void SliceCharactersSpritesheet()
        {
            string pngPath = $"{SheetsFolder}/spritesheet-characters-default.png";
            string xmlPath = $"{SheetsFolder}/spritesheet-characters-default.xml";
            if (!File.Exists(xmlPath) || !File.Exists(pngPath)) return;

            var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer == null) return;
            var sheetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
            if (sheetTex == null) return;
            int sheetH = sheetTex.height;

            var doc = new System.Xml.XmlDocument();
            doc.Load(xmlPath);
            var rects = new List<SpriteRect>();
            foreach (System.Xml.XmlNode node in doc.DocumentElement.ChildNodes)
            {
                string name = node.Attributes["name"].Value;
                int x = int.Parse(node.Attributes["x"].Value);
                int y = int.Parse(node.Attributes["y"].Value);
                int w = int.Parse(node.Attributes["width"].Value);
                int h = int.Parse(node.Attributes["height"].Value);
                rects.Add(new SpriteRect
                {
                    name = name,
                    rect = new Rect(x, sheetH - y - h, w, h),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate(),
                });
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 128f;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            // Unity 2022.3 slicing API: ISpriteEditorDataProvider (the old
            // TextureImporter.spritesheet property is obsolete/removed).
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
            {
                Debug.LogWarning("[CrystalQuest] No sprite data provider for characters sheet, skipping slice.");
                return;
            }
            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(rects.ToArray());
            provider.Apply();
            importer.SaveAndReimport(); // regenerates the sliced sub-sprites
            Debug.Log($"[CrystalQuest] Sliced {rects.Count} sprites from characters spritesheet.");
        }

        /// <summary>
        /// Slices the Mystery Mansion investigator atlas (TexturePacker JSON:
        /// frame rects measured from the top-left) using the 2022.3
        /// ISpriteEditorDataProvider API. Center pivots are used so the
        /// sliced sprites drop in for the separate frame PNGs.
        /// </summary>
        public static void SliceInvestigatorAtlas()
        {
            string pngPath = $"{SheetsFolder}/investigator-atlas.png";
            string jsonPath = $"{SheetsFolder}/investigator-atlas.json";
            if (!File.Exists(jsonPath) || !File.Exists(pngPath)) return;

            var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer == null) return;
            var sheetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
            if (sheetTex == null) return;
            int sheetH = sheetTex.height;

            string json = File.ReadAllText(jsonPath);
            var matches = System.Text.RegularExpressions.Regex.Matches(json,
                "\"([a-z]+-(?:downleft|downright|upleft|upright|down|up|left|right)-\\d+)\"\\s*:\\s*\\{\\s*\"frame\"\\s*:\\s*\\{\\s*\"x\"\\s*:\\s*(\\d+)\\s*,\\s*\"y\"\\s*:\\s*(\\d+)\\s*,\\s*\"w\"\\s*:\\s*(\\d+)\\s*,\\s*\"h\"\\s*:\\s*(\\d+)");
            var rects = new List<SpriteRect>();
            foreach (System.Text.RegularExpressions.Match m in matches)
            {
                string name = m.Groups[1].Value;
                int x = int.Parse(m.Groups[2].Value);
                int y = int.Parse(m.Groups[3].Value);
                int w = int.Parse(m.Groups[4].Value);
                int h = int.Parse(m.Groups[5].Value);
                rects.Add(new SpriteRect
                {
                    name = name,
                    rect = new Rect(x, sheetH - y - h, w, h),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate(),
                });
            }
            if (rects.Count == 0) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 96f;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
            {
                Debug.LogWarning("[ShadowCase] No sprite data provider for investigator atlas, skipping slice.");
                return;
            }
            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(rects.ToArray());
            provider.Apply();
            importer.SaveAndReimport();
            Debug.Log($"[ShadowCase] Sliced {rects.Count} sprites from investigator atlas.");
        }

        // ------------------------------------------------------------------
        // Tags / layers / sorting layers (ProjectSettings/TagManager.asset)
        // ------------------------------------------------------------------
        public static void SetupTagsAndLayers()
        {
            var asset = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/TagManager.asset");
            if (asset == null)
            {
                Debug.LogWarning("[CrystalQuest] TagManager.asset not found, skipping tags/layers.");
                return;
            }
            var so = new SerializedObject(asset);

            // --- Tags ---
            // Unity 2022.3 TagManager serializes as "tags"/"layers"
            // (older versions used "m_Tags"/"m_Layers"); try both.
            var tags = so.FindProperty("tags") ?? so.FindProperty("m_Tags");
            if (tags != null)
            {
                EnsureTag(tags, "Player");
                EnsureTag(tags, "Enemy");
                EnsureTag(tags, "Coin");
                EnsureTag(tags, "Goal");
                EnsureTag(tags, "Hazard");
            }
            else
            {
                Debug.LogWarning("[CrystalQuest] TagManager tags property not found, skipping custom tags.");
            }

            // --- Layers (8..11) ---
            var layers = so.FindProperty("layers") ?? so.FindProperty("m_Layers");
            SetLayer(layers, GroundLayerIndex, "Ground");
            SetLayer(layers, PlayerLayerIndex, "Player");
            SetLayer(layers, EnemyLayerIndex, "Enemy");
            SetLayer(layers, InteractableLayerIndex, "Interactable");

            // --- Sorting Layers ---
            var sorting = so.FindProperty("m_SortingLayers");
            EnsureSortingLayer(sorting, "Background", 1001);
            EnsureSortingLayer(sorting, "Ground", 1002);
            EnsureSortingLayer(sorting, "Entities", 1003);
            EnsureSortingLayer(sorting, "Effects", 1004);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.delayCall += () => AssetDatabase.SaveAssets();
        }

        private static void EnsureTag(SerializedProperty tags, string tag)
        {
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
            int index = tags.arraySize++;
            tags.GetArrayElementAtIndex(index).stringValue = tag;
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            if (layers == null) return;
            if (index < layers.arraySize)
                layers.GetArrayElementAtIndex(index).stringValue = name;
        }

        private static void EnsureSortingLayer(SerializedProperty sorting, string name, int id)
        {
            for (int i = 0; i < sorting.arraySize; i++)
            {
                var el = sorting.GetArrayElementAtIndex(i);
                var nameProp = el.FindPropertyRelative("name");
                if (nameProp != null && nameProp.stringValue == name) return;
            }
            int index = sorting.arraySize++;
            var entry = sorting.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("name").stringValue = name;
            // Pick a unique non-zero id that does not collide with existing ones.
            int candidate = id;
            bool clash = true;
            while (clash)
            {
                clash = false;
                for (int i = 0; i < sorting.arraySize; i++)
                {
                    var idProp = sorting.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID");
                    if (idProp != null && idProp.intValue == candidate) { clash = true; candidate++; break; }
                }
            }
            entry.FindPropertyRelative("uniqueID").intValue = candidate;
            entry.FindPropertyRelative("locked").boolValue = false;
        }

        // ------------------------------------------------------------------
        // Sprite lookup (call after ConfigureImporters)
        // ------------------------------------------------------------------
        public static void BuildSpriteLookup()
        {
            Sprites.Clear();
            string[] folders = { PlayerFolder, EnemiesFolder, TilesFolder, BackgroundsFolder, UiFolder, FurnitureFolder, IconsFolder,
                $"{PlayerFolder}/Variants/navy", $"{PlayerFolder}/Variants/olive", $"{PlayerFolder}/Variants/purple",
                $"{PlayerFolder}/Variants/teal", $"{PlayerFolder}/Variants/brown", $"{PlayerFolder}/Variants/charcoal" };
            foreach (string folder in folders)
            {
                string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.StartsWith(folder)) continue;
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null) continue;
                    string key = Path.GetFileNameWithoutExtension(path);
                    if (!Sprites.ContainsKey(key))
                        Sprites[key] = sprite;
                }
            }

            // Sliced spritesheet sprites override the separate PNGs with the
            // same names (proves the spritesheet slicing is actually used).
            string sheetPath = $"{SheetsFolder}/spritesheet-characters-default.png";
            Object[] sheetAssets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            int sliced = 0;
            foreach (Object obj in sheetAssets)
            {
                if (obj is Sprite slicedSprite && obj.name.StartsWith("character_"))
                {
                    Sprites[slicedSprite.name] = slicedSprite;
                    sliced++;
                }
            }
            // Investigator atlas slices override the separate frame PNGs.
            string atlasPath = $"{SheetsFolder}/investigator-atlas.png";
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(atlasPath))
            {
                if (obj is Sprite atlasSprite
                    && (atlasSprite.name.StartsWith("idle-")
                        || atlasSprite.name.StartsWith("walk-")
                        || atlasSprite.name.StartsWith("inspect-")))
                {
                    Sprites[atlasSprite.name] = atlasSprite;
                    sliced++;
                }
            }

            Debug.Log($"[CrystalQuest] Sprite lookup ready: {Sprites.Count} sprites ({sliced} from sliced sheet).");
        }

        public static Sprite[] SpritesByName(params string[] names)
        {
            var result = new List<Sprite>();
            foreach (string name in names)
            {
                var sprite = SpriteByName(name);
                if (sprite != null) result.Add(sprite);
            }
            return result.ToArray();
        }
    }
}
