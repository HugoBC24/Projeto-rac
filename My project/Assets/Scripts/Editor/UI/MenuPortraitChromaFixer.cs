using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ProjectRac.Editor.UI
{
    /// <summary>
    /// Surgically removes the black URP RenderTexture background behind the Menu protagonist
    /// using a chroma-key UI shader while preserving 100% of the user's exact transforms!
    /// </summary>
    public static class MenuPortraitChromaFixer
    {
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";
        private const string ShaderName = "UI/PortraitChromaKey";
        private const string MatDir = "Assets/Materials/UI";
        private const string MatPath = "Assets/Materials/UI/Mat_PortraitChromaKey.mat";

        [MenuItem("Tools/Fix Menu Portrait Transparency (In-Place, Keep Transforms)")]
        public static void ApplyInPlace()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "UI");

            Shader sh = Shader.Find(ShaderName);
            if (sh == null)
            {
                Debug.LogError($"[MenuPortraitChromaFixer] Shader '{ShaderName}' não encontrado.");
                return;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetFloat("_Threshold", 0.24f);
            mat.SetFloat("_Smoothness", 0.14f);
            mat.SetFloat("_Despill", 0.85f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);

            // 1. Update ONLY PortraitCamera background color -> pure chroma green (NEVER move or rotate it!)
            GameObject camGo = GameObject.Find("PortraitCamera");
            if (camGo != null && camGo.TryGetComponent<Camera>(out var cam))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 1f, 0f, 1f);
                cam.allowHDR = false;
                cam.allowMSAA = false;
                var urpData = cam.GetUniversalAdditionalCameraData();
                if (urpData != null) urpData.renderPostProcessing = false;
                EditorUtility.SetDirty(cam);
            }

            // 2. Apply ChromaKey material to ProtagonistPortrait_UI RawImage (NEVER touch its RectTransform!)
            GameObject uiGo = GameObject.Find("ProtagonistPortrait_UI");
            if (uiGo != null && uiGo.TryGetComponent<RawImage>(out var raw))
            {
                raw.material = mat;
                raw.color = Color.white;
                EditorUtility.SetDirty(raw);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MenuPortraitChromaFixer] Chroma-Key aplicado in-place em Menu.unity (zero posições alteradas)!");
        }
    }
}
