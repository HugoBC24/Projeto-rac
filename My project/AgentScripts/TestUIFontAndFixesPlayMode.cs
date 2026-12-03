using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectRac.Interaction;
using ProjectRac.UI;

public static class TestUIFontAndFixesPlayMode
{
    public static string RunAllChecks()
    {
        var sb = new StringBuilder();

        // 1. Verify global TMP font
        string defaultFontName = TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset.name : "null";
        sb.AppendLine($"Check 1 (TMP Default Font): {defaultFontName}");
        if (defaultFontName != "1499AldeManuceProNormal SDF") return "FAIL Check 1\n" + sb;

        var tmps = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        int wrongFont = 0;
        foreach (var t in tmps)
        {
            if (t.font == null || t.font.name != "1499AldeManuceProNormal SDF") wrongFont++;
        }
        sb.AppendLine($"Check 1b (Scene TMP_Text count={tmps.Length}): wrongFont={wrongFont}");
        if (wrongFont > 0) return "FAIL Check 1b\n" + sb;

        // 2. Verify VN CharacterStage is behind DialogueBoxBackdrop
        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn == null) return "FAIL: VN UI not found";
        var content = vn.transform.Find("ContentRoot");
        int stageIdx = content.Find("CharacterStage").GetSiblingIndex();
        int boxIdx = content.Find("DialogueBoxBackdrop").GetSiblingIndex();
        sb.AppendLine($"Check 2 (VN Layer Order): CharacterStage={stageIdx}, DialogueBoxBackdrop={boxIdx}");
        if (stageIdx >= boxIdx) return "FAIL Check 2\n" + sb;

        // 3. Verify spriteBoss renders at full 945px height with proportional width (~755px)
        Sprite bossSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/VN/spriteBoss.png");
        if (bossSprite == null) return "FAIL: spriteBoss.png not loaded";

        var testLines = new List<VisualNovelDialogueLine>
        {
            new VisualNovelDialogueLine
            {
                speakerName = "Boss",
                speakerNameColor = Color.white,
                text = "Test",
                characterSprite = bossSprite,
                slot = CharacterSlot.Right,
                keepOtherCharacters = false
            }
        };
        vn.StartDialogue(testLines);

        var rightPortrait = content.Find("CharacterStage/RightPortrait")?.GetComponent<Image>();
        Vector2 bossSize = rightPortrait != null ? rightPortrait.rectTransform.sizeDelta : Vector2.zero;
        sb.AppendLine($"Check 3 (spriteBoss Rect): sizeDelta=({bossSize.x:F1}, {bossSize.y:F1}) (expected ~754.9 x 945.0)");
        vn.SkipDialogue();

        if (Mathf.Abs(bossSize.y - 945f) > 1f || bossSize.x < 700f) return "FAIL Check 3\n" + sb;

        // 4. Verify NoteInspectionUI cannot reopen in the same frame after CloseNote()
        var noteUI = Object.FindAnyObjectByType<NoteInspectionUI>(FindObjectsInactive.Include);
        var anyNote = Object.FindAnyObjectByType<InspectableNote>(FindObjectsInactive.Include);
        if (noteUI == null || anyNote == null) return "FAIL: NoteUI or Note not found";

        anyNote.Interact();
        bool openedOk = NoteInspectionUI.IsInspecting;
        noteUI.CloseNote();
        bool closedOk = !NoteInspectionUI.IsInspecting;
        // Simulate PlayerInteraction calling Interact() in the exact same frame
        anyNote.Interact();
        bool stayedClosedSameFrame = !NoteInspectionUI.IsInspecting;
        sb.AppendLine($"Check 4 (Note E-Close Race): openedOk={openedOk}, closedOk={closedOk}, stayedClosedSameFrame={stayedClosedSameFrame}");

        if (!openedOk || !closedOk || !stayedClosedSameFrame) return "FAIL Check 4\n" + sb;

        return "ALL_UI_FIX_CHECKS_PASS\n" + sb;
    }
}
