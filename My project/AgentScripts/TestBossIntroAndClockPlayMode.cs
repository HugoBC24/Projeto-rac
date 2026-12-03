using System.Text;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.UI;

public static class TestBossIntroAndClockPlayMode
{
    public static string Step1_StartBossViaClock()
    {
        var sb = new StringBuilder();
        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        var clockModel = GameObject.Find("Mansion_ClockKitchenAndDrawers/Attic_GrandClock/AtticClock_Model");
        if (clockModel == null) return "FAIL: AtticClock_Model (relogio.blend) missing!";

        // Open hatch first to verify it seals shut when Boss fight starts
        var hatch = Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
        hatch.DeployLadder(immediate: true);
        var hatchPivot = GameObject.Find("Mansion_Attic/Attic_HatchAndLadder/Hatch_Pivot");
        float openEulerX = hatchPivot != null ? hatchPivot.transform.localEulerAngles.x : 0f;
        sb.AppendLine($"Hatch Open (North hinge): localEulerX={openEulerX:F1} (expected ~95/85), deployed={hatch.IsDeployed}");

        // Place Player in the Attic facing the clock
        var player = GameObject.Find("Player");
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false;
        player.transform.position = new Vector3(-1.0f, 7.80f, -4.5f);
        cc.enabled = true;

        var inv = Object.FindAnyObjectByType<PlayerKeyItemInventory>() ?? player.AddComponent<PlayerKeyItemInventory>();
        inv.AddClockPiece("cp1");
        inv.AddClockPiece("cp2");
        inv.AddClockPiece("cp3");

        var clock = Object.FindAnyObjectByType<AtticGrandClock>(FindObjectsInactive.Include);
        clock.Interact();
        clock.Interact();
        clock.Interact();

        bool sealedNow = hatch.IsLocked && !hatch.IsDeployed;
        sb.AppendLine($"After 3rd Piece: clockCompleted={clock.IsCompleted}, hatchSealed={sealedNow}");
        if (!clock.IsCompleted || !sealedNow) return "FAIL Step 1\n" + sb;

        return "STEP1_BOSS_STARTED\n" + sb;
    }

    public static string Step2_VerifyArenaAndBoss()
    {
        var sb = new StringBuilder();
        var director = Object.FindAnyObjectByType<AtticBossEncounterDirector>(FindObjectsInactive.Include);
        var wallNorth = GameObject.Find("Mansion_Attic/Attic_RoomStructure/Attic_Wall_North");
        var boss = GameObject.Find("Mansion_Attic/Boss_Cuidadora");

        bool expanded = director != null && director.ArenaExpanded && wallNorth != null && wallNorth.transform.position.z > 8.5f;
        bool bossVisible = boss != null && boss.activeInHierarchy;
        bool vnActive = VisualNovelDialogueUI.IsActive;

        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        var f = typeof(AtticBossEncounterDirector).GetField("bossIntroDialogues", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var dList = director != null && f != null ? f.GetValue(director) as System.Collections.ICollection : null;
        var fVn = typeof(AtticBossEncounterDirector).GetField("visualNovelUI", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var dirVn = director != null && fVn != null ? fVn.GetValue(director) as VisualNovelDialogueUI : null;
        var bossAi = boss != null ? boss.GetComponent<ProjectRac.Enemy.EnemyRangedAI>() : null;
        sb.AppendLine($"ArenaExpanded={expanded} (NorthWall Z={wallNorth?.transform.position.z:F2}), BossActive={bossVisible}, ActIV_DialogueActive={vnActive}");
        var fActiveLines = typeof(VisualNovelDialogueUI).GetField("_activeLines", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var activeList = vn != null && fActiveLines != null ? fActiveLines.GetValue(vn) as System.Collections.Generic.List<VisualNovelDialogueLine> : null;
        string firstSpeaker = activeList != null && activeList.Count > 0 ? activeList[0].speakerName : "none";
        var fVis = typeof(VisualNovelDialogueUI).GetField("_isDialogueVisible", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var isVis = vn != null && fVis != null ? (bool)fVis.GetValue(vn) : false;
        var fRoot = typeof(VisualNovelDialogueUI).GetField("dialogueRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var dRoot = vn != null && fRoot != null ? fRoot.GetValue(vn) as GameObject : null;
        sb.AppendLine($"Diag: dirDialogues={(dList != null ? dList.Count : -1)}, dirVn={(dirVn != null ? dirVn.name : "null")}, vnVis={isVis}, firstSpeaker={firstSpeaker}, dRootActive={(dRoot != null && dRoot.activeInHierarchy)}, bossPos={(boss != null ? boss.transform.position.ToString("F2") : "null")}");
        if (!expanded || !bossVisible || !vnActive) return "FAIL Step 2\n" + sb;

        return "BOSS_INTRO_ALL_PASS\n" + sb;
    }
}
