using System.Text;
using UnityEngine;
using ProjectRac.Editor.Audio;
using ProjectRac.Editor.Enemy;
using ProjectRac.Editor.Map;

public static class SetupBossIntroAndClock
{
    public static string Execute()
    {
        var sb = new StringBuilder();
        var bossPrefab = BossCuidadoraAssetSetup.BuildAll();
        sb.AppendLine($"BossPrefab: {(bossPrefab != null ? bossPrefab.name : "NULL")}");

        var attic = MansionAtticBuilder.BuildAll();
        sb.AppendLine($"Attic: {(attic != null ? attic.name : "NULL")}");

        var clockKitchen = MansionKitchenAndDrawersBuilder.BuildAll();
        sb.AppendLine($"ClockAndKitchen: {(clockKitchen != null ? clockKitchen.name : "NULL")}");

        sb.AppendLine(MansionTextureApplierBuilder.ApplyAll());
        sb.AppendLine(MansionAudioWiringBuilder.WireAll());
        return sb.ToString();
    }
}
