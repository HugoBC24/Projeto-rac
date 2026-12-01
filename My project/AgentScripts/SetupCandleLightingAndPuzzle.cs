using System.Text;
using UnityEngine;
using ProjectRac.Editor.Map;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;

public static class SetupCandleLightingAndPuzzle
{
    public static string BuildAndVerify()
    {
        var root = MansionCandlestickPuzzleBuilder.BuildAll();
        var sb = new StringBuilder();
        sb.AppendLine($"Root: {root.name}");

        var mansion = GameObject.Find("MansionMap");
        var legacy = mansion != null ? mansion.transform.Find("Lighting") : null;
        sb.AppendLine($"Legacy MansionMap/Lighting childCount: {(legacy != null ? legacy.childCount : -1)}");

        var chandeliers = root.transform.Find("Ceiling_Chandeliers");
        var sconces = root.transform.Find("Wall_Candlesticks");
        sb.AppendLine($"Chandeliers: {(chandeliers != null ? chandeliers.childCount : 0)}");
        sb.AppendLine($"Wall Candlesticks: {(sconces != null ? sconces.childCount : 0)}");

        var allSconces = Object.FindObjectsByType<CandlestickInteractable>(FindObjectsInactive.Include);
        int mechCount = 0;
        int fixedCount = 0;
        foreach (var s in allSconces)
        {
            if (s.IsMechanism) mechCount++;
            else fixedCount++;
        }
        sb.AppendLine($"Mechanisms: {mechCount}, Fixed: {fixedCount}");

        var clockPieces = Object.FindObjectsByType<ClockPiecePickup>(FindObjectsInactive.Include);
        sb.AppendLine($"Total ClockPiecePickup in scene: {clockPieces.Length}");
        foreach (var cp in clockPieces)
        {
            sb.AppendLine($"  - {cp.name} active={cp.gameObject.activeInHierarchy} world={cp.transform.position}");
        }

        return sb.ToString();
    }
}
