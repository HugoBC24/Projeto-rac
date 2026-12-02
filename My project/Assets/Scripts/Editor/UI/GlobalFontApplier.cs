using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

namespace ProjectRac.Editor.UI
{
    public static class GlobalFontApplier
    {
        public const string SourceFontPath = "Assets/Fonts/1499AldeManuceProNormal.ttf";
        public const string TargetFontAssetPath = "Assets/Fonts/1499AldeManuceProNormal SDF.asset";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        private static readonly string[] ScenePaths =
        {
            "Assets/Scenes/Menu.unity",
            "Assets/Scenes/StartCutscene.unity",
            "Assets/Scenes/Game.unity"
        };

        [MenuItem("ProjectRac/UI/Apply Global Game Font (1499 Alde Manuce Pro)")]
        public static string ApplyGlobalFont()
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            }

            if (sourceFont == null)
            {
                return $"ERROR: Source font not found at {SourceFontPath}";
            }

            TMP_FontAsset fontAsset = EnsureDynamicTMPFontAsset(sourceFont);
            if (fontAsset == null)
            {
                return "ERROR: Failed to create TMP_FontAsset.";
            }

            UpdateTmpDefaultSettings(fontAsset);

            string activeScenePath = EditorSceneManager.GetActiveScene().path;
            int totalTmpUpdated = 0;
            int totalLegacyUpdated = 0;
            var summary = new List<string>();

            foreach (string scenePath in ScenePaths)
            {
                if (!File.Exists(scenePath)) continue;

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int sceneTmp = 0;
                int sceneLegacy = 0;

                // Update ONLY the font reference; never touch any .text string.
                var tmps = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
                for (int i = 0; i < tmps.Length; i++)
                {
                    if (tmps[i] == null) continue;
                    tmps[i].font = fontAsset;
                    EditorUtility.SetDirty(tmps[i]);
                    sceneTmp++;
                }

                var legacyTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
                for (int i = 0; i < legacyTexts.Length; i++)
                {
                    if (legacyTexts[i] == null) continue;
                    legacyTexts[i].font = sourceFont;
                    EditorUtility.SetDirty(legacyTexts[i]);
                    sceneLegacy++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                totalTmpUpdated += sceneTmp;
                totalLegacyUpdated += sceneLegacy;
                summary.Add($"{Path.GetFileName(scenePath)}: TMP={sceneTmp}, Legacy={sceneLegacy}");
            }

            int prefabTmpUpdated = ApplyToPrefabs(fontAsset, sourceFont);

            if (!string.IsNullOrEmpty(activeScenePath) && File.Exists(activeScenePath))
            {
                EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            string report = $"GlobalFontApplier OK | Font={fontAsset.name} | TotalTMP={totalTmpUpdated} | PrefabTMP={prefabTmpUpdated} | Legacy={totalLegacyUpdated} | {string.Join(" | ", summary)}";
            Debug.Log("[GlobalFontApplier] " + report);
            return report;
        }

        private static TMP_FontAsset EnsureDynamicTMPFontAsset(Font sourceFont)
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TargetFontAssetPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null)
            {
                EnsureFallbackFont(existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(TargetFontAssetPath);
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 90,
                atlasPadding: 9,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            if (fontAsset == null) return null;

            fontAsset.name = "1499AldeManuceProNormal SDF";
            AssetDatabase.CreateAsset(fontAsset, TargetFontAssetPath);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                    {
                        fontAsset.atlasTextures[i].name = $"{fontAsset.name} Atlas {i}";
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                    }
                }
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{fontAsset.name} Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EnsureFallbackFont(fontAsset);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(TargetFontAssetPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TargetFontAssetPath);
        }

        private static void EnsureFallbackFont(TMP_FontAsset fontAsset)
        {
            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (fallback == null || fallback == fontAsset) return;

            if (fontAsset.fallbackFontAssetTable == null)
            {
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }
            if (!fontAsset.fallbackFontAssetTable.Contains(fallback))
            {
                fontAsset.fallbackFontAssetTable.Add(fallback);
            }
        }

        private static void UpdateTmpDefaultSettings(TMP_FontAsset fontAsset)
        {
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var defaultProp = so.FindProperty("m_defaultFontAsset");
            if (defaultProp != null)
            {
                defaultProp.objectReferenceValue = fontAsset;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
        }

        private static int ApplyToPrefabs(TMP_FontAsset fontAsset, Font sourceFont)
        {
            int count = 0;
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                var tmps = prefab.GetComponentsInChildren<TMP_Text>(true);
                var legs = prefab.GetComponentsInChildren<Text>(true);
                if (tmps.Length == 0 && legs.Length == 0) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        t.font = fontAsset;
                        count++;
                    }
                    foreach (var l in root.GetComponentsInChildren<Text>(true))
                    {
                        l.font = sourceFont;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }
    }
}
