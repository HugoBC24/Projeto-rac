using System.Text;
using UnityEditor;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.UI;
using ProjectRac.Weapons;

public static class TestWeaponsAndPushablePlayMode
{
    public static string RunChecks()
    {
        var sb = new StringBuilder();

        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        // 1. Check weapon audio clips
        var sling = Object.FindAnyObjectByType<SlingshotWeapon>(FindObjectsInactive.Include);
        var sg = Object.FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);
        var sgp = Object.FindAnyObjectByType<ShotgunPickup>(FindObjectsInactive.Include);
        var armchair = Object.FindAnyObjectByType<AmnesiaPushableFurniture>(FindObjectsInactive.Include);

        bool slingClip = HasClip(sling, "shootSound");
        bool sgFire = HasClip(sg, "fireSound");
        bool sgReload = HasClip(sg, "reloadSound");
        bool sgEmpty = HasClip(sg, "emptySound");
        bool sgpClip = HasClip(sgp, "pickupSound");
        bool chairClip = HasClip(armchair, "scrapeSound");

        sb.AppendLine($"Check 1 (Audio): sling={slingClip}, sgFire={sgFire}, sgReload={sgReload}, sgEmpty={sgEmpty}, sgp={sgpClip}, chair={chairClip}");
        if (!slingClip || !sgFire || !sgReload || !sgEmpty || !sgpClip || !chairClip)
        {
            return "FAIL Check 1\n" + sb;
        }

        // 2. Check armchair physics setup & push step
        var rb = armchair.GetComponent<Rigidbody>();
        bool rbOk = rb != null && !rb.useGravity && (rb.constraints & RigidbodyConstraints.FreezePositionY) != 0;
        armchair.SimulatePushStep(new Vector3(1.5f, 0f, 0f));
        bool velApplied = rb.linearVelocity.x > 0.5f && Mathf.Approximately(rb.linearVelocity.y, 0f);
        sb.AppendLine($"Check 2 (Amnesia Armchair): rbOk={rbOk}, velApplied={velApplied}");
        if (!rbOk || !velApplied) return "FAIL Check 2\n" + sb;

        // 3. Check ShotgunPickup triggers Elita VN dialogue
        sgp.Interact();
        bool dialogueActive = VisualNovelDialogueUI.IsActive;
        sb.AppendLine($"Check 3 (Shotgun Dialogue): dialogueActive={dialogueActive}");
        if (!dialogueActive) return "FAIL Check 3\n" + sb;

        return "ALL_WEAPONS_AND_PUSHABLE_PASS\n" + sb;
    }

    private static bool HasClip(Object obj, string propName)
    {
        if (obj == null) return false;
        var so = new SerializedObject(obj);
        var p = so.FindProperty(propName);
        return p != null && p.objectReferenceValue != null;
    }
}
