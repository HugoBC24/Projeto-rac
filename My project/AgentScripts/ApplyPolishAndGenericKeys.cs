using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Editor.Audio;
using ProjectRac.Editor.Map;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;

public static class ApplyPolishAndGenericKeys
{
    public static string Execute()
    {
        var sb = new StringBuilder();

        MansionMaidRoomEventBuilder.BuildAll();
        MansionAtticBuilder.BuildAll();
        sb.AppendLine(MansionTextureApplierBuilder.ApplyAll());

        // Standardize ALL KeyItemPickup prompts/messages in scene so none reveal where the key is used
        int keysUpdated = 0;
        foreach (var k in Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include))
        {
            if (k == null) continue;
            var so = new SerializedObject(k);
            so.FindProperty("displayName").stringValue = "Chave";
            so.FindProperty("promptText").stringValue = "[E] Pegar Chave";
            so.FindProperty("collectedMessage").stringValue = "Voce pegou uma chave.";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(k);
            keysUpdated++;
        }

        // Standardize DoorController unlockPrompt in scene
        foreach (var d in Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include))
        {
            if (d == null) continue;
            var so = new SerializedObject(d);
            var up = so.FindProperty("unlockPrompt");
            if (up != null) up.stringValue = "[E] Usar Chave";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(d);
        }

        // Standardize CandlestickPuzzleManager solvedMessage in scene (no room name revealed)
        var cpm = Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
        if (cpm != null)
        {
            var so = new SerializedObject(cpm);
            so.FindProperty("solvedMessage").stringValue = "Os tres casticais destravaram um compartimento secreto no Hall!";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cpm);
        }

        sb.AppendLine($"Generic keys updated: {keysUpdated}");
        sb.AppendLine(MansionAudioWiringBuilder.WireAll());

        var scene = EditorSceneManager.GetActiveScene();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return sb.ToString();
    }
}
