using System.Collections.Generic;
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
    public static class MenuAndCutsceneBuilder
    {
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";
        private const string CutsceneScenePath = "Assets/Scenes/StartCutscene.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string ArtFolder = "Assets/Art/Cutscenes/Start";

        [MenuItem("ProjectRac/UI/Build Menu & StartCutscene Scenes")]
        public static object Apply()
        {
            string previousScene = EditorSceneManager.GetActiveScene().path;

            Sprite[] sprites = ImportCutsceneSprites();
            TMP_FontAsset font = FindDefaultTMPFont();

            BuildMenuScene(font);
            int beatCount = BuildStartCutsceneScene(sprites, font);
            ConfigureBuildSettings();

            if (!string.IsNullOrEmpty(previousScene) && System.IO.File.Exists(previousScene))
            {
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
            }

            return new
            {
                ok = sprites.Length == 7 && beatCount == 16,
                loadedSprites = CountNonNull(sprites),
                beatCount,
                hasFont = font != null,
                buildScenes = EditorBuildSettings.scenes.Length
            };
        }

        private static Sprite[] ImportCutsceneSprites()
        {
            AssetDatabase.Refresh();
            var sprites = new Sprite[7];
            for (int i = 0; i < 7; i++)
            {
                string path = $"{ArtFolder}/cutscene{i + 1}.jpg";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.mipmapEnabled = false;
                        importer.SaveAndReimport();
                    }
                }
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sprites;
        }

        private static void BuildMenuScene(TMP_FontAsset font)
        {
            var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            EnsureCameraAndEventSystem();

            GameObject oldCanvas = GameObject.Find("MainMenuCanvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            GameObject canvasObj = CreateScreenCanvas("MainMenuCanvas", 10);
            var controller = canvasObj.AddComponent<MainMenuController>();

            GameObject buttonColumn = new GameObject("MenuButtons");
            buttonColumn.transform.SetParent(canvasObj.transform, false);
            var colRt = buttonColumn.AddComponent<RectTransform>();
            colRt.anchorMin = colRt.anchorMax = colRt.pivot = new Vector2(0.5f, 0.5f);
            colRt.anchoredPosition = new Vector2(0f, -60f);
            colRt.sizeDelta = new Vector2(320f, 180f);

            var layout = buttonColumn.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Button playBtn = CreateMenuButton(buttonColumn.transform, "PlayButton", "PLAY", font);
            UnityEventTools.AddPersistentListener(playBtn.onClick, controller.PlayGame);

            Button quitBtn = CreateMenuButton(buttonColumn.transform, "QuitButton", "SAIR", font);
            UnityEventTools.AddPersistentListener(quitBtn.onClick, controller.QuitGame);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            var rt = btnObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, 64f);

            var img = btnObj.AddComponent<Image>();
            img.color = new Color(0.08f, 0.08f, 0.10f, 0.88f);

            var outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.92f, 0.92f, 0.95f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.82f, 0.86f, 0.95f, 1f);
            colors.pressedColor = new Color(0.65f, 0.70f, 0.82f, 1f);
            btn.colors = colors;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            StretchFull(txtObj.AddComponent<RectTransform>());
            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 30;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            return btn;
        }

        private static int BuildStartCutsceneScene(Sprite[] sprites, TMP_FontAsset font)
        {
            var scene = EditorSceneManager.OpenScene(CutsceneScenePath, OpenSceneMode.Single);
            EnsureCameraAndEventSystem();

            GameObject oldCanvas = GameObject.Find("StartCutsceneCanvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            GameObject canvasObj = CreateScreenCanvas("StartCutsceneCanvas", 10);

            // Fullscreen background image
            GameObject bgObj = new GameObject("CutsceneBackground");
            bgObj.transform.SetParent(canvasObj.transform, false);
            StretchFull(bgObj.AddComponent<RectTransform>());
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;

            // Visual Novel dialogue box at bottom
            GameObject boxObj = new GameObject("DialogueBox");
            boxObj.transform.SetParent(canvasObj.transform, false);
            var boxRt = boxObj.AddComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.06f, 0.04f);
            boxRt.anchorMax = new Vector2(0.94f, 0.28f);
            boxRt.offsetMin = Vector2.zero;
            boxRt.offsetMax = Vector2.zero;
            var boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.05f, 0.05f, 0.07f, 0.88f);
            boxImg.raycastTarget = false;
            var boxOutline = boxObj.AddComponent<Outline>();
            boxOutline.effectColor = new Color(0.95f, 0.95f, 0.98f, 0.9f);
            boxOutline.effectDistance = new Vector2(2f, -2f);

            // Speaker name box
            GameObject nameBox = new GameObject("NameBox");
            nameBox.transform.SetParent(boxObj.transform, false);
            var nameRt = nameBox.AddComponent<RectTransform>();
            nameRt.anchorMin = nameRt.anchorMax = new Vector2(0f, 1f);
            nameRt.pivot = new Vector2(0f, 0f);
            nameRt.anchoredPosition = new Vector2(24f, 6f);
            nameRt.sizeDelta = new Vector2(260f, 48f);
            var nameBg = nameBox.AddComponent<Image>();
            nameBg.color = new Color(0.05f, 0.05f, 0.07f, 0.94f);
            nameBg.raycastTarget = false;
            var nameOutline = nameBox.AddComponent<Outline>();
            nameOutline.effectColor = new Color(0.95f, 0.95f, 0.98f, 0.9f);
            nameOutline.effectDistance = new Vector2(2f, -2f);

            GameObject nameTxtObj = new GameObject("SpeakerNameText");
            nameTxtObj.transform.SetParent(nameBox.transform, false);
            StretchFull(nameTxtObj.AddComponent<RectTransform>());
            var nameTmp = nameTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) nameTmp.font = font;
            nameTmp.fontSize = 26;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.alignment = TextAlignmentOptions.Center;
            nameTmp.color = Color.white;
            nameTmp.raycastTarget = false;
            nameBox.SetActive(false);

            // Body text
            GameObject bodyObj = new GameObject("DialogueText");
            bodyObj.transform.SetParent(boxObj.transform, false);
            var bodyRt = bodyObj.AddComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(36f, 28f);
            bodyRt.offsetMax = new Vector2(-36f, -24f);
            var bodyTmp = bodyObj.AddComponent<TextMeshProUGUI>();
            if (font != null) bodyTmp.font = font;
            bodyTmp.fontSize = 30;
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.color = Color.white;
            bodyTmp.textWrappingMode = TextWrappingModes.Normal;
            bodyTmp.raycastTarget = false;

            // Continue indicator
            GameObject indObj = new GameObject("ContinueIndicator");
            indObj.transform.SetParent(boxObj.transform, false);
            var indRt = indObj.AddComponent<RectTransform>();
            indRt.anchorMin = indRt.anchorMax = new Vector2(1f, 0f);
            indRt.pivot = new Vector2(1f, 0f);
            indRt.anchoredPosition = new Vector2(-24f, 12f);
            indRt.sizeDelta = new Vector2(40f, 30f);
            var indTmp = indObj.AddComponent<TextMeshProUGUI>();
            if (font != null) indTmp.font = font;
            indTmp.text = "▼";
            indTmp.fontSize = 22;
            indTmp.alignment = TextAlignmentOptions.Center;
            indTmp.color = Color.white;
            indTmp.raycastTarget = false;

            var beats = BuildCutsceneBeats(sprites);
            var controller = canvasObj.AddComponent<StartCutsceneController>();
            controller.Configure(bgImg, nameBox, nameTmp, bodyTmp, indObj, beats, "Game");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return beats.Count;
        }

        private static List<StartCutsceneController.CutsceneBeat> BuildCutsceneBeats(Sprite[] s)
        {
            return new List<StartCutsceneController.CutsceneBeat>
            {
                Beat(s[0], false, "", "Em seu quarto ensolarado, Elita está em reflexão constante em meio às suas memórias do passado."),
                Beat(s[1], false, "", "Ela recebeu uma carta."),
                Beat(s[1], false, "", "Nela, dizia-se que sua antiga casa seria demolida em 30 dias e que, caso tivesse algum pertence, ainda seria possível recuperá-lo antes de sua destruição."),
                Beat(s[2], false, "", "No começo, procrastinou; relutou em voltar àquele velho local."),
                Beat(s[2], false, "", "Mas, olhando para o horizonte, resolveu ir até lá por pura nostalgia."),
                Beat(s[3], false, "", "Elita chega até lá."),
                Beat(s[4], false, "", "Olha com coragem antes de entrar."),
                Beat(s[4], false, "", "Pensando se talvez visitar o passado fosse a escolha certa."),
                Beat(s[5], false, "", "Agarra a maçaneta gélida e desgastada da porta pela qual costumava entrar e sair para brincar em seu jardim."),
                Beat(s[6], false, "", "* Creck *"),
                Beat(s[6], false, "Elita", "Ué? Já estava aberta? Que falta de respo—"),
                Beat(null, true, "", "De repente, Elita é engolida pelo choque de um mundo novo."),
                Beat(null, true, "", "Aquela era sua casa mesmo? Ela tinha certeza de que sim, até colocar os pés para dentro."),
                Beat(null, true, "", "A casa estava extremamente velha e diferente, como se tivesse parado no tempo, mesmo com seus pais pagando anualmente para que estivesse bem cuidada."),
                Beat(null, true, "", "De repente, a porta se fecha agressivamente atrás dela. Ela tenta abri-la desesperadamente, tomada pelo medo, mas não há como destrancá-la sem a chave."),
                Beat(null, true, "Elita", "M-mas O QUÊ? SÉRIO ISSO? Espero que tenha alguma chave por aqui, pelo menos.")
            };
        }

        private static StartCutsceneController.CutsceneBeat Beat(Sprite sp, bool black, string speaker, string text)
        {
            return new StartCutsceneController.CutsceneBeat
            {
                backgroundSprite = sp,
                useBlackScreen = black,
                speakerName = speaker,
                dialogueText = text
            };
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(CutsceneScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
        }

        private static GameObject CreateScreenCanvas(string name, int sortOrder)
        {
            GameObject canvasObj = new GameObject(name);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static void EnsureCameraAndEventSystem()
        {
            if (Object.FindAnyObjectByType<Camera>() == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                var cam = camObj.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static TMP_FontAsset FindDefaultTMPFont()
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length == 0) guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static int CountNonNull(Sprite[] arr)
        {
            int c = 0;
            for (int i = 0; i < arr.Length; i++) if (arr[i] != null) c++;
            return c;
        }
    }
}
