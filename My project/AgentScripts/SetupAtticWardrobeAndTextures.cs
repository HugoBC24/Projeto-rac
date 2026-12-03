using System.Text;
using UnityEditor;
using UnityEngine;
using ProjectRac.Editor.Audio;
using ProjectRac.Editor.Map;
using ProjectRac.Puzzle;

public static class SetupAtticWardrobeAndTextures
{
    public static string Execute()
    {
        var sb = new StringBuilder();

        // 1. Sync CandlestickPuzzleManager mechanisms in scene (Sala de Jantar -> Quarto da Filha -> Cozinha)
        var cpm = Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
        if (cpm != null)
        {
            cpm.SyncMechanismCandlesticksFromScene();
            EditorUtility.SetDirty(cpm);
            sb.AppendLine("CandlestickPuzzleManager synced.");
        }

        // 2. Rebuild Maid Room with realistic Victorian Wardrobe + ClockPiece + Key_QuartoPais
        var maidRoot = MansionMaidRoomEventBuilder.BuildAll();
        sb.AppendLine($"MaidRoom: {(maidRoot != null ? maidRoot.name : "null")}");

        // 3. Build Attic (Floor 3), carve Roof opening, build pull-cord hatch & retractable ladder, place Key_Sotao in ParentsChest
        var atticRoot = MansionAtticBuilder.BuildAll();
        sb.AppendLine($"Attic: {(atticRoot != null ? atticRoot.name : "null")}");

        // 4. Apply the 5 mansion textures with WorldBoxUVScaler
        sb.AppendLine(MansionTextureApplierBuilder.ApplyAll());

        // 5. Wire all SFX (including key pickup, door unlock, and attic hatch)
        sb.AppendLine(MansionAudioWiringBuilder.WireAll());

        return sb.ToString();
    }
}
