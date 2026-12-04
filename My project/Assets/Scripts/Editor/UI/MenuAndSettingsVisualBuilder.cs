using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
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

            // Right-side 3D protagonist portrait (head to neck/shoulders, facing forward)
            BuildRightSideProtagonistPortrait(canvasGo.transform);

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

        private static void BuildRightSideProtagonistPortrait(Transform canvasTransform)
        {
            const string modelPath = "Assets/Models/Player/Protagonista_MenuPortrait.fbx";
            const string fallbackModelPath = "Assets/Models/Player/Protagonista.fbx";
            const string rtPath = "Assets/Art/UI/Menu/Menu_PortraitRT.renderTexture";
            const string faceTexPath = "Assets/Models/Player/PortraitTextures/faceProta.png";
            const string eyesTexPath = "Assets/Models/Player/PortraitTextures/Eyes.png";

            // Extract embedded materials from FBX if needed so face/eye textures bind cleanly
            var modelImp = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (modelImp != null)
            {
                modelImp.materialLocation = ModelImporterMaterialLocation.External;
                modelImp.SaveAndReimport();
            }

            GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath)
                                  ?? AssetDatabase.LoadAssetAtPath<GameObject>(fallbackModelPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"[MenuAndSettingsVisualBuilder] Modelo da protagonista não encontrado.");
                return;
            }

            // Create or reuse persistent ARGB32 RenderTexture with alpha channel (antiAliasing=1 ensures clean alpha in URP)
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (rt != null)
            {
                AssetDatabase.DeleteAsset(rtPath);
            }
            rt = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32);
            rt.name = "Menu_PortraitRT";
            rt.antiAliasing = 1;
            AssetDatabase.CreateAsset(rt, rtPath);
            AssetDatabase.SaveAssets();

            // 3D stage isolated at (0, 0, 20)
            GameObject stageRoot = new GameObject("Menu_ProtagonistPortrait");
            stageRoot.transform.position = new Vector3(0f, 0f, 20f);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, stageRoot.transform);
            model.name = "Protagonista_MenuModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // Ensure faceProta.png and Eyes.png are bound on the portrait materials
            Texture2D faceTex = AssetDatabase.LoadAssetAtPath<Texture2D>(faceTexPath);
            Texture2D eyesTex = AssetDatabase.LoadAssetAtPath<Texture2D>(eyesTexPath);
            var rends = model.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name.ToLowerInvariant();
                    if (faceTex != null && (mn.Contains("face") || mn.Contains("rosto") || mn.Contains("pele") || mn.Contains("skin")))
                    {
                        if (mats[i].HasProperty("_BaseMap") && mats[i].GetTexture("_BaseMap") == null)
                        {
                            mats[i].SetTexture("_BaseMap", faceTex);
                            EditorUtility.SetDirty(mats[i]);
                            changed = true;
                        }
                    }
                    else if (eyesTex != null && (mn.Contains("eye") || mn.Contains("olho")))
                    {
                        if (mats[i].HasProperty("_BaseMap") && mats[i].GetTexture("_BaseMap") == null)
                        {
                            mats[i].SetTexture("_BaseMap", eyesTex);
                            EditorUtility.SetDirty(mats[i]);
                            changed = true;
                        }
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }

            // Normalize height to ~1.65m and compute head/neck framing from real bounds
            Bounds b = new Bounds(stageRoot.transform.position, Vector3.one);
            if (rends.Length > 0)
            {
                b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float h = b.size.y;
                if (h > 0.01f)
                {
                    float scale = 1.65f / h;
                    model.transform.localScale *= scale;
                    b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                }
                model.transform.position += new Vector3(
                    stageRoot.transform.position.x - b.center.x,
                    stageRoot.transform.position.y - b.min.y,
                    stageRoot.transform.position.z - b.center.z);
                b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            }

            // Head-to-neck/upper-shoulders framing (~84% of total height), camera on +Z facing her front face
            float headNeckY = b.min.y + b.size.y * 0.84f;
            Vector3 lookTarget = new Vector3(b.center.x, headNeckY, b.center.z);

            GameObject camGo = new GameObject("PortraitCamera");
            camGo.transform.SetParent(stageRoot.transform, false);
            camGo.transform.position = lookTarget + new Vector3(0f, 0.01f, 0.82f);
            camGo.transform.LookAt(lookTarget);

            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 10f;
            cam.targetTexture = rt;
            cam.depth = -2f;

            var urpData = cam.GetUniversalAdditionalCameraData();
            if (urpData != null) urpData.renderPostProcessing = false;

            // Front soft key light + subtle cool rim light
            GameObject keyLightGo = new GameObject("PortraitKeyLight");
            keyLightGo.transform.SetParent(stageRoot.transform, false);
            keyLightGo.transform.position = lookTarget + new Vector3(-0.45f, 0.35f, 1.25f);
            keyLightGo.transform.LookAt(lookTarget);
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Spot;
            keyLight.range = 6f;
            keyLight.spotAngle = 65f;
            keyLight.intensity = 7.0f;
            keyLight.color = new Color(0.96f, 0.93f, 0.90f, 1f);

            GameObject rimLightGo = new GameObject("PortraitRimLight");
            rimLightGo.transform.SetParent(stageRoot.transform, false);
            rimLightGo.transform.position = lookTarget + new Vector3(0.65f, 0.35f, -0.95f);
            rimLightGo.transform.LookAt(lookTarget);
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Spot;
            rimLight.range = 6f;
            rimLight.spotAngle = 65f;
            rimLight.intensity = 5.0f;
            rimLight.color = new Color(0.72f, 0.80f, 1.0f, 1f);

            // Display RawImage on the right side of Menu_Canvas over the damask wallpaper
            GameObject uiGo = new GameObject("ProtagonistPortrait_UI");
            uiGo.transform.SetParent(canvasTransform, false);
            var rawImg = uiGo.AddComponent<RawImage>();
            rawImg.texture = rt;
            rawImg.color = Color.white;
            rawImg.raycastTarget = false;

            var uiRt = uiGo.GetComponent<RectTransform>();
            uiRt.anchorMin = new Vector2(1f, 0.5f);
            uiRt.anchorMax = new Vector2(1f, 0.5f);
            uiRt.pivot = new Vector2(1f, 0.5f);
            uiRt.anchoredPosition = new Vector2(-70f, -20f);
            uiRt.sizeDelta = new Vector2(820f, 820f);
        }
    }
}
