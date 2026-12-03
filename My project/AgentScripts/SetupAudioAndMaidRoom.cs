using System.Text;
using UnityEngine;
using ProjectRac.Editor.Audio;
using ProjectRac.Editor.Map;

public static class SetupAudioAndMaidRoom
{
    public static string Execute()
    {
        var sb = new StringBuilder();
        var root = MansionMaidRoomEventBuilder.BuildAll();
        sb.AppendLine($"MaidRoom Root: {(root != null ? root.name : "null")}");
        string audioReport = MansionAudioWiringBuilder.WireAll();
        sb.AppendLine(audioReport);
        return sb.ToString();
    }
}
