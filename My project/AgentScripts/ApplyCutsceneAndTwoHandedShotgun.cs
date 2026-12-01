using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Editor;
using ProjectRac.Editor.UI;
using ProjectRac.Weapons;

public static class ApplyCutsceneAndTwoHandedShotgun
{
    public static object Apply()
    {
        string previousScene = EditorSceneManager.GetActiveScene().path;

        // 1. Rebuild StartCutscene (and Menu)
        object cutsceneResult = MenuAndCutsceneBuilder.Apply();

        // 2. Generate two-handed Shotgun_Viewmodel prefab
        GameObject shotgunPrefab = ShotgunPrefabGenerator.GeneratePrefab();
        bool hasRightArm = shotgunPrefab != null && shotgunPrefab.transform.Find("PlayerArm_Right") != null;
        bool hasLeftArm = shotgunPrefab != null && shotgunPrefab.transform.Find("PlayerArm_Left") != null;

        // 3. Bind to ShotgunWeapon in Game.unity
        var gameScene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        var shotgun = Object.FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);
        bool shotgunBound = false;
        if (shotgun != null && shotgunPrefab != null)
        {
            shotgun.SetCustomViewmodelPrefab(shotgunPrefab);
            var so = new SerializedObject(shotgun);
            var offsetProp = so.FindProperty("viewmodelOffset");
            if (offsetProp != null) offsetProp.vector3Value = new Vector3(0.18f, -0.20f, 0.42f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shotgun);
            shotgunBound = true;
        }

        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);

        // 4. Verify StartCutsceneAudioSource
        var cutScene = EditorSceneManager.OpenScene("Assets/Scenes/StartCutscene.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("StartCutsceneCanvas");
        bool hasCutsceneAudio = canvas != null && canvas.GetComponent<AudioSource>() != null;
        bool hasNameBox = canvas != null && canvas.transform.Find("DialogueBox/NameBox") != null;
        bool hasBorderTop = canvas != null && canvas.transform.Find("DialogueBox/Border_Top") != null;

        if (!string.IsNullOrEmpty(previousScene) && System.IO.File.Exists(previousScene))
        {
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
        }

        return new
        {
            ok = shotgunPrefab != null && hasRightArm && hasLeftArm && shotgunBound && hasCutsceneAudio && !hasNameBox && hasBorderTop,
            cutsceneResult,
            hasRightArm,
            hasLeftArm,
            shotgunBound,
            hasCutsceneAudio,
            hasNameBox,
            hasBorderTop
        };
    }
}
