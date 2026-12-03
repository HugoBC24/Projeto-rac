using System.Text;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Puzzle;
using ProjectRac.UI;

public static class TestMaidRoomAndAudioPlayMode
{
    public static string TriggerAndCheck()
    {
        var sb = new StringBuilder();

        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        var maidTrigger = Object.FindAnyObjectByType<MaidRoomEncounterTrigger>(FindObjectsInactive.Include);
        if (maidTrigger == null) return "FAIL: MaidRoomEncounterTrigger not found";

        maidTrigger.TriggerEncounter();
        sb.AppendLine($"Check 1 (Maid Trigger): HasTriggered={maidTrigger.HasTriggered} (expected True)");

        var orderPuzzle = Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
        var secretDoor = Object.FindAnyObjectByType<SecretPassageDoor>(FindObjectsInactive.Include);
        if (orderPuzzle == null || secretDoor == null) return "FAIL: OrderPuzzle or SecretPassageDoor not found";

        bool closedBefore = !secretDoor.IsOpen;
        orderPuzzle.RestoreSolvedState(pieceAlreadyCollected: false);
        bool openAfter = secretDoor.IsOpen;
        sb.AppendLine($"Check 2 (Secret Passage): closedBefore={closedBefore}, openAfter={openAfter}, puzzleSolved={orderPuzzle.IsSolved}");

        if (!maidTrigger.HasTriggered || !closedBefore || !openAfter || !orderPuzzle.IsSolved)
        {
            return "FAIL\n" + sb;
        }

        return "MAID_AND_SECRET_PASSAGE_PASS\n" + sb;
    }
}
