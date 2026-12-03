using System.Text;
using UnityEditor;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.UI;

public static class TestAtticKeysWardrobePlayMode
{
    public static string Step1_TriggerKitchenReset()
    {
        var sb = new StringBuilder();
        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        var cpm = Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
        var kitchen = GameObject.Find("Castical_Puzzle_03_Cozinha")?.GetComponent<CandlestickInteractable>();
        if (cpm == null || kitchen == null) return "FAIL: Missing cpm or kitchen candlestick";

        kitchen.Interact();
        sb.AppendLine($"Kitchen wrong-order pull: IsPulled={kitchen.IsPulled}, IsResetting={cpm.IsResetting}");
        if (!kitchen.IsPulled || !cpm.IsResetting) return "FAIL Step 1\n" + sb;

        return "STEP1_PASS\n" + sb;
    }

    public static string Step2_VerifyAllSystems()
    {
        var sb = new StringBuilder();
        var cpm = Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
        var c1 = GameObject.Find("Castical_Puzzle_01_SalaDeJantar")?.GetComponent<CandlestickInteractable>();
        var c2 = GameObject.Find("Castical_Puzzle_02_QuartoFilha")?.GetComponent<CandlestickInteractable>();
        var c3 = GameObject.Find("Castical_Puzzle_03_Cozinha")?.GetComponent<CandlestickInteractable>();

        // 1. Kitchen candlestick must have reset cleanly, and 1->2->3 must solve!
        sb.AppendLine($"Check 1a (Kitchen Reset): c3.IsPulled={c3.IsPulled} (expected False), IsResetting={cpm.IsResetting}");
        if (c3.IsPulled || cpm.IsResetting) return "FAIL Check 1a\n" + sb;

        c1.Interact();
        c2.Interact();
        c3.Interact();
        sb.AppendLine($"Check 1b (Candlesticks Solve): IsSolved={cpm.IsSolved}");
        if (!cpm.IsSolved) return "FAIL Check 1b\n" + sb;

        // 2. Maid Room wardrobe opens & activates ClockPiece + Key_QuartoPais
        var orderPuzzle = Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
        var secretDoor = Object.FindAnyObjectByType<SecretPassageDoor>(FindObjectsInactive.Include);
        orderPuzzle.RestoreSolvedState(false, false);

        KeyItemPickup parentsKey = null;
        KeyItemPickup atticKey = null;
        foreach (var k in Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include))
        {
            if (k.KeyId == "key_quarto_pais") parentsKey = k;
            else if (k.KeyId == AtticHatchLadder.AtticKeyId) atticKey = k;
        }

        bool parentsKeyActive = parentsKey != null && parentsKey.gameObject.activeInHierarchy;
        bool parentsKeyHasSound = HasClip(parentsKey, "pickupSound");
        sb.AppendLine($"Check 2 (Wardrobe & Key_QuartoPais): doorOpen={secretDoor.IsOpen}, keyActive={parentsKeyActive}, keyAudio={parentsKeyHasSound}");
        if (!secretDoor.IsOpen || !parentsKeyActive || !parentsKeyHasSound) return "FAIL Check 2\n" + sb;

        parentsKey.Interact();

        // 3. Door_QuartoPais 2-step unlock -> open
        DoorController parentsDoor = null;
        foreach (var d in Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include))
        {
            if (d.RequiredKeyId == "key_quarto_pais") { parentsDoor = d; break; }
        }
        parentsDoor.Interact();
        bool step1UnlockedNotOpen = !parentsDoor.IsLocked && !parentsDoor.IsOpen;
        parentsDoor.Interact();
        bool step2Opened = parentsDoor.IsOpen;
        sb.AppendLine($"Check 3 (2-Step Door): step1UnlockedNotOpen={step1UnlockedNotOpen}, step2Opened={step2Opened}");
        if (!step1UnlockedNotOpen || !step2Opened) return "FAIL Check 3\n" + sb;

        // 4. ParentsChest -> Key_Sotao -> AtticHatchLadder 2-step unlock & deploy
        var chest = Object.FindAnyObjectByType<ChestController>(FindObjectsInactive.Include);
        chest.Open();
        bool atticKeyColEnabled = atticKey != null && atticKey.GetComponent<Collider>().enabled;
        atticKey.Interact();

        var hatch = Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
        hatch.Interact();
        bool hatchUnlockedNotDeployed = !hatch.IsLocked && !hatch.IsDeployed;
        hatch.Interact();
        bool hatchDeployed = hatch.IsDeployed;
        var deployedLadder = GameObject.Find("Mansion_Attic/Attic_HatchAndLadder/Attic_DeployedLadder");
        bool ladderVisible = deployedLadder != null && deployedLadder.activeInHierarchy;

        sb.AppendLine($"Check 4 (Attic & Ladder): atticKeyCol={atticKeyColEnabled}, unlockedNotDeployed={hatchUnlockedNotDeployed}, deployed={hatchDeployed}, ladderVisible={ladderVisible}");
        if (!atticKeyColEnabled || !hatchUnlockedNotDeployed || !hatchDeployed || !ladderVisible) return "FAIL Check 4\n" + sb;

        return "ALL_ATTIC_WARDROBE_KEYS_PASS\n" + sb;
    }

    private static bool HasClip(Object obj, string propName)
    {
        if (obj == null) return false;
        var so = new SerializedObject(obj);
        var p = so.FindProperty(propName);
        return p != null && p.objectReferenceValue != null;
    }
}
