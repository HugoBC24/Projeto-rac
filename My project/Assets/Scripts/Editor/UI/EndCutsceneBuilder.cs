using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using ProjectRac.UI;

namespace ProjectRac.Editor.UI
{
    public static class EndCutsceneBuilder
    {
        public const string EndCutsceneScenePath = "Assets/Scenes/EndCutscene.unity";
        private const string EndArtFolder = "Assets/Art/Cutscenes/End";
        private static readonly Color VNBoxFillColor = new Color(0.01f, 0.01f, 0.01f, 0.94f);
        private static readonly Color VNBorderColor = new Color(0.96f, 0.96f, 0.96f, 1f);

        [MenuItem("ProjectRac/UI/Build EndCutscene Scene")]
        public static string BuildScene()
        {
            string prevScene = EditorSceneManager.GetActiveScene().path;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var sprites = new Dictionary<int, Sprite>();
            for (int n = 8; n <= 13; n++)
            {
                string path = $"{EndArtFolder}/cutscene{n}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
                sprites[n] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/1499 Alde Manuce Pro Normal SDF.asset")
                              ?? TMP_Settings.defaultFontAsset;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera + EventSystem
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camObj.AddComponent<AudioListener>();

            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // Screen Canvas (1920x1080)
            var canvasObj = new GameObject("EndCutsceneCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Background Image
            Image bgImg = CreateFullScreenImage(canvasObj.transform, "CutsceneBackground", Color.black);
            bgImg.preserveAspect = false;

            // Glitch Ghost Overlay (for Glitch Effect Transition to cutscene12.png)
            Image ghostImg = CreateFullScreenImage(canvasObj.transform, "GlitchGhostOverlay", new Color(1f, 0.2f, 0.3f, 0f));
            ghostImg.gameObject.SetActive(false);

            // Fade Overlay (for White Fade-in and Fade-in transitions)
            Image fadeOverlay = CreateFullScreenImage(canvasObj.transform, "TransitionOverlay", Color.white);

            // Visual Novel Dialogue Box (bottom bar matching StartCutscene & Game)
            var boxObj = new GameObject("DialogueBox");
            boxObj.transform.SetParent(canvasObj.transform, false);
            var boxRt = boxObj.AddComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.06f, 0.04f);
            boxRt.anchorMax = new Vector2(0.94f, 0.28f);
            boxRt.offsetMin = boxRt.offsetMax = Vector2.zero;
            var boxImg = boxObj.AddComponent<Image>();
            boxImg.color = VNBoxFillColor;
            var boxOut = boxObj.AddComponent<Outline>();
            boxOut.effectColor = VNBorderColor;
            boxOut.effectDistance = new Vector2(2.5f, -2.5f);

            // Speaker Name Box
            var nameBox = new GameObject("SpeakerNameBox");
            nameBox.transform.SetParent(boxObj.transform, false);
            var nbRt = nameBox.AddComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0f, 1f);
            nbRt.anchorMax = new Vector2(0f, 1f);
            nbRt.pivot = new Vector2(0f, 0f);
            nbRt.anchoredPosition = new Vector2(24f, 8f);
            nbRt.sizeDelta = new Vector2(280f, 54f);
            nameBox.AddComponent<Image>().color = VNBoxFillColor;
            var nbOut = nameBox.AddComponent<Outline>();
            nbOut.effectColor = VNBorderColor;
            nbOut.effectDistance = new Vector2(2f, -2f);

            var nameTxtObj = new GameObject("SpeakerNameText");
            nameTxtObj.transform.SetParent(nameBox.transform, false);
            StretchFull(nameTxtObj.AddComponent<RectTransform>());
            var nameTmp = nameTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) nameTmp.font = font;
            nameTmp.fontSize = 30;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.alignment = TextAlignmentOptions.Center;
            nameTmp.color = new Color(0.96f, 0.88f, 0.72f, 1f);

