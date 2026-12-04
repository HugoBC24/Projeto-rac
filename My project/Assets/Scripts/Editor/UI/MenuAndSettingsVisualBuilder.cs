using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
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
    /// <summary>
    /// Applies the custom Behind Memories Menu & Settings UI (matching COMOÉPRAFICAR),
    /// configures the App Icon, and sets PlayerSettings.productName to "BehindMemories".
    /// </summary>
    public static class MenuAndSettingsVisualBuilder
    {
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";
        private const string SettingsScenePath = "Assets/Scenes/Settings.unity";
        private const string ArtDir = "Assets/Art/UI/Menu";
        private const string GlobalFontPath = "Assets/Fonts/1499AldeManuceProNormal SDF.asset";

        [MenuItem("Tools/Apply Custom BehindMemories Menu, Settings & Icon")]
        public static void ApplyAll()
        {
            ConfigureProjectNameAndIcon();
            ImportMenuSprites();
            BuildCustomMenuScene();
            BuildCustomSettingsScene();
            EnsureSettingsInBuildSettings();
            Debug.Log("[MenuAndSettingsVisualBuilder] Menu, Settings, Ícone e nome 'BehindMemories' aplicados!");
        }

        private static void ConfigureProjectNameAndIcon()
        {
            PlayerSettings.productName = "BehindMemories";

            string iconPath = $"{ArtDir}/AppIcon.png";
            var importer = AssetImporter.GetAtPath(iconPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
                if (sizes != null && sizes.Length > 0)
                {
                    var icons = new Texture2D[sizes.Length];
                    for (int i = 0; i < sizes.Length; i++) icons[i] = iconTex;
                    PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
                }
            }
        }

        private static void ImportMenuSprites()
        {
            string[] files =
            {
                $"{ArtDir}/Menu_Background.jpg",
                $"{ArtDir}/Menu_Logo.png",
                $"{ArtDir}/Btn_Continuar.png",
                $"{ArtDir}/Btn_Jogar.png",
                $"{ArtDir}/Btn_Configurar.png",
                $"{ArtDir}/Btn_Sair.png"
            };

            foreach (string path in files)
            {
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!imp.alphaIsTransparency && path.EndsWith(".png")) { imp.alphaIsTransparency = true; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        private static void BuildCustomMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();

            GameObject canvasGo = CreateRootCanvas("Menu_Canvas");
            var controller = canvasGo.AddComponent<MainMenuController>();

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Menu_Background.jpg");
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Menu_Logo.png");
            Sprite sprContinuar = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Btn_Continuar.png");
            Sprite sprJogar = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Btn_Jogar.png");
            Sprite sprConfigurar = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Btn_Configurar.png");
            Sprite sprSair = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Btn_Sair.png");

            // Fullscreen ornate damask background
            CreateFullscreenBackground(canvasGo.transform, bgSprite);

            // Top-left Behind Memories logo (faithful to COMOÉPRAFICAR)
            GameObject logoGo = new GameObject("TitleLogo");
            logoGo.transform.SetParent(canvasGo.transform, false);
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = logoSprite;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
            var logoRt = logoGo.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0f, 1f);
            logoRt.anchorMax = new Vector2(0f, 1f);
            logoRt.pivot = new Vector2(0f, 1f);
            logoRt.anchoredPosition = new Vector2(44f, -44f);
            logoRt.sizeDelta = new Vector2(760f, 250f);

            // Left-aligned staggered brushstroke buttons matching COMOÉPRAFICAR
            Button btnContinue = CreateImageButton(canvasGo.transform, "ContinueButton", sprContinuar,
                new Vector2(0f, -365f), new Vector2(640f, 118f));
            Button btnPlay = CreateImageButton(canvasGo.transform, "PlayButton", sprJogar,
                new Vector2(0f, -510f), new Vector2(545f, 118f));
            Button btnSettings = CreateImageButton(canvasGo.transform, "SettingsButton", sprConfigurar,
                new Vector2(0f, -655f), new Vector2(480f, 118f));
            Button btnQuit = CreateImageButton(canvasGo.transform, "QuitButton", sprSair,
                new Vector2(0f, -800f), new Vector2(420f, 118f));

            controller.SetContinueButton(btnContinue);
            UnityEventTools.AddPersistentListener(btnContinue.onClick, controller.ContinueGame);
            UnityEventTools.AddPersistentListener(btnPlay.onClick, controller.PlayGame);
            UnityEventTools.AddPersistentListener(btnSettings.onClick, controller.OpenSettings);
            UnityEventTools.AddPersistentListener(btnQuit.onClick, controller.QuitGame);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        private static void BuildCustomSettingsScene()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(GlobalFontPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();

            GameObject canvasGo = CreateRootCanvas("Settings_Canvas");
            var controller = canvasGo.AddComponent<SettingsMenuController>();

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Menu_Background.jpg");
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Menu_Logo.png");

            CreateFullscreenBackground(canvasGo.transform, bgSprite);

            // Top-left logo (smaller) to unify visual identity with Menu
            GameObject logoGo = new GameObject("TitleLogo");
            logoGo.transform.SetParent(canvasGo.transform, false);
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = logoSprite;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
            var logoRt = logoGo.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0f, 1f);
            logoRt.anchorMax = new Vector2(0f, 1f);
            logoRt.pivot = new Vector2(0f, 1f);
            logoRt.anchoredPosition = new Vector2(44f, -38f);
            logoRt.sizeDelta = new Vector2(520f, 175f);

            // Centered gothic translucent card matching Menu palette
            GameObject card = new GameObject("SettingsCard");
            card.transform.SetParent(canvasGo.transform, false);
            var cardImg = card.AddComponent<Image>();
            cardImg.color = new Color(0.05f, 0.05f, 0.06f, 0.84f);
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.78f, 0.78f, 0.80f, 0.35f);
            cardOutline.effectDistance = new Vector2(2f, -2f);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = new Vector2(0f, -35f);
            cardRt.sizeDelta = new Vector2(780f, 440f);

            CreateLabel(card.transform, "TitleText", "CONFIGURAÇÕES", font, 52,
                new Color(0.95f, 0.94f, 0.92f, 1f), new Vector2(0f, 145f), new Vector2(700f, 70f));

            CreateLabel(card.transform, "VolumeLabel", "VOLUME GERAL", font, 34,
                new Color(0.84f, 0.83f, 0.81f, 1f), new Vector2(-150f, 38f), new Vector2(380f, 52f), TextAlignmentOptions.Left);

            TMP_Text percentText = CreateLabel(card.transform, "VolumeValueText", "100%", font, 34,
                new Color(0.96f, 0.96f, 0.96f, 1f), new Vector2(250f, 38f), new Vector2(180f, 52f), TextAlignmentOptions.Right);

            Slider volumeSlider = CreateVolumeSlider(card.transform, new Vector2(0f, -28f), new Vector2(640f, 38f));

            Button backBtn = CreateStyledTextButton(card.transform, "BackButton", "VOLTAR", font,
                new Vector2(0f, -142f), new Vector2(300f, 68f));

            controller.Configure(volumeSlider, percentText);
            UnityEventTools.AddPersistentListener(backBtn.onClick, controller.BackToMenu);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SettingsScenePath);
        }

        private static void EnsureSettingsInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            foreach (var s in scenes)
            {
                if (s.path == SettingsScenePath) { s.enabled = true; found = true; break; }
            }
            if (!found) scenes.Add(new EditorBuildSettingsScene(SettingsScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateCamera()
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.035f, 1f);
            camGo.AddComponent<AudioListener>();
        }

        private static void CreateEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateRootCanvas(string name)
        {
            GameObject canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static void CreateFullscreenBackground(Transform parent, Sprite bgSprite)
        {
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(parent, false);
            var img = bg.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = bgSprite != null ? Color.white : new Color(0.04f, 0.04f, 0.05f, 1f);
            img.preserveAspect = false;
            img.raycastTarget = false;
            var rt = bg.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Button CreateImageButton(Transform parent, string name, Sprite sprite, Vector2 topLeftPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.color = Color.white;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = new Color(0.95f, 0.95f, 0.95f, 0.96f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.36f);
            colors.fadeDuration = 0.12f;
            btn.colors = colors;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftPos;
            rt.sizeDelta = size;
            return btn;
        }

        private static Button CreateStyledTextButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.92f, 0.91f, 0.89f, 0.95f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = new Color(0.92f, 0.91f, 0.89f, 0.95f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.74f, 0.72f, 1f);
            btn.colors = colors;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 32;
            txt.color = new Color(0.08f, 0.08f, 0.09f, 1f);
            txt.alignment = TextAlignmentOptions.Center;
            if (font != null) txt.font = font;
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            return btn;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, Vector2 pos, Vector2 dims, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            if (font != null) txt.font = font;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            return txt;
        }

        private static Slider CreateVolumeSlider(Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject sliderGo = new GameObject("MasterVolumeSlider");
            sliderGo.transform.SetParent(parent, false);
            var rt = sliderGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(sliderGo.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.18f, 0.18f, 0.20f, 1f);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.30f);
            bgRt.anchorMax = new Vector2(1f, 0.70f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.30f);
            faRt.anchorMax = new Vector2(1f, 0.70f);
            faRt.offsetMin = new Vector2(4f, 0f);
            faRt.offsetMax = new Vector2(-4f, 0f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.90f, 0.89f, 0.86f, 1f);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(24f, 38f);

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            return slider;
        }
    }
}
