using System.Text;
using UnityEngine;
using ProjectRac.Editor.Audio;
using ProjectRac.Editor.Map;

public static class SetupWeaponsAndPushable
{
    public static string Execute()
    {
        var sb = new StringBuilder();
        var armchair = MansionPushableFurnitureBuilder.BuildAll();
        sb.AppendLine($"Armchair: {(armchair != null ? armchair.name : "null")}");
        sb.AppendLine(MansionAudioWiringBuilder.WireAll());
        return sb.ToString();
    }
}