            // Dialogue Body Text
            var bodyObj = new GameObject("DialogueText");
            bodyObj.transform.SetParent(boxObj.transform, false);
            var bodyRt = bodyObj.AddComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0.03f, 0.14f);
            bodyRt.anchorMax = new Vector2(0.95f, 0.88f);
            bodyRt.offsetMin = bodyRt.offsetMax = Vector2.zero;
            var bodyTmp = bodyObj.AddComponent<TextMeshProUGUI>();
            if (font != null) bodyTmp.font = font;
            bodyTmp.fontSize = 34;
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.color = Color.white;
            bodyTmp.textWrappingMode = TextWrappingModes.Normal;

            // Continue Indicator
            var indObj = new GameObject("ContinueIndicator");
            indObj.transform.SetParent(boxObj.transform, false);
            var indRt = indObj.AddComponent<RectTransform>();
            indRt.anchorMin = indRt.anchorMax = indRt.pivot = new Vector2(1f, 0f);
            indRt.anchoredPosition = new Vector2(-26f, 18f);
            indRt.sizeDelta = new Vector2(40f, 40f);
            var indTmp = indObj.AddComponent<TextMeshProUGUI>();
            if (font != null) indTmp.font = font;
            indTmp.text = "v";
            indTmp.fontSize = 26;
            indTmp.alignment = TextAlignmentOptions.Center;
            indTmp.color = Color.white;

            // Typing AudioSource (using VozProta or paper sound if available)
            var audioSrc = canvasObj.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            audioSrc.volume = 0.45f;
            audioSrc.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/VozProta.mp3");

            var beats = new List<EndCutsceneController.EndBeat>
            {
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[8],  transition = EndCutsceneController.TransitionKind.FadeFromWhite, speakerName = "Elita", dialogueText = "* Ofegante * Finalmente\u2026 finalm\u2014" },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[9],  transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "Elita", dialogueText = "Hm\u2026?" },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[10], transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "Elita", dialogueText = "Que p0rr\u2014" },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[10], transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "",      dialogueText = "N\u00e3o h\u00e1 nada." },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[10], transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "",      dialogueText = "Absolutamente nada al\u00e9m de um terreno baldio." },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[10], transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "",      dialogueText = "\u00c9 como se nunca tivesse existido uma casa ali." },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[11], transition = EndCutsceneController.TransitionKind.FadeIn,        speakerName = "",      dialogueText = "Como se nada existisse al\u00e9m de suas mem\u00f3rias." },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[12], transition = EndCutsceneController.TransitionKind.Glitch,        speakerName = "",      dialogueText = "Na verdade\u2026 ainda existem suas mem\u00f3rias?" },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[12], transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "",      dialogueText = "As pessoas do seu passado ainda residem dentro da sua cabe\u00e7a?" },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[12], transition = EndCutsceneController.TransitionKind.Cut,           speakerName = "",      dialogueText = "E as pessoas que fizeram mal a eles?" },
                new EndCutsceneController.EndBeat { backgroundSprite = sprites[13], transition = EndCutsceneController.TransitionKind.FadeIn,        speakerName = "",      dialogueText = "\u2026" }
            };

            var ctrl = canvasObj.AddComponent<EndCutsceneController>();
            ctrl.Configure(bgImg, fadeOverlay, ghostImg, nameBox, nameTmp, bodyTmp, indObj, beats, "Menu", audioSrc);
            EditorUtility.SetDirty(ctrl);

            EditorSceneManager.SaveScene(scene, EndCutsceneScenePath);
            EnsureEndCutsceneInBuildSettings();

            if (!string.IsNullOrEmpty(prevScene) && System.IO.File.Exists(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            int loaded = 0;
            foreach (var kv in sprites) if (kv.Value != null) loaded++;
            return $"EndCutscene.unity built: sprites={loaded}/6, beats={beats.Count}, buildScenes={EditorBuildSettings.scenes.Length}";
        }

        private static void EnsureEndCutsceneInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            foreach (var s in list)
            {
                if (s.path == EndCutsceneScenePath) { s.enabled = true; found = true; break; }
            }
            if (!found) list.Add(new EditorBuildSettingsScene(EndCutsceneScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static Image CreateFullScreenImage(Transform parent, string name, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
