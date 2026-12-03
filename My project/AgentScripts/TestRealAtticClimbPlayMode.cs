using System.Text;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.UI;

public static class TestRealAtticClimbPlayMode
{
    public static string Step1_PullCord()
    {
        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        var player = GameObject.Find("Player");
        var inv = Object.FindAnyObjectByType<PlayerKeyItemInventory>() ?? player.AddComponent<PlayerKeyItemInventory>();
        inv.AddKeyItem(AtticHatchLadder.AtticKeyId);

        var hatch = Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
        hatch.Interact(); // 1st E: unlock
        hatch.Interact(); // 2nd E: pull cord -> starts REAL coroutine!
        return $"STEP1_OK: IsLocked={hatch.IsLocked}, IsAnimating={hatch.IsAnimating}, IsDeployed={hatch.IsDeployed}";
    }

    public static string Step2_VerifyAndClimb()
    {
        var sb = new StringBuilder();
        var hatch = Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
        var ladder = GameObject.Find("Mansion_Attic/Attic_HatchAndLadder/Attic_DeployedLadder");
        var ramp = ladder != null ? ladder.transform.Find("Ladder_WalkRampCollider")?.GetComponent<Collider>() : null;

        bool deployed = hatch.IsDeployed && !hatch.IsAnimating;
        bool scaleOk = ladder != null && Vector3.Distance(ladder.transform.localScale, Vector3.one) < 0.01f;
        bool posOk = ladder != null && Mathf.Abs(ladder.transform.position.y - 7.70f) < 0.05f;
        bool rampOk = ramp != null && ramp.enabled;
        sb.AppendLine($"Coroutine Result: deployed={deployed}, scale={ladder?.transform.localScale}, worldPos={ladder?.transform.position}, rampEnabled={rampOk}");

        if (!deployed || !scaleOk || !posOk || !rampOk) return "FAIL Coroutine\n" + sb;

        // Physically walk the real Player CharacterController up the entire ladder onto the Attic floor!
        var player = GameObject.Find("Player");
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false;
        player.transform.position = new Vector3(-5.10f, 3.90f, -14.45f);
        cc.enabled = true;
        Physics.SyncTransforms();

        for (int i = 0; i < 60; i++)
        {
            cc.Move(new Vector3(0.10f, -0.04f, 0f));
        }

        Vector3 endPos = player.transform.position;
        bool reachedAttic = endPos.y >= 7.65f && endPos.x > -0.2f;
        sb.AppendLine($"Real CharacterController Climb: endPos={endPos}, reachedAttic={reachedAttic}");
        if (!reachedAttic) return "FAIL Climb\n" + sb;

        return "REAL_ATTIC_CLIMB_PASS\n" + sb;
    }
}
