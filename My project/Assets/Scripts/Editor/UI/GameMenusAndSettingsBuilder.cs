using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using ProjectRac.UI;

namespace ProjectRac.Editor.UI
{
    public static class GameMenusAndSettingsBuilder
    {
        public const string SettingsScenePath = "Assets/Scenes/Settings.unity";
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private static readonly Color PanelFill = new Color(0.03f, 0.03f, 0.04f, 0.90f);
        private static readonly Color DeathBackdrop = new Color(0.14f, 0.01f, 0.02f, 0.88f);
        private static readonly Color BtnFill = new Color(0.08f, 0.08f, 0.10f, 0.92f);
        private static readonly Color BorderColor = new Color(0.94f, 0.94f, 0.96f, 0.92f);

        [MenuItem("ProjectRac/UI/Build Death Screen, Pause Menu & Settings Scene")]
        public static string BuildAll()
        {
            var sb = new StringBuilder();
            string prevScene = EditorSceneManager.GetActiveScene().path;
            TMP_FontAsset font = FindProjectFont();

            sb.AppendLine(BuildSettingsScene(font));
            sb.AppendLine(AddSettingsButtonToMenuScene(font));
            sb.AppendLine(AddPauseAndDeathUIToGameScene(font));
            EnsureSettingsInBuildSettings();

            string targetOpen = !string.IsNullOrEmpty(prevScene) && System.IO.File.Exists(prevScene)
                ? prevScene : GameScenePath;
            EditorSceneManager.OpenScene(targetOpen, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        private static string BuildSettingsScene(TMP_FontAsset font)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.04f, 1f);
            camObj.AddComponent<AudioListener>();

            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            var canvasObj = CreateCanvas("SettingsCanvas", 10);
            var ctrl = canvasObj.AddComponent<SettingsMenuController>();

            // Centered settings card
            var card = new GameObject("SettingsCard");
            card.transform.SetParent(canvasObj.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(680f, 400f);
            card.AddComponent<Image>().color = PanelFill;
            var cardOut = card.AddComponent<Outline>();
            cardOut.effectColor = BorderColor;
            cardOut.effectDistance = new Vector2(2f, -2f);

            CreateLabel(card.transform, "Title", "CONFIGURA\u00c7\u00d5ES", font, 44, FontStyles.Bold,
                new Vector2(0f, 130f), new Vector2(600f, 68f), Color.white);

            CreateLabel(card.transform, "VolumeLabel", "VOLUME GERAL", font, 28, FontStyles.Bold,
                new Vector2(-150f, 22f), new Vector2(280f, 44f), new Color(0.92f, 0.90f, 0.85f, 1f));

            TMP_Text valueTxt = CreateLabel(card.transform, "VolumeValueText", "100%", font, 28, FontStyles.Bold,
                new Vector2(210f, 22f), new Vector2(120f, 44f), Color.white);

            Slider slider = CreateStyledSlider(card.transform, "MasterVolumeSlider", new Vector2(0f, -34f), new Vector2(520f, 34f));

            Button backBtn = CreateStyledButton(card.transform, "BackButton", "VOLTAR", font, new Vector2(0f, -128f), new Vector2(280f, 60f));
            UnityEventTools.AddPersistentListener(backBtn.onClick, ctrl.BackToMenu);

            ctrl.Configure(slider, valueTxt, "Menu");
            EditorUtility.SetDirty(ctrl);
            EditorSceneManager.SaveScene(scene, SettingsScenePath);
            return "1. Settings.unity built (Master Volume slider + VOLTAR).";
        }

        private static string AddSettingsButtonToMenuScene(TMP_FontAsset font)
        {
            var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            var menuCtrl = Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            var col = GameObject.Find("MenuButtons");
            if (menuCtrl == null || col == null) return "2. Menu.unity: MainMenuController or MenuButtons not found!";

            Transform existing = col.transform.Find("SettingsButton");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            // Resize column height slightly to fit 4 buttons cleanly
            var colRt = col.GetComponent<RectTransform>();
            if (colRt != null) colRt.sizeDelta = new Vector2(colRt.sizeDelta.x, 340f);

            Button settingsBtn = CreateStyledButton(col.transform, "SettingsButton", "CONFIGURA\u00c7\u00d5ES", font, Vector2.zero, new Vector2(300f, 64f));
            // Place right before QuitButton
            Transform quitBtn = col.transform.Find("QuitButton");
            if (quitBtn != null) settingsBtn.transform.SetSiblingIndex(quitBtn.GetSiblingIndex());

            UnityEventTools.AddPersistentListener(settingsBtn.onClick, menuCtrl.OpenSettings);
            EditorUtility.SetDirty(menuCtrl);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "2. Menu.unity: SettingsButton added in-place (before QuitButton).";
        }

        private static string AddPauseAndDeathUIToGameScene(TMP_FontAsset font)
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            var hudCanvas = GameObject.Find("HUD_Canvas");
            if (hudCanvas == null) return "3. Game.unity: HUD_Canvas not found!";

            // Clean previous instances if re-run
            foreach (var name in new[] { "PauseMenuController", "DeathScreenController" })
            {
                Transform old = hudCanvas.transform.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            // A) Pause Menu (ESC) — active controller, inactive visual overlay panel
            var pauseCtrlObj = new GameObject("PauseMenuController");
            pauseCtrlObj.transform.SetParent(hudCanvas.transform, false);
            StretchFull(pauseCtrlObj.AddComponent<RectTransform>());
            var pauseUI = pauseCtrlObj.AddComponent<PauseMenuUI>();

            var pausePanel = CreateFullScreenOverlay(pauseCtrlObj.transform, "PauseMenuPanel", new Color(0.02f, 0.02f, 0.03f, 0.80f));
            var pauseCard = CreateCenteredCard(pausePanel.transform, "PauseCard", new Vector2(460f, 320f), PanelFill);
            CreateLabel(pauseCard.transform, "PauseTitle", "PAUSADO", font, 44, FontStyles.Bold, new Vector2(0f, 96f), new Vector2(400f, 64f), Color.white);
            Button resumeBtn = CreateStyledButton(pauseCard.transform, "ResumeButton", "RESUME", font, new Vector2(0f, 4f), new Vector2(300f, 62f));
            Button pauseMenuBtn = CreateStyledButton(pauseCard.transform, "ReturnMenuButton", "VOLTAR AO MENU", font, new Vector2(0f, -80f), new Vector2(300f, 62f));

            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseUI.Resume);
            UnityEventTools.AddPersistentListener(pauseMenuBtn.onClick, pauseUI.ReturnToMenu);
            pauseUI.Configure(pausePanel, resumeBtn, pauseMenuBtn);
            pausePanel.SetActive(false);
            EditorUtility.SetDirty(pauseUI);

            // B) Death Screen ("VOCÊ MORREU") — active controller, inactive visual overlay panel
            var deathCtrlObj = new GameObject("DeathScreenController");
            deathCtrlObj.transform.SetParent(hudCanvas.transform, false);
            StretchFull(deathCtrlObj.AddComponent<RectTransform>());
            var deathUI = deathCtrlObj.AddComponent<DeathScreenUI>();

            var deathPanel = CreateFullScreenOverlay(deathCtrlObj.transform, "DeathScreenPanel", DeathBackdrop);
            var deathCard = CreateCenteredCard(deathPanel.transform, "DeathCard", new Vector2(520f, 340f), PanelFill);
            CreateLabel(deathCard.transform, "DeathTitle", "VOC\u00ca MORREU", font, 48, FontStyles.Bold, new Vector2(0f, 100f), new Vector2(460f, 68f), new Color(0.92f, 0.22f, 0.22f, 1f));
            Button contBtn = CreateStyledButton(deathCard.transform, "ContinueSaveButton", "CONTINUAR", font, new Vector2(0f, 4f), new Vector2(320f, 64f));
            Button deathMenuBtn = CreateStyledButton(deathCard.transform, "ReturnMenuButton", "VOLTAR AO MENU", font, new Vector2(0f, -82f), new Vector2(320f, 64f));

            UnityEventTools.AddPersistentListener(contBtn.onClick, deathUI.ContinueFromLastSave);
            UnityEventTools.AddPersistentListener(deathMenuBtn.onClick, deathUI.ReturnToMenu);
            deathUI.Configure(deathPanel, contBtn, deathMenuBtn);
            deathPanel.SetActive(false);
            EditorUtility.SetDirty(deathUI);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "3. Game.unity: PauseMenuController (ESC) and DeathScreenController added in-place under HUD_Canvas.";
        }

