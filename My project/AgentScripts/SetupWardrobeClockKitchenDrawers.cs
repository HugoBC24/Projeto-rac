using System.Text;
using UnityEngine;
using ProjectRac.Editor.Audio;
using ProjectRac.Editor.Map;

public static class SetupWardrobeClockKitchenDrawers
{
    public static string Execute()
    {
        var sb = new StringBuilder();
        MansionMaidRoomEventBuilder.BuildAll();
        MansionKitchenAndDrawersBuilder.BuildAll();
        sb.AppendLine(MansionAudioWiringBuilder.WireAll());
        return sb.ToString();
    }
}
