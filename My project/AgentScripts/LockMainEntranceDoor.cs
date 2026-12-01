using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;

public static class LockMainEntranceDoor
{
    public static object Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);

        DoorController mainDoor = null;
        string matchedPath = "";
        foreach (var door in Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include))
        {
            string path = GetPath(door.transform);
            if (path.IndexOf("Door_MainEntrance", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                mainDoor = door;
                matchedPath = path;
                break;
            }
        }

        if (mainDoor == null)
        {
            return new { ok = false, error = "Door_MainEntrance DoorController not found in Game.unity." };
        }

        mainDoor.ConfigureLock(
            locked: true,
            keyId: "key_main_entrance",
            customLockedPrompt: "[E] Porta Principal (Trancada)",
            customLockedMessage: "A porta principal esta trancada. Preciso da chave para sair da mansao.");
        mainDoor.SetAllowEnemyOpen(false);
        EditorUtility.SetDirty(mainDoor);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return new
        {
            ok = mainDoor.IsLocked && mainDoor.RequiredKeyId == "key_main_entrance",
            matchedPath,
            isLocked = mainDoor.IsLocked,
            requiredKeyId = mainDoor.RequiredKeyId,
            allowEnemyOpen = mainDoor.AllowEnemyOpen
        };
    }

    private static string GetPath(Transform t)
    {
        return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
