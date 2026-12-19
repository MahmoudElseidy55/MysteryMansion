using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace CrystalQuest.Editor
{
    /// <summary>
    /// Builds the three scenes (MainMenu / Case1 / Case2) in Arabic:
    /// top-down mansion rooms from Mystery Mansion materials, solid
    /// furniture, tinted suspects with dialogues, clue hotspots,
    /// 2D lamplight/fire lighting, dust particles and the full case UI
    /// (briefing, dialogue, evidence, accusation, solved/failed, pause)
    /// using the pack's panel/button artwork and Tahoma Arabic font.
    /// </summary>
    public static class SceneFactory
    {
        private static TMPro.TMP_FontAsset Font => PrefabFactory.UiFont;

        private class Managers
        {
            public CaseManager Case;
            public AudioManager Audio;
            public UIManager Ui;
        }

        // ------------------------------------------------------------------
        // Audio
        // ------------------------------------------------------------------
        private static AudioManager CreateAudioManager()
        {
            var go = new GameObject("AudioManager");
            var audio = go.AddComponent<AudioManager>();
            audio.pickupSfx = AssetFinder.LoadClip(AssetFinder.SfxFolder, "sfx_gem.ogg");
            audio.talkSfx = AssetFinder.LoadClip(AssetFinder.SfxFolder, "sfx_select.ogg");
            audio.doorSfx = AssetFinder.LoadClip(AssetFinder.SfxFolder, "sfx_bump.ogg");
            audio.pageSfx = AssetFinder.LoadClip(AssetFinder.SfxFolder, "sfx_magic.ogg");
            audio.uiClickSfx = AssetFinder.LoadClip(AssetFinder.AudioUiFolder, "click.ogg");
            audio.winSfx = AssetFinder.LoadClip(AssetFinder.AudioUiFolder, "win_jingle.wav");
            audio.loseSfx = AssetFinder.LoadClip(AssetFinder.AudioUiFolder, "lose_jingle.wav");
            return audio;
        }

        private static Managers CreateCaseManagers(string title, string briefing, string solution,
            string[] hints, string nextScene, AudioClip music, int totalClues = 5)
        {
            var caseGo = new GameObject("CaseManager");
            var cm = caseGo.AddComponent<CaseManager>();
            cm.caseTitle = title;
            cm.briefingText = briefing;
            cm.solutionSuspect = solution;
            cm.hints = hints;
            cm.totalClues = totalClues;
            cm.nextSceneName = nextScene;
            cm.ambientMusic = music;
            cm.celebrationParticlesPrefab = PrefabFactory.CelebrationPrefab;

            var audio = CreateAudioManager();
            var uiGo = new GameObject("UIManager");
            var ui = uiGo.AddComponent<UIManager>();
            return new Managers { Case = cm, Audio = audio, Ui = ui };
        }

        // ------------------------------------------------------------------
        // UI helpers (Mystery Mansion panel/button art, Arabic RTL texts)
        // ------------------------------------------------------------------
        private static GameObject CreateCanvas()
        {
            var root = new GameObject("Canvas");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            return root;
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            var rt = MakeRect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, string text,
            float fontSize, Color color, Vector2 pos, Vector2 size, bool wrap = false,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            bool autoSize = false, float minSize = 16f)
        {
            var rt = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) tmp.font = Font;
            tmp.text = ArabicShaper.Shape(text);
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableWordWrapping = wrap;
            tmp.isRightToLeftText = false; // English LTR
            if (autoSize)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = minSize;
                tmp.fontSizeMax = fontSize;
            }
            // (No outline: TMP material is not ready at build time and crashes the builder.)
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button MakeButton(Transform parent, string name, string label,
            Vector2 pos, Vector2 size, string spriteName = "button-default", float fontSize = 24)
        {
            var rt = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetFinder.SpriteByName(spriteName);
            img.type = Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;

            var textRt = Stretch(rt, "Label");
            var tmp = textRt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) tmp.font = Font;
            tmp.text = ArabicShaper.Shape(label);
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.isRightToLeftText = false;
            tmp.raycastTarget = false;
            return button;
        }

        private static GameObject MakeOverlayPanel(Transform canvasParent, string name, string title)
        {
            var panel = Stretch(canvasParent, name).gameObject;
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.01f, 0.01f, 0.03f, 0.72f);

            var cardRt = MakeRect(panel.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(780, 620));
            var card = cardRt.gameObject.AddComponent<Image>();
            card.sprite = AssetFinder.SpriteByName("panel-dark");
            card.type = Image.Type.Sliced;
            card.color = Color.white;

            MakeText(panel.transform, "Title", title, 38, new Color(1f, 0.84f, 0.42f),
                new Vector2(0, 225), new Vector2(760, 70));
            panel.SetActive(false);
            return panel;
        }

        private static TextMeshProUGUI PanelTitle(GameObject panel)
        {
            return panel.transform.Find("Title").GetComponent<TextMeshProUGUI>();
        }

        private static void BuildCaseUI(Managers managers, string[] suspects, string caseTitle, bool isFinal)
        {
            var canvas = CreateCanvas();
            var ui = managers.Ui;
            var white85 = new Color(0.93f, 0.87f, 0.72f, 0.95f); // dim parchment body text (noir mood)

            // --- HUD (stretched RectTransform root so anchors resolve correctly) ---
            var hud = Stretch(canvas.transform, "HUD").gameObject;

            var title = MakeText(hud.transform, "CaseTitle", caseTitle, 28, white85,
                new Vector2(24, -40), new Vector2(760, 52), false, TextAlignmentOptions.Right);
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0f, 1f); tRt.anchorMax = new Vector2(0f, 1f);
            tRt.pivot = new Vector2(0f, 0.5f); tRt.anchoredPosition = new Vector2(24, -40);
            ui.caseTitleText = title;

            var ev = MakeText(hud.transform, "EvidenceText", "Evidence: 0 / 5", 24,
                new Color(1f, 0.9f, 0.55f), new Vector2(24, -92), new Vector2(400, 44), false, TextAlignmentOptions.Right);
            var eRt = ev.rectTransform;
            eRt.anchorMin = new Vector2(0f, 1f); eRt.anchorMax = new Vector2(0f, 1f);
            eRt.pivot = new Vector2(0f, 0.5f); eRt.anchoredPosition = new Vector2(24, -92);
            ui.evidenceText = ev;

            var hintBtn = MakeButton(hud.transform, "HintButton", "Hint", new Vector2(-330, -48), new Vector2(180, 60));
            var hRt = hintBtn.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(1f, 1f); hRt.anchorMax = new Vector2(1f, 1f); hRt.anchoredPosition = new Vector2(-330, -48);
            ui.hintButton = hintBtn;

            var evidBtn = MakeButton(hud.transform, "EvidenceButton", "Evidence", new Vector2(-160, -48), new Vector2(180, 60));
            var evRt = evidBtn.GetComponent<RectTransform>();
            evRt.anchorMin = new Vector2(1f, 1f); evRt.anchorMax = new Vector2(1f, 1f); evRt.anchoredPosition = new Vector2(-160, -48);
            ui.evidenceButton = evidBtn;

            var pauseBtn = MakeButton(hud.transform, "PauseButton", "II", new Vector2(-52, -48), new Vector2(58, 58));
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f); pRt.anchorMax = new Vector2(1f, 1f); pRt.anchoredPosition = new Vector2(-52, -48);
            pauseBtn.GetComponentInChildren<TextMeshProUGUI>().isRightToLeftText = false;
            ui.pauseButton = pauseBtn;

            ui.bannerText = MakeText(canvas.transform, "BannerText", "", 24,
                new Color(1f, 0.95f, 0.6f), new Vector2(0, 330), new Vector2(1400, 80), wrap: true);
            var bRt = ui.bannerText.rectTransform;
            bRt.anchorMin = new Vector2(0.5f, 0f); bRt.anchorMax = new Vector2(0.5f, 0f); bRt.anchoredPosition = new Vector2(0, 330);

            ui.promptText = MakeText(canvas.transform, "PromptText", "", 24,
                new Color(1f, 0.95f, 0.55f), new Vector2(0, 215), new Vector2(800, 52));
            var prRt = ui.promptText.rectTransform;
            prRt.anchorMin = new Vector2(0.5f, 0f); prRt.anchorMax = new Vector2(0.5f, 0f); prRt.anchoredPosition = new Vector2(0, 215);

            // --- Briefing ---
            var briefing = MakeOverlayPanel(canvas.transform, "BriefingPanel", caseTitle);
            ui.briefingPanel = briefing;
            ui.briefingTitleText = PanelTitle(briefing);
            ui.briefingTitleText.fontSize = 38;
            var bCard = briefing.transform.Find("Card").GetComponent<RectTransform>();
            bCard.sizeDelta = new Vector2(860, 680);
            ui.briefingBodyText = MakeText(briefing.transform, "BriefingBody", "", 24, white85,
                new Vector2(0, -70), new Vector2(740, 300), wrap: true, TextAlignmentOptions.TopLeft,
                autoSize: true, minSize: 16);
            ui.startInvestigationButton = MakeButton(briefing.transform, "StartButton", "Start Investigating",
                new Vector2(0, -235), new Vector2(380, 72));

            // --- Dialogue (bottom bar using the pack panel art) ---
            var dialogue = MakeRect(canvas.transform, "DialoguePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 105), new Vector2(1750, 215)).gameObject;
            var dBg = dialogue.AddComponent<Image>();
            dBg.sprite = AssetFinder.SpriteByName("panel-dark");
            dBg.type = Image.Type.Sliced;
            dBg.color = Color.white;
            ui.dialoguePanel = dialogue;
            ui.speakerNameText = MakeText(dialogue.transform, "Speaker", "", 30,
                new Color(1f, 0.85f, 0.45f), new Vector2(620, 68), new Vector2(520, 44), false, TextAlignmentOptions.Left);
            var spRt = ui.speakerNameText.rectTransform;
            spRt.anchorMin = new Vector2(0f, 0.5f); spRt.anchorMax = new Vector2(0f, 0.5f);
            spRt.pivot = new Vector2(0f, 0.5f); spRt.anchoredPosition = new Vector2(40, 68);
            ui.dialogueBodyText = MakeText(dialogue.transform, "DialogueBody", "", 26, white85,
                new Vector2(120, -22), new Vector2(1350, 110), wrap: true, TextAlignmentOptions.TopLeft,
                autoSize: true, minSize: 18);
            ui.dialogueNextButton = MakeButton(dialogue.transform, "NextButton", "Next",
                new Vector2(-680, -52), new Vector2(240, 62));
            dialogue.SetActive(false);

            // --- Evidence list ---
            var evidence = MakeOverlayPanel(canvas.transform, "EvidencePanel", "Evidence Collected");
            ui.evidencePanel = evidence;
            var eCard = evidence.transform.Find("Card").GetComponent<RectTransform>();
            eCard.sizeDelta = new Vector2(840, 680);
            ui.evidenceBodyText = MakeText(evidence.transform, "EvidenceBody", "", 22, white85,
                new Vector2(0, -25), new Vector2(720, 380), wrap: true, TextAlignmentOptions.TopLeft,
                autoSize: true, minSize: 14);
            ui.evidenceCloseButton = MakeButton(evidence.transform, "CloseButton", "Close",
                new Vector2(0, -255), new Vector2(280, 64));

            // --- Accusation ---
            var accuse = MakeOverlayPanel(canvas.transform, "AccusePanel", "Make Your Accusation");
            ui.accusePanel = accuse;
            ui.accuseSubtitleText = MakeText(accuse.transform, "AccuseSubtitle", "", 24,
                new Color(1f, 0.9f, 0.7f), new Vector2(0, 135), new Vector2(660, 70), wrap: true,
                autoSize: true, minSize: 16);
            ui.accuseSuspectNames = suspects;
            ui.accuseButtons = new Button[suspects.Length];
            float accuseStartY = suspects.Length >= 5 ? 62f : suspects.Length == 4 ? 55f : 45f;
            float accuseStep = suspects.Length >= 5 ? 66f : suspects.Length == 4 ? 76f : 87f;
            float accuseBtnH = suspects.Length >= 5 ? 56f : 68f;
            for (int i = 0; i < suspects.Length; i++)
            {
                ui.accuseButtons[i] = MakeButton(accuse.transform, "Accuse_" + i, suspects[i],
                    new Vector2(0, accuseStartY - i * accuseStep), new Vector2(380, accuseBtnH), "button-default", 28);
            }
            float accuseCancelY = Mathf.Max(-262f, accuseStartY - suspects.Length * accuseStep - 38f);
            ui.accuseCancelButton = MakeButton(accuse.transform, "CancelButton", "Not Yet",
                new Vector2(0, accuseCancelY), new Vector2(260, 58));

            // --- Solved ---
            var solved = MakeOverlayPanel(canvas.transform, "SolvedPanel", "Crime Solved!");
            ui.solvedPanel = solved;
            ui.solvedStatsText = MakeText(solved.transform, "SolvedStats", "", 24, white85,
                new Vector2(0, 130), new Vector2(640, 100), wrap: true, autoSize: true, minSize: 16);
            ui.nextCaseButton = MakeButton(solved.transform, "NextCaseButton", "Next Crime",
                new Vector2(0, 10), new Vector2(340, 68));
            ui.replaySolvedButton = MakeButton(solved.transform, "ReplayButton", "Replay Crime",
                new Vector2(0, -62), new Vector2(340, 64));
            ui.solvedMenuButton = MakeButton(solved.transform, "MenuButton", "Main Menu",
                new Vector2(0, -142), new Vector2(340, 64));

            // --- Failed ---
            var failed = MakeOverlayPanel(canvas.transform, "FailedPanel", "Wrong Accusation!");
            ui.failedPanel = failed;
            ui.failedBodyText = MakeText(failed.transform, "FailedBody", "", 24, white85,
                new Vector2(0, 105), new Vector2(620, 140), wrap: true, autoSize: true, minSize: 16);
            ui.failedRetryButton = MakeButton(failed.transform, "RetryButton", "Reopen Crime",
                new Vector2(0, -45), new Vector2(360, 68));
            ui.failedMenuButton = MakeButton(failed.transform, "MenuButton", "Main Menu",
                new Vector2(0, -128), new Vector2(340, 64));

            // --- Pause ---
            var pause = MakeOverlayPanel(canvas.transform, "PausePanel", "Paused");
            ui.pausePanel = pause;
            ui.resumeButton = MakeButton(pause.transform, "ResumeButton", "Resume", new Vector2(0, 60), new Vector2(340, 70));
            ui.restartButton = MakeButton(pause.transform, "RestartButton", "Replay Crime", new Vector2(0, -32), new Vector2(340, 70));
            ui.pauseMenuButton = MakeButton(pause.transform, "MenuButton", "Main Menu", new Vector2(0, -124), new Vector2(340, 70));

            if (isFinal && ui.nextCaseButton != null)
                ui.nextCaseButton.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // World helpers (top-down room)
        // ------------------------------------------------------------------
        private static GameObject Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent);
            return go;
        }

        private static int YOrder(float baseY)
        {
            return -Mathf.RoundToInt(baseY * 10f);
        }

        private static SpriteRenderer AddSpriteG(Transform parent, string spriteName,
            float x, float y, float scaleX, float scaleY, int sortingId, int order,
            Color? color = null)
        {
            var go = new GameObject(spriteName);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetFinder.SpriteByName(spriteName);
            if (color.HasValue) sr.color = color.Value;
            PrefabFactory.SetSorting(sr, sortingId, order);
            return sr;
        }

        private static Light2D AddLight(Transform parent, Vector3 pos, Color color,
            float intensity, float inner, float outer, string name = "LampLight")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = inner;
            light.pointLightOuterRadius = outer;
            return light;
        }

        private static void AddGlobalLight(Color color, float intensity)
        {
            var go = new GameObject("GlobalLight");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
        }

        private static void BuildRoomShell(string floorTile)
        {
            // North wall band (decorative tilemap, no collider):
            // lower wainscot row + upper damask wallpaper rows.
            var decorGrid = new GameObject("WallDecor");
            var dGrid = decorGrid.AddComponent<Grid>();
            dGrid.cellSize = Vector3.one;
            var decorGo = new GameObject("Walls");
            decorGo.transform.SetParent(decorGrid.transform);
            var decorMap = decorGo.AddComponent<Tilemap>();
            var decorRenderer = decorGo.AddComponent<TilemapRenderer>();
            PrefabFactory.SetSorting(decorRenderer, PrefabFactory.SortBackground, -9);
            // Walls extend past the play bounds so the room fills the whole
            // camera view (no empty black bars at the screen sides). The
            // columns at x=0 / x=17 stay as interior pillars.
            for (int x = -3; x <= 20; x++)
            {
                decorMap.SetTile(new Vector3Int(x, 9, 0), PrefabFactory.Tiles["walnut-wainscot"]);
                decorMap.SetTile(new Vector3Int(x, 10, 0), PrefabFactory.Tiles["teal-damask"]);
                decorMap.SetTile(new Vector3Int(x, 11, 0), PrefabFactory.Tiles["teal-damask"]);
            }
            for (int y = 1; y <= 8; y++)
            {
                decorMap.SetTile(new Vector3Int(0, y, 0), PrefabFactory.Tiles["walnut-wainscot"]);
                decorMap.SetTile(new Vector3Int(17, y, 0), PrefabFactory.Tiles["walnut-wainscot"]);
            }

            // Floor tilemap is VISUAL ONLY in this top-down game: a tile
            // collider here would embed the detective inside the floor grid
            // and jam his movement. Room bounds are enforced by the
            // DetectiveController clamp; furniture has its own colliders.
            var gridRoot = new GameObject("Grid");
            var grid = gridRoot.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(gridRoot.transform);
            groundGo.layer = AssetFinder.GroundLayerIndex;
            groundGo.tag = "Ground";
            var tilemap = groundGo.AddComponent<Tilemap>();
            var renderer = groundGo.AddComponent<TilemapRenderer>();
            PrefabFactory.SetSorting(renderer, PrefabFactory.SortGround, 0);
            for (int x = -3; x <= 20; x++)
                for (int y = -1; y <= 9; y++)
                    tilemap.SetTile(new Vector3Int(x, y, 0), PrefabFactory.Tiles[floorTile]);
        }

        private static void Furniture(string spriteName, float x, float y, float scale,
            float colliderW, float colliderH, float colliderOffY, Transform parent, Color? tint = null)
        {
            var go = new GameObject(spriteName);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetFinder.SpriteByName(spriteName);
            if (tint.HasValue) sr.color = tint.Value;
            float halfH = sr.sprite != null ? (sr.sprite.texture.height / 128f) * scale * 0.5f : 1f;
            PrefabFactory.SetSorting(sr, PrefabFactory.SortEntities, YOrder(y - halfH));
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(colliderW, colliderH);
            col.offset = new Vector2(0f, colliderOffY);
        }

        private static void Rug(float x, float y, float sx, float sy)
        {
            var sr = AddSpriteG(null, "burgundy-carpet", x, y, sx, sy, PrefabFactory.SortGround, 1);
            sr.transform.localScale = new Vector3(sx * 314f / 128f / 2.45f * 2.45f, sy * 314f / 128f, 1f);
            // burgundy-carpet is a 314px tile texture (PPU 128 on the
            // Furniture import): scale chosen so it covers a rug area.
            sr.transform.localScale = new Vector3(sx, sy, 1f);
        }

        private static GameObject Place(GameObject prefab, float x, float y, Transform parent, string instanceName = null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = new Vector3(x, y, 0f);
            if (!string.IsNullOrEmpty(instanceName)) instance.name = instanceName;
            return instance;
        }

        private static void PlaceNpc(string variant, string suspectName, float x, float y,
            string[] lines, string[] afterLines, string requiredClue, Transform parent)
        {
            var instance = Place(PrefabFactory.NpcPrefabs[variant], x, y, parent, suspectName);
            var npc = instance.GetComponent<NPCSuspect>();
            npc.suspectName = suspectName;
            npc.dialogueLines = lines;
            npc.dialogueAfterClue = afterLines;
            npc.requiredClueName = requiredClue;

            var body = instance.GetComponentInChildren<SpriteRenderer>();
            if (body != null)
                body.sortingOrder = YOrder(y - 0.55f);
        }

        private static void PlaceClue(string clueName, string description,
            string markerSprite, float x, float y, Transform parent)
        {
            var instance = Place(PrefabFactory.ClueHotspotPrefab, x, y, parent, clueName);
            var clue = instance.GetComponent<ClueHotspot>();
            clue.clueName = clueName;
            clue.clueDescription = description;

            var visual = instance.transform.Find("Visual");
            if (visual != null)
            {
                var sr = visual.GetComponent<SpriteRenderer>();
                sr.sprite = AssetFinder.SpriteByName(markerSprite);
                sr.sortingOrder = YOrder(y - 0.55f) + 2;
            }
        }

        private static void PlaceDetective(float x, float y)
        {
            var detective = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.DetectivePrefab);
            detective.name = "Detective";
            detective.transform.position = new Vector3(x, y, 0f);
        }

        private static void StaticRoomCamera(Color bg)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.0f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            cam.nearClipPlane = -100f;
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(9f, 5f, -10f);
        }

        private static void DustAt(float x, float y)
        {
            var dust = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.DustMotesPrefab);
            dust.name = "DustMotes";
            dust.transform.position = new Vector3(x, y, 0f);
        }

        private static void SaveScene(string sceneName)
        {
            string path = $"Assets/_Scenes/{sceneName}.unity";
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
            Debug.Log($"[ShadowCase] Saved scene {path}");
        }

        // ------------------------------------------------------------------
        // MainMenu
        // ------------------------------------------------------------------
        public static void BuildMainMenu()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateEventSystem();
            CreateAudioManager();

            // Themed magnifying-glass cursor for the whole game.
            var cursorGo = new GameObject("CursorManager");
            var cursor = cursorGo.AddComponent<CursorManager>();
            cursor.cursorTexture = PrefabFactory.CursorTexture;
            cursor.hotspot = new Vector2(15f, 13f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0, 0, -10);
            AddGlobalLight(new Color(1f, 0.92f, 0.8f), 0.85f);

            var canvas = CreateCanvas();
            var bgImg = Stretch(canvas.transform, "MenuBackground").gameObject.AddComponent<Image>();
            bgImg.sprite = AssetFinder.SpriteByName("teal-damask");
            bgImg.color = new Color(0.16f, 0.19f, 0.27f); // deep noir blue-charcoal

            MakeText(canvas.transform, "Title", "Midnight Manor", 88, new Color(1f, 0.9f, 0.6f),
                new Vector2(0, 330), new Vector2(1200, 140));
            MakeText(canvas.transform, "Subtitle", "A Noir Detective Adventure", 30,
                new Color(1, 1, 1, 0.92f), new Vector2(0, 248), new Vector2(1550, 54));

            var mascotRt = MakeRect(canvas.transform, "Mascot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(470, 205), new Vector2(200, 233));
            var mascot = mascotRt.gameObject.AddComponent<Image>();
            mascot.sprite = AssetFinder.SpriteByName("portrait");
            mascot.raycastTarget = false;

            var menu = new GameObject("MainMenuUI");
            var menuUi = menu.AddComponent<MainMenuUI>();
            menuUi.menuMusic = AssetFinder.LoadClip(AssetFinder.MusicFolder, "case1_ambient.wav");
            menuUi.startButton = MakeButton(canvas.transform, "StartButton", "Start Crime 1", new Vector2(0, 110), new Vector2(420, 84));
            menuUi.howToButton = MakeButton(canvas.transform, "HowToButton", "How to Play?", new Vector2(0, 5), new Vector2(420, 84));
            menuUi.quitButton = MakeButton(canvas.transform, "QuitButton", "Quit", new Vector2(0, -100), new Vector2(420, 84));

            var howTo = MakeOverlayPanel(canvas.transform, "HowToPanel", "How to Play?");
            menuUi.howToPanel = howTo;
            MakeText(howTo.transform, "Instructions",
                "Move: WASD or Arrow Keys\nExamine / Talk: E\n" +
                "Hint: H or the HINT button\nEvidence List: Tab or the EVIDENCE button\nPause: ESC\n\n" +
                "Read the case file, examine everything, talk to everyone,\nthen make your accusation at the desk.",
                24, Color.white, new Vector2(0, 25), new Vector2(700, 340), wrap: true,
                TextAlignmentOptions.TopLeft, autoSize: true, minSize: 16);
            menuUi.closeHowToButton = MakeButton(howTo.transform, "CloseButton", "Close", new Vector2(0, -210), new Vector2(300, 68));

            MakeText(canvas.transform, "Footer", "Midnight Manor — A 2D Noir Detective Adventure", 22,
                new Color(1, 1, 1, 0.7f), new Vector2(0, -500), new Vector2(1100, 40));

            SaveScene("MainMenu");
        }

        // ------------------------------------------------------------------
        // Case 1 - The Stolen Necklace (library)
        // ------------------------------------------------------------------
        public static void BuildCase1()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateEventSystem();

            string briefing =
                "Last night, a priceless emerald necklace vanished from its box in the Harlow Manor library, sometime between 8 and 10 PM.\n\n" +
                "The door was locked, the window was found open, and three people were in the house.\n\n" +
                "Find the thief before they leave at dawn.";

            var managers = CreateCaseManagers(
                "Crime 1 — The Stolen Necklace", briefing, "Sami",
                new[]
                {
                    "Talk to everyone first: Karim by the door, Omar by the fireplace, Sami on the right.",
                    "Examine the writing desk in the middle of the north wall.",
                    "Look at the floor beside the fireplace; footprints tell stories.",
                    "Someone is lying about where they were at nine. Find the warm teacup.",
                    "Check behind the velvet armchair and compare the shoe with the footprints.",
                    "Check the windowsill by the fireplace - and ask Edward about his hedges.",
                },
                "Crime2",
                AssetFinder.LoadClip(AssetFinder.MusicFolder, "case1_ambient.wav"), 6);
            BuildCaseUI(managers, new[] { "Karim", "Omar", "Sami", "Edward" }, "Crime 1 — The Stolen Necklace", false);

            AddGlobalLight(new Color(1f, 0.88f, 0.7f), 0.5f);
            BuildRoomShell("walnut-parquet");
            Rug(9.2f, 4.8f, 3.4f, 2.2f);
            Rug(2.6f, 3.4f, 1.6f, 1.2f);

            var furniture = Group("Furniture");
            Furniture("door-closed", 1.6f, 9.2f, 0.85f, 1.8f, 0.8f, -0.6f, furniture.transform);
            Furniture("bookcase", 4.6f, 9.0f, 1.0f, 2.4f, 1.0f, -0.7f, furniture.transform);
            Furniture("writing-desk", 9.0f, 8.9f, 0.95f, 2.3f, 1.1f, -0.55f, furniture.transform);
            Furniture("fireplace", 13.8f, 9.1f, 1.05f, 2.6f, 1.2f, -0.8f, furniture.transform);
            Furniture("grandfather-clock", 16.4f, 9.0f, 0.9f, 1.4f, 0.9f, -0.8f, furniture.transform);
            Furniture("armchair", 2.6f, 3.4f, 0.85f, 1.4f, 0.9f, -0.5f, furniture.transform);
            Furniture("candlestick", 4.0f, 3.4f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("candlestick", 2.4f, 8.2f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("candlestick", 15.6f, 5.4f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("candlestick", 14.0f, 2.6f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("armchair", 15.9f, 6.8f, 0.8f, 1.3f, 0.9f, -0.5f, furniture.transform);

            var flame = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.FireplaceFlamePrefab, furniture.transform);
            flame.name = "FireplaceFlame";
            flame.transform.position = new Vector3(13.8f, 8.4f, 0f);

            AddLight(null, new Vector3(9.0f, 8.6f, 0f), new Color(1f, 0.8f, 0.5f), 0.9f, 0.8f, 4.5f, "DeskLight");
            AddLight(null, new Vector3(13.8f, 8.6f, 0f), new Color(1f, 0.62f, 0.3f), 1.1f, 1f, 5f, "FireLight");
            AddLight(null, new Vector3(2.4f, 8.4f, 0f), new Color(1f, 0.78f, 0.45f), 0.7f, 0.6f, 3.5f, "CandleLight");
            AddLight(null, new Vector3(15.6f, 5.6f, 0f), new Color(1f, 0.78f, 0.45f), 0.7f, 0.6f, 3.5f, "CandleLight");
            AddLight(null, new Vector3(4.0f, 3.6f, 0f), new Color(1f, 0.78f, 0.45f), 0.65f, 0.6f, 3.2f, "CandleLight");
            DustAt(9f, 5f);

            var npcs = Group("Suspects");
            PlaceNpc("navy", "Karim", 3.2f, 7.0f,
                new[]
                {
                    "I was in the garage all evening, detective. Ask Omar, he saw me there.",
                    "I heard the window click around nine. I thought it was only the wind.",
                },
                new[]
                {
                    "This cup? I... I only carried tea to the library once. Before dinner. NOT at nine, detective!",
                },
                "Warm Teacup", npcs.transform);
            PlaceNpc("charcoal", "Omar", 13.8f, 6.4f,
                new[]
                {
                    "The necklace was in its box at eight. I locked the library door myself, sir.",
                    "Mr. Sami arrived at half past eight. He went straight to the library, he said, to read.",
                },
                new[]
                {
                    "Muddy footprints? The gardeners wear boots twice that size, sir. Those are NOT gardener prints.",
                },
                "Muddy Footprints", npcs.transform);
            PlaceNpc("purple", "Sami", 15.5f, 4.2f,
                new[]
                {
                    "I never went near the library. I was on the phone with my sister all night.",
                    "Emeralds? I would not know one if it bit me. Now, if you will excuse me...",
                },
                new[]
                {
                    "That shoe is NOT mine. Why are you looking at me like that? Anyone could have hidden it there!",
                },
                "Muddy Shoe", npcs.transform);
            PlaceNpc("teal", "Edward", 13.5f, 2.8f,
                new[]
                {
                    "I was outside with the hedges all evening, sir. Gardeners do not enter the library at night.",
                },
                new[]
                {
                    "Boots twice that size, as Omar said. Mine are by the door - compare the mud yourself, detective.",
                },
                "Muddy Footprints", npcs.transform);

            var clues = Group("Clues");
            PlaceClue("Empty Jewellery Box",
                "The emerald necklace box sits open on the desk. Completely empty.",
                "vault-locked", 9.0f, 7.4f, clues.transform);
            PlaceClue("Muddy Footprints",
                "Small muddy footprints lead from the open window straight to the desk. Far too small for gardener boots.",
                "investigate", 14.8f, 5.6f, clues.transform);
            PlaceClue("Torn Letter",
                "\"Meet me by the window at nine. Bring the necklace.\" - Torn up and thrown away. Unsigned.",
                "investigate", 4.6f, 7.2f, clues.transform);
            PlaceClue("Warm Teacup",
                "Still warm. Someone drank tea at this armchair recently - long after dinner was served.",
                "investigate", 2.6f, 2.2f, clues.transform);
            PlaceClue("Muddy Shoe",
                "A small muddy shoe hidden behind the velvet armchair. Gardeners do not wear red.",
                "investigate", 2.6f, 5.3f, clues.transform);
            PlaceClue("Windowsill Mud",
                "Fresh mud smears the windowsill, with a red thread caught on the latch.",
                "investigate", 15.2f, 7.8f, clues.transform);

            var props = Group("Props");
            Place(PrefabFactory.AccuseDeskPrefab, 15.8f, 2.3f, props.transform, "AccuseDesk");

            PlaceDetective(1.6f, 7.6f);
            StaticRoomCamera(new Color(0.07f, 0.05f, 0.04f));
            SaveScene("Crime1");
        }

        // ------------------------------------------------------------------
        // Case 2 - The Missing Manuscript (locked study)
        // ------------------------------------------------------------------
        public static void BuildCase2()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateEventSystem();

            string briefing =
                "This morning, Professor Aster was found unconscious beside his study door. His life's work - the manuscript - is gone.\n\n" +
                "The door was locked from the inside, and the key was still in the lock. Three visitors swear they never entered.\n\n" +
                "Someone is lying. Find out who.";

            var managers = CreateCaseManagers(
                "Crime 2 — The Missing Manuscript", briefing, "Waleed",
                new[]
                {
                    "Everyone here has a story. Listen to all three suspects first.",
                    "The locked door is your first witness. Examine it.",
                    "A stopped clock remembers what people forget.",
                    "Check the fireplace. Not everything burns completely.",
                    "Ask yourself: who had a reason to destroy those pages?",
                    "Two new voices: the publisher and the neighbour. Listen before you accuse.",
                },
                "Crime3",
                AssetFinder.LoadClip(AssetFinder.MusicFolder, "case2_ambient.wav"), 6);
            BuildCaseUI(managers, new[] { "Hugo", "Waleed", "Sam", "Walter", "Frank" }, "Crime 2 — The Missing Manuscript", false);

            AddGlobalLight(new Color(0.55f, 0.62f, 0.92f), 0.36f);
            BuildRoomShell("limestone");
            Rug(8.8f, 4.6f, 3.0f, 2.0f);
            Rug(11.5f, 6.6f, 1.8f, 1.2f);

            var furniture = Group("Furniture");
            Furniture("door-closed", 1.6f, 9.2f, 0.85f, 1.8f, 0.8f, -0.6f, furniture.transform);
            Furniture("writing-desk", 4.8f, 8.9f, 0.95f, 2.3f, 1.1f, -0.55f, furniture.transform);
            Furniture("grandfather-clock", 8.0f, 9.0f, 0.9f, 1.4f, 0.9f, -0.8f, furniture.transform);
            Furniture("fireplace", 11.5f, 9.1f, 1.05f, 2.6f, 1.2f, -0.8f, furniture.transform);
            Furniture("bookcase", 14.4f, 9.0f, 1.0f, 2.4f, 1.0f, -0.7f, furniture.transform);
            Furniture("door-open", 16.9f, 9.2f, 0.85f, 1.7f, 0.8f, -0.6f, furniture.transform);
            Furniture("armchair", 2.4f, 3.2f, 0.85f, 1.4f, 0.9f, -0.5f, furniture.transform);
            Furniture("candlestick", 3.8f, 3.2f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("armchair", 6.8f, 3.4f, 0.85f, 1.4f, 0.9f, -0.5f, furniture.transform);
            Furniture("candlestick", 6.5f, 8.0f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);

            var flame = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.FireplaceFlamePrefab, furniture.transform);
            flame.name = "FireplaceFlame";
            flame.transform.position = new Vector3(11.5f, 8.4f, 0f);

            AddLight(null, new Vector3(11.5f, 8.6f, 0f), new Color(1f, 0.6f, 0.28f), 1.25f, 1f, 5.2f, "FireLight");
            AddLight(null, new Vector3(4.8f, 8.6f, 0f), new Color(1f, 0.8f, 0.5f), 0.85f, 0.8f, 4.2f, "DeskLight");
            AddLight(null, new Vector3(6.5f, 8.3f, 0f), new Color(1f, 0.78f, 0.45f), 0.7f, 0.6f, 3.5f, "CandleLight");
            AddLight(null, new Vector3(3.8f, 3.5f, 0f), new Color(1f, 0.78f, 0.45f), 0.65f, 0.6f, 3.2f, "CandleLight");
            AddLight(null, new Vector3(16.9f, 8.8f, 0f), new Color(0.65f, 0.78f, 1f), 0.55f, 0.8f, 4f, "SideDoorLight");
            DustAt(9f, 5f);

            var npcs = Group("Suspects");
            PlaceNpc("olive", "Hugo", 3.2f, 7.2f,
                new[]
                {
                    "The Professor locked himself in at ten to finish the manuscript. I heard him coughing through the door.",
                    "He trusted no one with that manuscript. No one.",
                },
                new[]
                {
                    "The clock? It stopped at eleven forty. He never let anyone wind it but Waleed. A sentimental habit.",
                },
                "Stopped Clock", npcs.transform);
            PlaceNpc("teal", "Waleed", 12.0f, 6.2f,
                new[]
                {
                    "I brought him tea at ten and left. The door was locked from the inside - I swear it, detective.",
                    "The Professor hired me to type his manuscript. I would never...",
                },
                new[]
                {
                    "Those ashes? Old drafts. He burned failed pages every week. That is... completely normal.",
                },
                "Burnt Pages", npcs.transform);
            PlaceNpc("brown", "Sam", 15.6f, 4.2f,
                new[]
                {
                    "I was locked OUT, detective. If the door was locked from inside, ask about that broken window latch.",
                    "I only came to deliver the Professor's mail. Ask anyone.",
                },
                new[]
                {
                    "I only touched that latch to check it. To HELP. You believe me, right?",
                },
                "Broken Window Latch", npcs.transform);
            PlaceNpc("navy", "Walter", 14.6f, 7.0f,
                new[] { "I am the Professor's publisher. I arrived at eleven to collect the final pages. The study was dark and locked." },
                new[] { "Locked from the inside? Then your thief never used that door at all, detective." },
                "Locked Door", npcs.transform);
            PlaceNpc("purple", "Frank", 8.8f, 3.4f,
                new[] { "I live next door. I heard the Professor coughing at ten, then nothing. Silence, detective." },
                new[] { "That ribbon? The Professor typed all night some nights. I heard the keys through the wall." },
                "Typewriter Ribbon", npcs.transform);

            var clues = Group("Clues");
            PlaceClue("Locked Door",
                "Locked from the inside, with the key still in the lock. Nobody entered or left through this door.",
                "vault-locked", 1.6f, 7.9f, clues.transform);
            PlaceClue("Stopped Clock",
                "The clock stopped at 11:40 PM. Only one person was ever allowed to wind it.",
                "investigate", 8.0f, 7.7f, clues.transform);
            PlaceClue("Burnt Pages",
                "Burnt manuscript pages in the fireplace. Fresh ashes - tonight, not last week.",
                "investigate", 11.5f, 7.6f, clues.transform);
            PlaceClue("Broken Window Latch",
                "The side window latch is broken outward. Staged - made to look like someone climbed in.",
                "investigate", 16.9f, 7.8f, clues.transform);
            PlaceClue("Torn Diary Page",
                "\"...if Waleed finds the manuscript, everything ends.\" - in the Professor's own hand.",
                "investigate", 4.8f, 7.3f, clues.transform);
            PlaceClue("Typewriter Ribbon",
                "A used typewriter ribbon by the desk. Recent typing, torn out in anger.",
                "investigate", 6.2f, 7.0f, clues.transform);

            var props = Group("Props");
            Place(PrefabFactory.AccuseDeskPrefab, 15.8f, 2.3f, props.transform, "AccuseDesk");

            PlaceDetective(1.6f, 7.6f);
            StaticRoomCamera(new Color(0.04f, 0.05f, 0.1f));
            SaveScene("Crime2");
        }

        // ------------------------------------------------------------------
        // Crime 3 - The Poisoned Tea (a murder at dinner)
        // ------------------------------------------------------------------
        public static void BuildCase3()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateEventSystem();

            string briefing =
                "Tonight, Lord Harlow was found dead at his own dining table, minutes after dinner. The doctor suspects poison in his tea.\n\n" +
                "Four men were in the house. One of them prepared his drink. One of them is lying.";

            var managers = CreateCaseManagers(
                "Crime 3 — The Poisoned Tea", briefing, "Victor",
                new[]
                {
                    "Four men, one table. Talk to everyone around the dining room first.",
                    "Examine the victim's place at the table.",
                    "The fireplace mantel holds more than ashes. Look there.",
                    "Someone was being blackmailed. Find the letter by the north desk.",
                    "Check the new will. Who loses everything if it stands?",
                    "A stopped watch and a hidden key - put the times and locks together.",
                    "Wash water tells tales: look for a pot that was scrubbed too clean.",
                },
                "",
                AssetFinder.LoadClip(AssetFinder.MusicFolder, "case2_ambient.wav"), 7);
            BuildCaseUI(managers, new[] { "Albert", "Victor", "George", "Henry", "Percy" }, "Crime 3 — The Poisoned Tea", true);

            AddGlobalLight(new Color(1f, 0.88f, 0.7f), 0.45f);
            BuildRoomShell("foyer-diamonds");
            Rug(9f, 5.2f, 3.2f, 2.0f);

            var furniture = Group("Furniture");
            Furniture("door-closed", 1.6f, 9.2f, 0.85f, 1.8f, 0.8f, -0.6f, furniture.transform);
            Furniture("bookcase", 5.2f, 9.0f, 1.0f, 2.4f, 1.0f, -0.7f, furniture.transform);
            Furniture("writing-desk", 9.0f, 8.9f, 0.95f, 2.3f, 1.1f, -0.55f, furniture.transform);
            Furniture("fireplace", 13.5f, 9.1f, 1.05f, 2.6f, 1.2f, -0.8f, furniture.transform);
            Furniture("grandfather-clock", 16.4f, 9.0f, 0.9f, 1.4f, 0.9f, -0.8f, furniture.transform);
            // Long dining table in the centre, armchairs at both ends.
            Furniture("writing-desk", 9.0f, 5.6f, 1.5f, 3.2f, 1.6f, -0.8f, furniture.transform);
            Furniture("armchair", 5.6f, 5.6f, 0.85f, 1.4f, 0.9f, -0.5f, furniture.transform);
            Furniture("armchair", 12.4f, 5.6f, 0.85f, 1.4f, 0.9f, -0.5f, furniture.transform);
            Furniture("candlestick", 6.8f, 4.2f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("candlestick", 11.2f, 4.2f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("armchair", 2.4f, 2.8f, 0.85f, 1.4f, 0.9f, -0.5f, furniture.transform);
            Furniture("candlestick", 3.8f, 2.8f, 0.7f, 0.7f, 0.6f, -0.6f, furniture.transform);
            Furniture("candlestick", 7.0f, 6.6f, 0.55f, 0.5f, 0.5f, -0.4f, furniture.transform);
            Furniture("candlestick", 11.0f, 6.6f, 0.55f, 0.5f, 0.5f, -0.4f, furniture.transform);

            var flame = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.FireplaceFlamePrefab, furniture.transform);
            flame.name = "FireplaceFlame";
            flame.transform.position = new Vector3(13.5f, 8.4f, 0f);

            AddLight(null, new Vector3(13.5f, 8.6f, 0f), new Color(1f, 0.6f, 0.28f), 1.2f, 1f, 5.2f, "FireLight");
            AddLight(null, new Vector3(9.0f, 8.6f, 0f), new Color(1f, 0.8f, 0.5f), 0.9f, 0.8f, 4.5f, "DeskLight");
            AddLight(null, new Vector3(6.8f, 4.4f, 0f), new Color(1f, 0.78f, 0.45f), 0.7f, 0.6f, 3.5f, "CandleLight");
            AddLight(null, new Vector3(11.2f, 4.4f, 0f), new Color(1f, 0.78f, 0.45f), 0.7f, 0.6f, 3.5f, "CandleLight");
            DustAt(9f, 5f);

            var npcs = Group("Suspects");
            PlaceNpc("brown", "Albert", 4.2f, 6.2f,
                new[]
                {
                    "My uncle was in perfect health at dinner. Ask anyone. This is... this is a nightmare.",
                },
                new[]
                {
                    "He changed the will? He told me nothing! I was next in line - I had no reason to harm him!",
                },
                "Altered Will", npcs.transform);
            PlaceNpc("purple", "Victor", 14.8f, 6.4f,
                new[]
                {
                    "Our ledger books balanced to the penny. Harlow trusted me completely.",
                },
                new[]
                {
                    "That letter is a forgery! Anyone could have written it to frame me!",
                },
                "Blackmail Letter", npcs.transform);
            PlaceNpc("olive", "George", 16.4f, 5.2f,
                new[]
                {
                    "Lord Harlow's heart was weak, but this was no heart attack. The symptoms were wrong.",
                },
                new[]
                {
                    "That bottle is from my cabinet. I keep sedatives locked away - only I have the key.",
                },
                "Empty Poison Bottle", npcs.transform);
            PlaceNpc("teal", "Henry", 6.2f, 4.6f,
                new[]
                {
                    "I made the tea myself, just as always. Lemon, no sugar. Just as he liked it.",
                },
                new[]
                {
                    "That key? It opens the pantry, sir. Half the household has a copy. Half!",
                },
                "Hidden Key", npcs.transform);
            PlaceNpc("navy", "Percy", 14.8f, 3.4f,
                new[] { "I drew up Lord Harlow's new will myself, yesterday morning. He was perfectly calm about it." },
                new[] { "Yes, he signed it yesterday. Victor was cut out completely. Everyone at that table knew by dinner." },
                "Altered Will", npcs.transform);

            var clues = Group("Clues");
            PlaceClue("Poisoned Teacup",
                "Lord Harlow's teacup. A bitter scent of almonds. Poison.",
                "investigate", 9.0f, 3.9f, clues.transform);
            PlaceClue("Empty Poison Bottle",
                "An empty poison bottle hidden by the fireplace. George's cabinet label, torn off.",
                "investigate", 13.5f, 7.6f, clues.transform);
            PlaceClue("Blackmail Letter",
                "\"You will transfer the shares, or the ledger goes to the police. - V.\" Unsigned, but the handwriting is rushed.",
                "investigate", 7.8f, 7.4f, clues.transform);
            PlaceClue("Hidden Key",
                "A small brass key hidden beneath the rug by the west armchair. It fits the poison cabinet.",
                "investigate", 5.6f, 4.4f, clues.transform);
            PlaceClue("Altered Will",
                "A new will, signed yesterday: Victor receives nothing. Everything goes to charity.",
                "vault-locked", 10.2f, 7.4f, clues.transform);
            PlaceClue("Pocket Watch",
                "The victim's pocket watch, stopped at 9:15 PM. Dinner ended at nine.",
                "investigate", 12.4f, 4.4f, clues.transform);
            PlaceClue("Broken Teapot",
                "The spare teapot by the table, washed clean - too clean. Someone rinsed it just after dinner.",
                "investigate", 6.2f, 3.6f, clues.transform);

            var props = Group("Props");
            Place(PrefabFactory.AccuseDeskPrefab, 15.8f, 2.3f, props.transform, "AccuseDesk");

            PlaceDetective(1.6f, 7.6f);
            StaticRoomCamera(new Color(0.05f, 0.04f, 0.05f));
            SaveScene("Crime3");
        }
    }
}
