using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectRac.Effects;
using ProjectRac.Interaction;
using ProjectRac.UI;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.UI
{
    public static class HUDAndTMPMigrationBuilder
    {
        [MenuItem("ProjectRac/UI/Apply HUD Minimalist, Vignette, Reload Ring & TMP Migration")]
        public static object Apply()
        {
            EnsureTMPEssentialResources();

            // 1. Remove Health & Stamina HUD bars from scene
            int removedBars = 0;
            var healthBars = Object.FindObjectsByType<PlayerHealthBarUI>(FindObjectsInactive.Include);
            for (int i = 0; i < healthBars.Length; i++)
            {
                if (healthBars[i] != null) { Undo.DestroyObjectImmediate(healthBars[i].gameObject); removedBars++; }
            }
            var staminaBars = Object.FindObjectsByType<StaminaBarUI>(FindObjectsInactive.Include);
            for (int i = 0; i < staminaBars.Length; i++)
            {
                if (staminaBars[i] != null) { Undo.DestroyObjectImmediate(staminaBars[i].gameObject); removedBars++; }
            }

            // 2. Convert EVERY legacy UnityEngine.UI.Text in scene to TextMeshProUGUI
            TMP_FontAsset defaultFont = null;
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length == 0) guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0) defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

            int convertedTexts = 0;
            var legacyTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            for (int i = 0; i < legacyTexts.Length; i++)
            {
                Text legacy = legacyTexts[i];
                if (legacy == null) continue;
                ConvertLegacyTextToTMP(legacy, defaultFont);
                convertedTexts++;
            }

            // 3. Rebind all TMP references on scene UI components
            RebindAmmoHUD();
            RebindCrosshairHUD();
            RebindNoteInspectionUI();
            RebindVisualNovelUI();
            RebindIntroDoorDirector();

            // 4. Setup centered white ShotgunReloadRadialUI on PlayerHUDCanvas
            bool reloadRingReady = EnsureShotgunReloadRadialUI();

            // 5. Setup DamageVignettePostProcess on scene
            bool damageVignetteReady = EnsureDamageVignette();

            int remainingLegacyTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include).Length;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            return new
            {
                ok = remainingLegacyTexts == 0 && reloadRingReady && damageVignetteReady,
                removedBars,
                convertedTexts,
                remainingLegacyTexts,
                hasDefaultTMPFont = defaultFont != null,
                reloadRingReady,
                damageVignetteReady
            };
        }

        private static void EnsureTMPEssentialResources()
        {
            if (Directory.Exists("Assets/TextMesh Pro/Resources")) return;

            string pkgPath = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (File.Exists(pkgPath))
            {
                AssetDatabase.ImportPackage(pkgPath, false);
                AssetDatabase.Refresh();
            }
        }

        private static TextMeshProUGUI ConvertLegacyTextToTMP(Text legacy, TMP_FontAsset font)
        {
            GameObject go = legacy.gameObject;
            string content = legacy.text;
            float size = legacy.fontSize;
            Color color = legacy.color;
            bool raycast = legacy.raycastTarget;
            TextAlignmentOptions align = MapAlignment(legacy.alignment);
            FontStyles style = MapStyle(legacy.fontStyle);

            Object.DestroyImmediate(legacy);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = raycast;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            EditorUtility.SetDirty(tmp);
            return tmp;
        }

        private static void RebindAmmoHUD()
        {
            var ammo = Object.FindAnyObjectByType<AmmoHUD>(FindObjectsInactive.Include);
            if (ammo == null) return;

            var bg = ammo.GetComponent<Image>();
            if (bg != null) bg.enabled = false;
            var outline = ammo.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;

            var nameT = ammo.transform.Find("WeaponName")?.GetComponent<TMP_Text>();
            var countT = ammo.transform.Find("AmmoCount")?.GetComponent<TMP_Text>();
            var reloadT = ammo.transform.Find("ReloadStatus")?.GetComponent<TMP_Text>();
            if (nameT != null) nameT.gameObject.SetActive(false);
            if (reloadT != null) reloadT.gameObject.SetActive(false);
            if (countT != null)
            {
                countT.fontSize = 32;
                countT.alignment = TextAlignmentOptions.Center;
            }

            ammo.BindComponents(ammo.GetComponent<CanvasGroup>(), bg, nameT, countT, reloadT);
            EditorUtility.SetDirty(ammo);
        }

        private static void RebindCrosshairHUD()
        {
            var ch = Object.FindAnyObjectByType<CrosshairHUD>(FindObjectsInactive.Include);
            if (ch == null) return;
            ch.BindComponents(ch.GetComponent<Image>() ?? ch.GetComponentInChildren<Image>(), ch.GetComponentInChildren<TMP_Text>(true));
            EditorUtility.SetDirty(ch);
        }

        private static void RebindNoteInspectionUI()
        {
            var note = Object.FindAnyObjectByType<NoteInspectionUI>(FindObjectsInactive.Include);
            if (note == null) return;
            var backdrop = note.transform.Find("Backdrop")?.gameObject ?? note.gameObject;
            var title = note.transform.Find("Backdrop/PaperCard/TitleText")?.GetComponent<TMP_Text>();
            var body = note.transform.Find("Backdrop/PaperCard/BodyText")?.GetComponent<TMP_Text>();
            var hint = note.transform.Find("Backdrop/PaperCard/HintText")?.GetComponent<TMP_Text>();
            note.BindComponents(backdrop, title, body, hint);
            EditorUtility.SetDirty(note);
        }

        private static void RebindVisualNovelUI()
        {
            var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            if (vn == null) return;
            var so = new SerializedObject(vn);
            TMP_Text nameT = null, bodyT = null;
            var allTexts = vn.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i].name == "SpeakerNameText") nameT = allTexts[i];
                else if (allTexts[i].name == "DialogueText") bodyT = allTexts[i];
            }
            if (nameT != null) so.FindProperty("speakerNameText").objectReferenceValue = nameT;
            if (bodyT != null) so.FindProperty("dialogueText").objectReferenceValue = bodyT;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(vn);
        }

        private static void RebindIntroDoorDirector()
        {
            var dir = Object.FindAnyObjectByType<IntroDialogueDoorDirector>(FindObjectsInactive.Include);
            if (dir == null) return;
            var so = new SerializedObject(dir);
            var label = dir.GetComponentInChildren<TMP_Text>(true);
            if (label != null) so.FindProperty("doorTextLabel").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dir);
        }

        private static bool EnsureShotgunReloadRadialUI()
        {
            Canvas hudCanvas = GameObject.Find("PlayerHUDCanvas")?.GetComponent<Canvas>();
            if (hudCanvas == null) hudCanvas = Object.FindAnyObjectByType<Canvas>();
            if (hudCanvas == null) return false;

            Transform existing = hudCanvas.transform.Find("ShotgunReloadRing");
            GameObject ringObj = existing != null ? existing.gameObject : new GameObject("ShotgunReloadRing");
            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(ringObj, "Create ShotgunReloadRing");
                ringObj.transform.SetParent(hudCanvas.transform, false);
            }

            var rt = ringObj.GetComponent<RectTransform>();
            if (rt == null) rt = ringObj.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(68f, 68f);

            var img = ringObj.GetComponent<Image>();
            if (img == null) img = ringObj.AddComponent<Image>();
            img.color = Color.white;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = true;
            img.raycastTarget = false;
            img.enabled = false;

            var radialUI = ringObj.GetComponent<ShotgunReloadRadialUI>();
            if (radialUI == null) radialUI = ringObj.AddComponent<ShotgunReloadRadialUI>();
            var shotgun = Object.FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);
            radialUI.BindComponents(img, shotgun);
            EditorUtility.SetDirty(radialUI);
            return true;
        }

        private static bool EnsureDamageVignette()
        {
            var existing = Object.FindAnyObjectByType<DamageVignettePostProcess>(FindObjectsInactive.Include);
            if (existing != null) return true;

            GameObject obj = new GameObject("DamageVignetteVolume");
            Undo.RegisterCreatedObjectUndo(obj, "Create DamageVignetteVolume");
            obj.AddComponent<DamageVignettePostProcess>();
            return true;
        }

        private static TextAlignmentOptions MapAlignment(TextAnchor a)
        {
            return a switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.UpperCenter => TextAlignmentOptions.Top,
                TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
                TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
                TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
                TextAnchor.MiddleRight => TextAlignmentOptions.Right,
                TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
                TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
                TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
                _ => TextAlignmentOptions.Center
            };
        }

        private static FontStyles MapStyle(FontStyle s)
        {
            return s switch
            {
                FontStyle.Bold => FontStyles.Bold,
                FontStyle.Italic => FontStyles.Italic,
                FontStyle.BoldAndItalic => FontStyles.Bold | FontStyles.Italic,
                _ => FontStyles.Normal
            };
        }
    }
}