        private static void EnsureSettingsInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
            {
                if (s.path == SettingsScenePath) { s.enabled = true; EditorBuildSettings.scenes = list.ToArray(); return; }
            }
            list.Add(new EditorBuildSettingsScene(SettingsScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static GameObject CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreateFullScreenOverlay(Transform parent, string name, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            go.AddComponent<Image>().color = bgColor;
            return go;
        }

        private static GameObject CreateCenteredCard(Transform parent, string name, Vector2 size, Color fill)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = fill;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = BorderColor;
            outl.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, TMP_FontAsset font, float size, FontStyles style, Vector2 pos, Vector2 rectSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateStyledButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = BtnFill;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = BorderColor;
            outl.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            var cols = btn.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(0.82f, 0.86f, 0.95f, 1f);
            cols.pressedColor = new Color(0.65f, 0.70f, 0.82f, 1f);
            btn.colors = cols;

            var txtObj = new GameObject("Label");
            txtObj.transform.SetParent(go.transform, false);
            StretchFull(txtObj.AddComponent<RectTransform>());
            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 28;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return btn;
        }

        private static Slider CreateStyledSlider(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.30f);
            bgRt.anchorMax = new Vector2(1f, 0.70f);
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.18f, 0.18f, 0.22f, 1f);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.30f);
            faRt.anchorMax = new Vector2(1f, 0.70f);
            faRt.offsetMin = new Vector2(5f, 0f);
            faRt.offsetMax = new Vector2(-5f, 0f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillRt = fill.AddComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;
            fill.AddComponent<Image>().color = new Color(0.88f, 0.84f, 0.72f, 1f);

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10f, 0f);
            haRt.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, 34f);
            var handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static TMP_FontAsset FindProjectFont()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/1499 Alde Manuce Pro Normal SDF.asset")
                ?? TMP_Settings.defaultFontAsset;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
