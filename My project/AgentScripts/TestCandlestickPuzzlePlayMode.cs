using System;
using System.Collections;
using System.Text;
using UnityEngine;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;

public static class TestCandlestickPuzzlePlayMode
{
    public static string RunLogicChecks()
    {
        var sb = new StringBuilder();
        var manager = UnityEngine.Object.FindAnyObjectByType<CandlestickPuzzleManager>();
        if (manager == null) return "FAIL: CandlestickPuzzleManager not found";

        var allSconces = UnityEngine.Object.FindObjectsByType<CandlestickInteractable>(FindObjectsInactive.Include);
        CandlestickInteractable fixedSconce = null;
        CandlestickInteractable m1 = null, m2 = null, m3 = null;

        foreach (var s in allSconces)
        {
            if (!s.IsMechanism && fixedSconce == null) fixedSconce = s;
            else if (s.IsMechanism && s.SequenceOrder == 1) m1 = s;
            else if (s.IsMechanism && s.SequenceOrder == 2) m2 = s;
            else if (s.IsMechanism && s.SequenceOrder == 3) m3 = s;
        }

        if (fixedSconce == null || m1 == null || m2 == null || m3 == null)
        {
            return $"FAIL: Missing sconces fixed={fixedSconce != null} m1={m1 != null} m2={m2 != null} m3={m3 != null}";
        }

        // 1. Test fixed sconce interaction
        fixedSconce.Interact();
        sb.AppendLine($"Check 1 (Fixed sconce): IsPulled={fixedSconce.IsPulled} (expected False), Step={manager.CurrentStep} (expected 0)");
        if (fixedSconce.IsPulled || manager.CurrentStep != 0) return "FAIL Check 1\n" + sb;

        // 2. Test wrong order (#2 first)
        m2.Interact();
        sb.AppendLine($"Check 2 (Wrong order #2): IsResetting={manager.IsResetting} (expected True), IsSolved={manager.IsSolved} (expected False)");
        if (!manager.IsResetting || manager.IsSolved) return "FAIL Check 2\n" + sb;

        return "STEP_1_2_PASS\n" + sb;
    }

    public static string RunSolveCheck()
    {
        var sb = new StringBuilder();
        var manager = UnityEngine.Object.FindAnyObjectByType<CandlestickPuzzleManager>();
        if (manager == null) return "FAIL: CandlestickPuzzleManager not found";

        sb.AppendLine($"After Reset Delay: IsResetting={manager.IsResetting} (expected False), Step={manager.CurrentStep} (expected 0)");
        if (manager.IsResetting || manager.CurrentStep != 0) return "FAIL Reset\n" + sb;

        var allSconces = UnityEngine.Object.FindObjectsByType<CandlestickInteractable>(FindObjectsInactive.Include);
        CandlestickInteractable m1 = null, m2 = null, m3 = null;
        foreach (var s in allSconces)
        {
            if (s.IsMechanism && s.SequenceOrder == 1) m1 = s;
            else if (s.IsMechanism && s.SequenceOrder == 2) m2 = s;
            else if (s.IsMechanism && s.SequenceOrder == 3) m3 = s;
        }

        sb.AppendLine($"M2 reset check: m2.IsPulled={m2.IsPulled} (expected False)");
        if (m2.IsPulled) return "FAIL M2 not reset\n" + sb;

        // 3. Correct order: 1 -> 2 -> 3
        m1.Interact();
        sb.AppendLine($"After #1: Step={manager.CurrentStep}, m1.IsPulled={m1.IsPulled}, IsSolved={manager.IsSolved}");
        m2.Interact();
        sb.AppendLine($"After #2: Step={manager.CurrentStep}, m2.IsPulled={m2.IsPulled}, IsSolved={manager.IsSolved}");
        m3.Interact();
        sb.AppendLine($"After #3: Step={manager.CurrentStep}, m3.IsPulled={m3.IsPulled}, IsSolved={manager.IsSolved}");

        var seal = GameObject.Find("Mansion_CandleLighting/Hall_CandlestickReliquary/RewardSealCover");
        var piece = GameObject.Find("Mansion_CandleLighting/Hall_CandlestickReliquary/ClockPiece_Candlesticks");
        bool sealHidden = seal == null || !seal.activeSelf;
        bool pieceVisible = piece != null && piece.activeSelf;
        sb.AppendLine($"Reward check: sealHidden={sealHidden}, pieceVisible={pieceVisible}");

        if (!manager.IsSolved || !sealHidden || !pieceVisible) return "FAIL Solve\n" + sb;

        // 4. Test collecting the 3rd Clock Piece
        var pickup = piece.GetComponent<ClockPiecePickup>();
        pickup.Interact();
        var inv = UnityEngine.Object.FindAnyObjectByType<PlayerKeyItemInventory>();
        bool hasPiece = inv != null && inv.HasItem(CandlestickPuzzleManager.RewardClockPieceId);
        sb.AppendLine($"Pickup check: hasPiece={hasPiece}, clockPieceCount={inv?.ClockPieceCount}/{inv?.TotalClockPieces}");
        if (!hasPiece) return "FAIL Pickup\n" + sb;

        return "ALL_PLAYMODE_CHECKS_PASS\n" + sb;
    }
}
