using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// Surgically replaces the Lavanderia save station's typewriter visual in-place
    /// with an open vintage leather-bound Diary + fountain pen, preserving the table
    /// and all other scene objects.
    /// </summary>
    public static class DiarySaveStationUpdater
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string MaterialsDir = "Assets/Materials/Props";
        private const string PaperClipPath = "Assets/Audios/SFX/sfx_paper_note.ogg";

        [MenuItem("Tools/Update Save Station to Diary (In-Place)")]
        public static void ApplyInPlace()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            var station = Object.FindAnyObjectByType<TypewriterSaveStation>(FindObjectsInactive.Include);
            if (station == null)
            {
                Debug.LogError("[DiarySaveStationUpdater] Nenhuma TypewriterSaveStation encontrada em Game.unity.");
                return;
            }

            EnsureMaterialsDir();
            Material leatherMat = GetOrCreateMaterial($"{MaterialsDir}/Diary_Leather.mat", new Color(0.24f, 0.08f, 0.07f, 1f), 0.25f);
            Material pageMat = GetOrCreateMaterial($"{MaterialsDir}/Diary_Paper.mat", new Color(0.89f, 0.84f, 0.72f, 1f), 0.1f);
            Material pageEdgeMat = GetOrCreateMaterial($"{MaterialsDir}/Diary_PageEdge.mat", new Color(0.76f, 0.70f, 0.56f, 1f), 0.1f);
            Material ribbonMat = GetOrCreateMaterial($"{MaterialsDir}/Diary_Ribbon.mat", new Color(0.58f, 0.09f, 0.09f, 1f), 0.2f);
            Material penBodyMat = GetOrCreateMaterial($"{MaterialsDir}/Diary_PenBody.mat", new Color(0.10f, 0.10f, 0.12f, 1f), 0.55f);
            Material brassMat = GetOrCreateMaterial($"{MaterialsDir}/Diary_Brass.mat", new Color(0.78f, 0.62f, 0.24f, 1f), 0.7f);

            // Locate or create VisualRoot under the station
            Transform visualRoot = station.transform.Find("VisualRoot");
            if (visualRoot == null)
            {
                var vr = new GameObject("VisualRoot");
                vr.transform.SetParent(station.transform, false);
                visualRoot = vr.transform;
            }

            // Clear only the old typewriter placeholder meshes inside VisualRoot
            for (int i = visualRoot.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
            }

            // Build an open vintage diary resting flat on the desk (slightly angled toward player)
            var diaryPivot = new GameObject("Diary_OpenBook");
            diaryPivot.transform.SetParent(visualRoot, false);
            diaryPivot.transform.localPosition = new Vector3(-0.03f, 0.0f, 0.02f);
            diaryPivot.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);

            // Leather back covers (left & right wings slightly angled up from spine)
            CreateBox(diaryPivot.transform, "Cover_Spine", new Vector3(0f, 0.010f, 0f), new Vector3(0.055f, 0.016f, 0.275f), Quaternion.identity, leatherMat);
            CreateBox(diaryPivot.transform, "Cover_Left", new Vector3(-0.115f, 0.012f, 0f), new Vector3(0.195f, 0.012f, 0.275f), Quaternion.Euler(0f, 0f, -3f), leatherMat);
            CreateBox(diaryPivot.transform, "Cover_Right", new Vector3(0.115f, 0.012f, 0f), new Vector3(0.195f, 0.012f, 0.275f), Quaternion.Euler(0f, 0f, 3f), leatherMat);

            // Stacked aged page blocks
            CreateBox(diaryPivot.transform, "Pages_LeftBlock", new Vector3(-0.105f, 0.028f, 0f), new Vector3(0.175f, 0.022f, 0.252f), Quaternion.Euler(0f, 0f, -4f), pageEdgeMat);
            CreateBox(diaryPivot.transform, "Pages_RightBlock", new Vector3(0.105f, 0.028f, 0f), new Vector3(0.175f, 0.022f, 0.252f), Quaternion.Euler(0f, 0f, 4f), pageEdgeMat);

            // Top crisp cream open pages
            CreateBox(diaryPivot.transform, "Page_LeftTop", new Vector3(-0.102f, 0.041f, 0f), new Vector3(0.172f, 0.004f, 0.248f), Quaternion.Euler(0f, 0f, -5f), pageMat);
            CreateBox(diaryPivot.transform, "Page_RightTop", new Vector3(0.102f, 0.041f, 0f), new Vector3(0.172f, 0.004f, 0.248f), Quaternion.Euler(0f, 0f, 5f), pageMat);

            // Red silk bookmark ribbon draped over right page
            CreateBox(diaryPivot.transform, "Bookmark_Ribbon", new Vector3(0.035f, 0.043f, -0.02f), new Vector3(0.014f, 0.003f, 0.295f), Quaternion.Euler(0f, 7f, 4f), ribbonMat);

            // Brass corner accents on cover
            CreateBox(diaryPivot.transform, "Brass_Corner_FL", new Vector3(-0.205f, 0.014f, 0.128f), new Vector3(0.022f, 0.015f, 0.022f), Quaternion.identity, brassMat);
            CreateBox(diaryPivot.transform, "Brass_Corner_FR", new Vector3(0.205f, 0.014f, 0.128f), new Vector3(0.022f, 0.015f, 0.022f), Quaternion.identity, brassMat);

            // Fountain pen resting next to the diary
            var penPivot = new GameObject("FountainPen");
            penPivot.transform.SetParent(visualRoot, false);
            penPivot.transform.localPosition = new Vector3(0.24f, 0.012f, 0.03f);
            penPivot.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            CreateBox(penPivot.transform, "Pen_Barrel", new Vector3(0f, 0f, 0f), new Vector3(0.014f, 0.014f, 0.165f), Quaternion.identity, penBodyMat);
            CreateBox(penPivot.transform, "Pen_Ring", new Vector3(0f, 0f, 0.03f), new Vector3(0.016f, 0.016f, 0.012f), Quaternion.identity, brassMat);
            CreateBox(penPivot.transform, "Pen_Nib", new Vector3(0f, 0f, 0.095f), new Vector3(0.009f, 0.006f, 0.028f), Quaternion.identity, brassMat);

            // Adjust BoxCollider to nicely frame the diary + pen
            var col = station.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.center = new Vector3(0.02f, 0.05f, 0.02f);
                col.size = new Vector3(0.58f, 0.14f, 0.38f);
            }

            // Update TypewriterSaveStation serialized fields for Diary prompts, note text and paper audio
            var so = new SerializedObject(station);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("firstReadPromptText").stringValue = "[E] Ler Diário";
            so.FindProperty("promptText").stringValue = "[E] Salvar Jogo (Diário)";
            so.FindProperty("savedMessage").stringValue = "Progresso registrado no Diário!";
            so.FindProperty("diaryNoteTitle").stringValue = "DIÁRIO";
            so.FindProperty("diaryIntroText").stringValue =
                "As páginas deste diário estão quase em branco...\n\n" +
                "Posso anotar aqui tudo o que descobrir nesta mansão para não perder minhas memórias.\n\n" +
                "(Interaja novamente com o Diário sempre que quiser salvar seu progresso.)";

            AudioClip paperClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PaperClipPath);
            if (paperClip != null)
            {
                so.FindProperty("openDiarySound").objectReferenceValue = paperClip;
                so.FindProperty("saveSound").objectReferenceValue = paperClip;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(station);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[DiarySaveStationUpdater] Estação de save atualizada para Diário com sucesso em Game.unity!");
        }

        private static void EnsureMaterialsDir()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MaterialsDir))
                AssetDatabase.CreateFolder("Assets/Materials", "Props");
        }

        private static Material GetOrCreateMaterial(string assetPath, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }
    }
}
