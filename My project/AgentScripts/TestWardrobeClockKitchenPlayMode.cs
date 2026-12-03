using System.Text;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.UI;

public static class TestWardrobeClockKitchenPlayMode
{
    public static string RunAll()
    {
        var sb = new StringBuilder();

        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        // 1. Verify Wardrobe doors swing OUTWARD (toward world -X into Quarto da Maid!)
        var wardrobe = GameObject.Find("MaidRoom_SecretAndEvent/Armario_Secreto_QuartoMaid");
        var cab = wardrobe.GetComponent<CabinetController>();
        var leftPivot = wardrobe.transform.Find("LeftDoor_Pivot");
        var rightPivot = wardrobe.transform.Find("RightDoor_Pivot");
        var handleL = leftPivot.Find("Handle_L");
        var handleR = rightPivot.Find("Handle_R");
        float closedX_L = handleL.position.x;
        float closedX_R = handleR.position.x;

        // Open immediately by setting target rotations via OpenAll + simulating final rot
        leftPivot.localRotation = Quaternion.Euler(0f, 105f, 0f);
        rightPivot.localRotation = Quaternion.Euler(0f, -105f, 0f);
        bool opensOutwardL = handleL.position.x < closedX_L - 0.30f;
        bool opensOutwardR = handleR.position.x < closedX_R - 0.30f;
        sb.AppendLine($"Check 1 (Wardrobe Outward): L({closedX_L:F2}->{handleL.position.x:F2})={opensOutwardL}, R({closedX_R:F2}->{handleR.position.x:F2})={opensOutwardR}");
        if (!opensOutwardL || !opensOutwardR) return "FAIL Check 1\n" + sb;

        // 2. Verify 3 ClockPieces + 4 KeyItemPickups exist, and OrderPuzzle activates both ClockPiece_QuartoFilha & Key_QuartoPais
        var clockPieces = Object.FindObjectsByType<ClockPiecePickup>(FindObjectsInactive.Include);
        var keys = Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include);
        var orderPuzzle = Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
        orderPuzzle.RestoreSolvedState(false, false);

        var maidPiece = wardrobe.transform.Find("ClockPiece_QuartoFilha");
        var parentsKey = wardrobe.transform.Find("Key_QuartoPais");
        bool rewardsOk = clockPieces.Length == 3 && keys.Length == 4
                      && maidPiece != null && maidPiece.gameObject.activeInHierarchy
                      && parentsKey != null && parentsKey.gameObject.activeInHierarchy;
        sb.AppendLine($"Check 2 (Maid Rewards): totalClockPieces={clockPieces.Length}, totalKeys={keys.Length}, pieceActive={maidPiece?.gameObject.activeInHierarchy}, keyActive={parentsKey?.gameObject.activeInHierarchy}");
        if (!rewardsOk) return "FAIL Check 2\n" + sb;

        // 3. Verify AtticGrandClock accepts 3 Clock Pieces and completes
        var inv = Object.FindAnyObjectByType<PlayerKeyItemInventory>();
        if (inv == null) inv = GameObject.Find("Player").AddComponent<PlayerKeyItemInventory>();
        inv.AddClockPiece("test_p1");
        inv.AddClockPiece("test_p2");
        inv.AddClockPiece("test_p3");

        var grandClock = Object.FindAnyObjectByType<AtticGrandClock>(FindObjectsInactive.Include);
        grandClock.Interact();
        grandClock.Interact();
        grandClock.Interact();
        sb.AppendLine($"Check 3 (Attic Grand Clock): placed={grandClock.PlacedPieces}/3, completed={grandClock.IsCompleted}");
        if (grandClock.PlacedPieces != 3 || !grandClock.IsCompleted) return "FAIL Check 3\n" + sb;

        // 4. Verify Kitchen & Extra Empty Drawers exist
        var kitchen = GameObject.Find("Mansion_ClockKitchenAndDrawers/Mansion_KitchenFurnishings");
        var extraDrawers = GameObject.Find("Mansion_ClockKitchenAndDrawers/Mansion_ExtraEmptyDrawers");
        int drawerCount = Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include).Length;
        sb.AppendLine($"Check 4 (Kitchen & Drawers): kitchen={kitchen != null}, extraDrawers={extraDrawers != null}, totalDrawers={drawerCount}");
        if (kitchen == null || extraDrawers == null || drawerCount < 15) return "FAIL Check 4\n" + sb;

        return "ALL_WARDROBE_CLOCK_KITCHEN_PASS\n" + sb;
    }
}
