using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Editor.UI;
using ProjectRac.UI;

public static class ApplyFontAndVNLayerOrder
{
    public static string Execute()
    {
        var sb = new StringBuilder();

        // 1. Apply 1499 Alde Manuce Pro Normal font across Menu, StartCutscene, Game, Prefabs, and TMP Settings
        string fontReport = GlobalFontApplier.ApplyGlobalFont();
        sb.AppendLine(fontReport);

        // 2. Ensure Game.unity is open and reorder CharacterStage behind DialogueBoxBackdrop (without touching any text!)
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null)
        {
            var content = vn.transform.Find("ContentRoot");
            var stage = content != null ? content.Find("CharacterStage") : null;
            if (stage != null)
            {
                stage.SetAsFirstSibling();
                EditorUtility.SetDirty(stage);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                sb.AppendLine("ContentRoot new sibling order:");
                for (int i = 0; i < content.childCount; i++)
                {
                    sb.AppendLine($"  [{i}] {content.GetChild(i).name}");
                }
            }
            else
            {
                sb.AppendLine("WARNING: CharacterStage not found!");
            }
        }
        else
        {
            sb.AppendLine("WARNING: VisualNovelDialogueUI not found in Game.unity!");
        }

        return sb.ToString();
    }
}
