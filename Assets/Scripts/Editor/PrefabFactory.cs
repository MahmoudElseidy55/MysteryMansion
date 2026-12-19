using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Tilemaps;

namespace CrystalQuest.Editor
{
    /// <summary>
    /// Builds all mansion assets: material tiles, particle prefabs,
    /// the 4-direction Investigator AnimatorController (shared by the
    /// detective and the tinted suspects), entity prefabs and the baked
    /// Arabic TMP font (Georgia: ASCII + Arabic ranges).
    /// Sorting-layer IDs match AssetFinder registrations (1001..1004).
    /// </summary>
    public static class PrefabFactory
    {
        public static TMP_FontAsset UiFont { get; private set; }
        public static readonly Dictionary<string, Tile> Tiles = new Dictionary<string, Tile>();

        public static GameObject DetectivePrefab { get; private set; }
        public static readonly Dictionary<string, GameObject> NpcPrefabs = new Dictionary<string, GameObject>();
        public static GameObject ClueHotspotPrefab { get; private set; }
        public static GameObject AccuseDeskPrefab { get; private set; }
        public static GameObject SparkleBurstPrefab { get; private set; }
        public static GameObject CelebrationPrefab { get; private set; }
        public static GameObject DustMotesPrefab { get; private set; }
        public static GameObject FireplaceFlamePrefab { get; private set; }

        public const int SortBackground = 1001;
        public const int SortGround = 1002;
        public const int SortEntities = 1003;
        public const int SortEffects = 1004;

        private static readonly string[] NeededTiles =
        {
            "walnut-parquet", "limestone", "teal-damask", "walnut-wainscot", "foyer-diamonds",
        };

        public static void EnsureFolder(string path)
        {
            string[] parts = path.Replace('\\', '/').Split('/');
            string current = "";
            foreach (string part in parts)
            {
                string next = string.IsNullOrEmpty(current) ? part : current + "/" + part;
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, part);
                current = next;
            }
        }

        public static void SetSorting(Renderer renderer, int layerId, int order)
        {
            renderer.sortingLayerID = layerId;
            renderer.sortingOrder = order;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static SpriteRenderer AddSprite(GameObject parent, string spriteName,
            int sortingId, int order, Vector3 localPos, Vector3 localScale, string objectName = "Body")
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent.transform);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetFinder.SpriteByName(spriteName);
            SetSorting(sr, sortingId, order);
            return sr;
        }

        // ------------------------------------------------------------------
        // Arabic TMP font (Georgia baked with Arabic ranges)
        // ------------------------------------------------------------------
        public static void CreateFontAsset()
        {
            string fontPath = $"{AssetFinder.FontsFolder}/georgiab.ttf";
            var importer = AssetImporter.GetAtPath(fontPath);
            if (importer != null)
            {
                var so = new SerializedObject(importer);
                var prop = so.FindProperty("includeFontData");
                if (prop != null && !prop.boolValue)
                {
                    prop.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    importer.SaveAndReimport();
                }
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogWarning("[ShadowCase] Georgia font not found, using TMP default (Arabic may not render).");
                return;
            }

            string path = $"{AssetFinder.FontsFolder}/GeorgiaTMP.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null
                && existing.atlasTextures != null
                && existing.atlasTextures.Length > 0
                && existing.atlasTextures[0] != null
                && existing.atlasTextures[0].width > 0)
            {
                UiFont = existing;
                return;
            }
            if (existing != null)
                AssetDatabase.DeleteAsset(path);

            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                AssetDatabase.ImportPackage(
                    "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage",
                    false);
                AssetDatabase.Refresh();
            }

            try
            {
                UiFont = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA,
                    2048, 2048, AtlasPopulationMode.Dynamic);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[ShadowCase] TMP font creation failed ({ex.Message}), using TMP default font.");
                UiFont = null;
                return;
            }
            if (UiFont == null)
            {
                Debug.LogWarning("[ShadowCase] TMP font creation returned null, using TMP default.");
                return;
            }
            UiFont.name = "GeorgiaTMP";

            // Bake ASCII + Latin-1 + common punctuation into the 2048 atlas.
            var chars = new StringBuilder();
            for (int i = 32; i <= 126; i++) chars.Append((char)i);
            for (int cp = 0x00A0; cp <= 0x00FF; cp++) chars.Append((char)cp);
            for (int cp = 0x2013; cp <= 0x2014; cp++) chars.Append((char)cp);
            for (int cp = 0x2018; cp <= 0x201D; cp++) chars.Append((char)cp);
            chars.Append((char)0x2022); // bullet
            try
            {
                UiFont.TryAddCharacters(chars.ToString());
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[ShadowCase] TryAddCharacters partial failure: {ex.Message}");
            }

            AssetDatabase.CreateAsset(UiFont, path);
            if (UiFont.atlasTextures != null)
                foreach (var tex in UiFont.atlasTextures)
                    if (tex != null) AssetDatabase.AddObjectToAsset(tex, UiFont);
            if (UiFont.material != null)
                AssetDatabase.AddObjectToAsset(UiFont.material, UiFont);
            EditorUtility.SetDirty(UiFont);
            AssetDatabase.SaveAssets();
            Debug.Log("[ShadowCase] Created Arabic TMP font asset from Georgia.ttf");
        }

        // ------------------------------------------------------------------
        // Tiles (mansion floor / wall materials)
        // ------------------------------------------------------------------
        public static void CreateTileAssets()
        {
            string folder = $"{AssetFinder.TilesFolder}/TileAssets";
            EnsureFolder(folder);
            Tiles.Clear();
            foreach (string name in NeededTiles)
            {
                var sprite = AssetFinder.SpriteByName(name);
                if (sprite == null)
                {
                    Debug.LogWarning($"[ShadowCase] Tile sprite missing: {name}");
                    continue;
                }
                string path = $"{folder}/{name}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.Grid;
                    AssetDatabase.CreateAsset(tile, path);
                }
                Tiles[name] = tile;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[ShadowCase] Tile assets ready: {Tiles.Count}");
        }

        // ------------------------------------------------------------------
        // Animation clips + 4-direction controller
        // ------------------------------------------------------------------
        private static AnimationClip CreateClip(string subFolder, string clipName, Sprite[] frames, float fps, bool loop)
        {
            if (frames == null || frames.Length == 0) return null;
            string folder = $"{AssetFinder.AnimationsFolder}/{subFolder}";
            EnsureFolder(folder);
            string path = $"{folder}/{clipName}.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var clip = new AnimationClip { frameRate = fps, wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever };
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite",
            };
            var keyframes = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keyframes[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimatorController CreateController(string subFolder, string name)
        {
            string folder = $"{AssetFinder.AnimationsFolder}/{subFolder}";
            EnsureFolder(folder);
            string path = $"{folder}/{name}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        private static void DirConditions(AnimatorStateTransition t, int dx, int dy)
        {
            t.AddCondition(AnimatorConditionMode.Equals, dx, "DirX");
            t.AddCondition(AnimatorConditionMode.Equals, dy, "DirY");
        }

        /// <summary>
        /// One shared 4-direction controller for every character:
        /// Idle/Walk/Inspect x Down/Right/Up/Left, driven by
        /// Speed + DirX/DirY floats, Examine trigger (detective) and
        /// Talking bool (suspects use the Inspect clips as talk gesture).
        /// </summary>
        private static RuntimeAnimatorController CreateInvestigatorController(string variant = null)
        {
            string fp = string.IsNullOrEmpty(variant) ? "" : variant + "-";
            string animFolder = string.IsNullOrEmpty(variant) ? "Investigator" : $"Variants/{variant}";
            string controllerName = string.IsNullOrEmpty(variant) ? "InvestigatorController" : variant + "Controller";
            string[] dirNames = { "down", "right", "up", "left" };
            int[] dxs = { 0, 1, 0, -1 };
            int[] dys = { -1, 0, 1, 0 };
            string[] titleNames = { "Down", "Right", "Up", "Left" };

            var idleStates = new AnimatorState[4];
            var walkStates = new AnimatorState[4];
            var inspectStates = new AnimatorState[4];

            var controller = CreateController(animFolder, controllerName);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("DirX", AnimatorControllerParameterType.Float);
            controller.AddParameter("DirY", AnimatorControllerParameterType.Float);
            controller.AddParameter("Examine", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Talking", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            for (int d = 0; d < 4; d++)
            {
                string dn = dirNames[d];

                var idleClip = CreateClip(animFolder, $"{fp}idle-{dn}",
                    AssetFinder.SpritesByName($"{fp}idle-{dn}-00", $"{fp}idle-{dn}-01"), 2, true);
                var walkClip = CreateClip(animFolder, $"{fp}walk-{dn}",
                    AssetFinder.SpritesByName($"{fp}walk-{dn}-00", $"{fp}walk-{dn}-01", $"{fp}walk-{dn}-02", $"{fp}walk-{dn}-03"), 8, true);
                var inspectClip = CreateClip(animFolder, $"{fp}inspect-{dn}",
                    AssetFinder.SpritesByName($"{fp}inspect-{dn}-00", $"{fp}inspect-{dn}-01", $"{fp}inspect-{dn}-02", $"{fp}inspect-{dn}-03"), 5, true);

                idleStates[d] = sm.AddState("Idle" + titleNames[d]); idleStates[d].motion = idleClip;
                walkStates[d] = sm.AddState("Walk" + titleNames[d]); walkStates[d].motion = walkClip;
                inspectStates[d] = sm.AddState("Inspect" + titleNames[d]); inspectStates[d].motion = inspectClip;
            }
            sm.defaultState = idleStates[0];

            // Any-state transitions (order = priority): Inspect first.
            for (int d = 0; d < 4; d++)
            {
                var tExamine = sm.AddAnyStateTransition(inspectStates[d]);
                tExamine.hasExitTime = false; tExamine.hasFixedDuration = false; tExamine.duration = 0;
                tExamine.canTransitionToSelf = false;
                tExamine.AddCondition(AnimatorConditionMode.If, 0, "Examine");
                DirConditions(tExamine, dxs[d], dys[d]);

                var tTalk = sm.AddAnyStateTransition(inspectStates[d]);
                tTalk.hasExitTime = false; tTalk.hasFixedDuration = false; tTalk.duration = 0;
                tTalk.canTransitionToSelf = false;
                tTalk.AddCondition(AnimatorConditionMode.If, 0, "Talking");
                DirConditions(tTalk, dxs[d], dys[d]);
            }
            for (int d = 0; d < 4; d++)
            {
                var tWalk = sm.AddAnyStateTransition(walkStates[d]);
                tWalk.hasExitTime = false; tWalk.hasFixedDuration = false; tWalk.duration = 0.05f;
                tWalk.canTransitionToSelf = false;
                tWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
                DirConditions(tWalk, dxs[d], dys[d]);

                var tIdle = sm.AddAnyStateTransition(idleStates[d]);
                tIdle.hasExitTime = false; tIdle.hasFixedDuration = false; tIdle.duration = 0.05f;
                tIdle.canTransitionToSelf = false;
                tIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
                tIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
                DirConditions(tIdle, dxs[d], dys[d]);
            }

            // Inspect exits back to the matching Idle after the clip,
            // and only once Talking is off (suspects stay while talking).
            for (int d = 0; d < 4; d++)
            {
                var t = inspectStates[d].AddTransition(idleStates[d]);
                t.hasExitTime = true;
                t.exitTime = 0.85f;
                t.hasFixedDuration = false;
                t.duration = 0f;
                t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
            }

            return controller;
        }

        // ------------------------------------------------------------------
        // Particles
        // ------------------------------------------------------------------
        private static Gradient MakeGradient(Color color)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        private static Material softParticleMaterial;

        /// <summary>Soft round sprite texture + material for particle renderers
        /// (without it the player build shows magenta squares).</summary>
        private static Material GetSoftDotMaterial()
        {
            if (softParticleMaterial != null) return softParticleMaterial;
            string folder = "Assets/Art/Effects";
            EnsureFolder(folder);
            string texPath = folder + "/soft_dot.png";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = x - 31.5f, dy = y - 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 31.5f;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
                tex.Apply();
                string fullPath = Path.Combine(Directory.GetCurrentDirectory(), texPath);
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            string matPath = folder + "/SoftParticle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var shader = Shader.Find("Sprites/Default");
                mat = new Material(shader) { name = "SoftParticle" };
                mat.mainTexture = tex;
                AssetDatabase.CreateAsset(mat, matPath);
            }
            softParticleMaterial = mat;
            return mat;
        }

        private static ParticleSystem ConfigureBurst(GameObject root, Color color, int count,
            float startSpeed, float size, float gravity, float lifetime)
        {
            var ps = root.GetComponent<ParticleSystem>();
            if (ps == null) ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.4f, startSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = MakeGradient(color);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.material = GetSoftDotMaterial();
                SetSorting(renderer, SortEffects, 10);
            }
            return ps;
        }

        private static GameObject CreateBurstPrefab(string name, Color color, int count,
            float speed, float size, float gravity, float lifetime = 0.7f)
        {
            var root = new GameObject(name);
            ConfigureBurst(root, color, count, speed, size, gravity, lifetime);
            root.AddComponent<OneShotParticles>();
            return SavePrefab(root, $"Assets/Prefabs/Effects/{name}.prefab");
        }

        private static void CreateParticlePrefabs()
        {
            SparkleBurstPrefab = CreateBurstPrefab("SparkleBurst", new Color(1f, 0.88f, 0.35f), 18, 3.5f, 0.13f, 0.5f);

            var celebration = new GameObject("CelebrationBurst");
            ConfigureBurst(celebration, new Color(1f, 0.35f, 0.45f), 18, 6f, 0.15f, 0.9f, 0.9f);
            var extra1 = new GameObject("Blue"); extra1.transform.SetParent(celebration.transform);
            ConfigureBurst(extra1, new Color(0.35f, 0.65f, 1f), 18, 6f, 0.15f, 0.9f, 0.9f);
            var extra2 = new GameObject("Gold"); extra2.transform.SetParent(celebration.transform);
            ConfigureBurst(extra2, new Color(1f, 0.85f, 0.3f), 18, 6f, 0.15f, 0.9f, 0.9f);
            foreach (var ps in celebration.GetComponentsInChildren<ParticleSystem>())
            {
                var mainModule = ps.main;
                mainModule.useUnscaledTime = true;
            }
            celebration.AddComponent<OneShotParticles>();
            CelebrationPrefab = SavePrefab(celebration, "Assets/Prefabs/Effects/CelebrationBurst.prefab");

            var dust = new GameObject("DustMotes");
            var dps = dust.AddComponent<ParticleSystem>();
            var dmain = dps.main;
            dmain.loop = true; dmain.playOnAwake = true; dmain.duration = 6f;
            dmain.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            dmain.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            dmain.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            dmain.startColor = MakeGradient(new Color(0.95f, 0.9f, 0.75f));
            dmain.gravityModifier = 0f;
            var demission = dps.emission; demission.rateOverTime = 4f;
            var dshape = dps.shape; dshape.enabled = true;
            dshape.shapeType = ParticleSystemShapeType.Box;
            dshape.scale = new Vector3(14f, 5f, 0.5f);
            var drenderer = dps.GetComponent<ParticleSystemRenderer>();
            if (drenderer != null) { drenderer.renderMode = ParticleSystemRenderMode.Billboard; drenderer.material = GetSoftDotMaterial(); SetSorting(drenderer, SortEffects, 9); }
            DustMotesPrefab = SavePrefab(dust, "Assets/Prefabs/Effects/DustMotes.prefab");

            var fire = new GameObject("FireplaceFlame");
            var fps = fire.AddComponent<ParticleSystem>();
            var fmain = fps.main;
            fmain.loop = true; fmain.playOnAwake = true; fmain.duration = 3f;
            fmain.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            fmain.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            fmain.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            fmain.startColor = MakeGradient(new Color(1f, 0.55f, 0.15f));
            fmain.gravityModifier = -0.15f;
            var femission = fps.emission; femission.rateOverTime = 26f;
            var fshape = fps.shape; fshape.enabled = true;
            fshape.shapeType = ParticleSystemShapeType.Circle; fshape.radius = 0.35f;
            var fvel = fps.velocityOverLifetime; fvel.enabled = true;
            fvel.y = new ParticleSystem.MinMaxCurve(1.6f);
            var frenderer = fps.GetComponent<ParticleSystemRenderer>();
            if (frenderer != null) { frenderer.renderMode = ParticleSystemRenderMode.Billboard; frenderer.material = GetSoftDotMaterial(); SetSorting(frenderer, SortEffects, 9); }
            FireplaceFlamePrefab = SavePrefab(fire, "Assets/Prefabs/Effects/FireplaceFlame.prefab");
        }

        // ------------------------------------------------------------------
        // Entity prefabs
        // ------------------------------------------------------------------
        private static GameObject CreateDetectivePrefab(RuntimeAnimatorController controller)
        {
            var root = new GameObject("Detective");
            root.tag = "Player";
            root.layer = AssetFinder.PlayerLayerIndex;

            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(0.6f, 0.5f);
            capsule.offset = new Vector2(0f, -0.35f);

            var body = AddSprite(root, "idle-down-00", SortEntities, 0, Vector3.zero, Vector3.one);
            var animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(root.transform);
            lightGo.transform.localPosition = new Vector3(0f, 0.2f, -0.5f);
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.88f, 0.65f);
            light.intensity = 0.5f;
            light.pointLightInnerRadius = 0.7f;
            light.pointLightOuterRadius = 3.2f;

            root.AddComponent<DetectiveController>();
            return SavePrefab(root, "Assets/Prefabs/Player/Detective.prefab");
        }

        private static GameObject CreateNpcPrefab(string variant, RuntimeAnimatorController controller)
        {
            var root = new GameObject("Suspect");
            root.layer = AssetFinder.InteractableLayerIndex;

            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var solid = root.AddComponent<BoxCollider2D>();
            solid.size = new Vector2(0.6f, 0.5f);
            solid.offset = new Vector2(0f, -0.35f);

            var zone = new GameObject("InteractZone");
            zone.transform.SetParent(root.transform);
            zone.layer = AssetFinder.InteractableLayerIndex;
            var zoneCol = zone.AddComponent<BoxCollider2D>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector2(2.0f, 2.0f);

            var body = AddSprite(root, $"{variant}-idle-down-00", SortEntities, 0, Vector3.zero, Vector3.one);
            var animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            root.AddComponent<NPCSuspect>();
            string prefabName = char.ToUpper(variant[0]) + variant.Substring(1) + "Suspect";
            return SavePrefab(root, $"Assets/Prefabs/Characters/{prefabName}.prefab");
        }

        private static GameObject CreateClueHotspotPrefab()
        {
            var root = new GameObject("ClueHotspot");
            root.layer = AssetFinder.InteractableLayerIndex;

            var zone = new GameObject("InteractZone");
            zone.transform.SetParent(root.transform);
            zone.layer = AssetFinder.InteractableLayerIndex;
            var zoneCol = zone.AddComponent<BoxCollider2D>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector2(2.0f, 2.0f);

            // Floating magnifier marker (Interface/icons/investigate).
            AddSprite(root, "investigate", SortEntities, 5, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.55f, 1f), "Visual");

            var clue = root.AddComponent<ClueHotspot>();
            clue.sparkleParticlesPrefab = SparkleBurstPrefab;
            return SavePrefab(root, "Assets/Prefabs/Environment/ClueHotspot.prefab");
        }

        private static GameObject CreateAccuseDeskPrefab()
        {
            var root = new GameObject("AccuseDesk");
            root.layer = AssetFinder.InteractableLayerIndex;

            var solid = root.AddComponent<BoxCollider2D>();
            solid.size = new Vector2(2.3f, 1.1f);
            solid.offset = new Vector2(0f, -0.55f);

            var zone = new GameObject("InteractZone");
            zone.transform.SetParent(root.transform);
            zone.layer = AssetFinder.InteractableLayerIndex;
            var zoneCol = zone.AddComponent<BoxCollider2D>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector2(3.2f, 2.6f);
            zoneCol.offset = new Vector2(0f, -0.4f);

            // Writing desk (350x320 at PPU128 ≈ 2.7x2.5 units at scale 0.95)
            // with a floating key marker above it.
            AddSprite(root, "writing-desk", SortEntities, 0, Vector3.zero, new Vector3(0.95f, 0.95f, 1f), "DeskVisual");
            AddSprite(root, "key", SortEntities, 6, new Vector3(0f, 1.55f, 0f), new Vector3(0.5f, 0.5f, 1f), "Marker");

            root.AddComponent<AccuseDesk>();
            return SavePrefab(root, "Assets/Prefabs/Environment/AccuseDesk.prefab");
        }

        // ------------------------------------------------------------------
        public static Texture2D CursorTexture { get; private set; }

        /// <summary>Downscales the investigate icon to a 32x32 cursor texture
        /// (Windows hardware cursors reject larger textures silently).</summary>
        private static void CreateCursorTexture()
        {
            string folder = "Assets/Art/Effects";
            EnsureFolder(folder);
            string texPath = folder + "/cursor_magnifier.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (existing != null) { CursorTexture = existing; return; }

            string srcPath = Path.Combine(Directory.GetCurrentDirectory(), "Assets/Art/Icons/investigate.png");
            if (!File.Exists(srcPath))
            {
                Debug.LogWarning("[ShadowCase] investigate icon not found for cursor texture.");
                return;
            }

            var srcTex = new Texture2D(2, 2);
            srcTex.LoadImage(File.ReadAllBytes(srcPath));

            const int size = 32;
            var dst = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = (x + 0.5f) * srcTex.width / size - 0.5f;
                float fy = (y + 0.5f) * srcTex.height / size - 0.5f;
                dst.SetPixel(x, y, SampleBilinear(srcTex, fx, fy));
            }
            dst.Apply();

            File.WriteAllBytes(
                Path.Combine(Directory.GetCurrentDirectory(), texPath),
                dst.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            CursorTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Debug.Log("[ShadowCase] Created 32x32 magnifier cursor texture.");
        }

        private static Color SampleBilinear(Texture2D tex, float fx, float fy)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, tex.height - 1);
            int x1 = Mathf.Min(x0 + 1, tex.width - 1);
            int y1 = Mathf.Min(y0 + 1, tex.height - 1);
            float tx = Mathf.Clamp01(fx - x0);
            float ty = Mathf.Clamp01(fy - y0);
            Color c00 = tex.GetPixel(x0, y0), c10 = tex.GetPixel(x1, y0);
            Color c01 = tex.GetPixel(x0, y1), c11 = tex.GetPixel(x1, y1);
            return Color.Lerp(Color.Lerp(c00, c10, tx), Color.Lerp(c01, c11, tx), ty);
        }

        public static void BuildAll()
        {
            CreateCursorTexture();
            CreateFontAsset();
            CreateTileAssets();
            CreateParticlePrefabs();

            DetectivePrefab = CreateDetectivePrefab(CreateInvestigatorController(null));
            NpcPrefabs.Clear();
            foreach (string variant in new[] { "navy", "olive", "purple", "teal", "brown", "charcoal" })
                NpcPrefabs[variant] = CreateNpcPrefab(variant, CreateInvestigatorController(variant));
            ClueHotspotPrefab = CreateClueHotspotPrefab();
            AccuseDeskPrefab = CreateAccuseDeskPrefab();

            AssetDatabase.SaveAssets();
            Debug.Log("[ShadowCase] Mansion prefabs + directional animator + particles built.");
        }
    }
}
