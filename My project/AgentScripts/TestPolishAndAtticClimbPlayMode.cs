using System.Text;
using UnityEditor;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.Save;
using ProjectRac.UI;
using ProjectRac.Weapons;

public static class TestPolishAndAtticClimbPlayMode
{
    public static string RunAll()
    {
        var sb = new StringBuilder();

        var vn = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
        if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

        // 1. Maid Room Wardrobe: interactive CabinetController + false back strictly inside wardrobe bounds
        var wardrobe = GameObject.Find("MaidRoom_SecretAndEvent/Armario_Secreto_QuartoMaid");
        var cab = wardrobe != null ? wardrobe.GetComponent<CabinetController>() : null;
        if (cab == null) return "FAIL: CabinetController missing on Armario_Secreto_QuartoMaid";

        cab.OpenAll();
        bool cabOpened = cab.IsOpen;
        cab.CloseAll();
        bool cabClosed = !cab.IsOpen;

        var secretDoor = wardrobe.GetComponentInChildren<SecretPassageDoor>(true);
        secretDoor.OpenPassage(immediate: true);
        var falseBackRend = wardrobe.transform.Find("SecretPassage_SlidingWall/FalseBack_Wood")?.GetComponent<Renderer>();
        var southWallRend = wardrobe.transform.Find("Wardrobe_SouthSide")?.GetComponent<Renderer>();
        bool strictlyInside = false;
        if (falseBackRend != null && southWallRend != null)
        {
            strictlyInside = falseBackRend.bounds.min.z >= southWallRend.bounds.min.z - 0.02f;
            sb.AppendLine($"Check 1 (Wardrobe): opened={cabOpened}, closed={cabClosed}, falseBackMinZ={falseBackRend.bounds.min.z:F2} >= southWallMinZ={southWallRend.bounds.min.z:F2} -> inside={strictlyInside}");
        }
        if (!cabOpened || !cabClosed || !strictlyInside) return "FAIL Check 1\n" + sb;

        // 2. SlingshotAmmoPickup audio
        var ammos = Object.FindObjectsByType<SlingshotAmmoPickup>(FindObjectsInactive.Include);
        int missingAmmoSound = 0;
        foreach (var a in ammos)
        {
            var so = new SerializedObject(a);
            if (so.FindProperty("pickupSound").objectReferenceValue == null) missingAmmoSound++;
        }
        sb.AppendLine($"Check 2 (Slingshot Ammo SFX): count={ammos.Length}, missingSound={missingAmmoSound}");
        if (ammos.Length == 0 || missingAmmoSound > 0) return "FAIL Check 2\n" + sb;

        // 3. Generic key texts (no room names in promptText)
        var keys = Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include);
        int leakyKeys = 0;
        foreach (var k in keys)
        {
            string p = k.GetInteractionPrompt();
            string lower = p.ToLower();
            if (lower.Contains("pais") || lower.Contains("maid") || lower.Contains("empregada") || lower.Contains("sotao") || lower.Contains("lavanderia"))
            {
                leakyKeys++;
            }
        }
        sb.AppendLine($"Check 3 (Generic Key Prompts): keys={keys.Length}, leaky={leakyKeys}");
        if (leakyKeys > 0) return "FAIL Check 3\n" + sb;

        // 4. Attic ladder natural animation + headroom-free climb check
        var inv = Object.FindAnyObjectByType<PlayerKeyItemInventory>();
        if (inv == null)
        {
            var player = GameObject.Find("Player");
            inv = player.AddComponent<PlayerKeyItemInventory>();
        }
        inv.AddKeyItem(AtticHatchLadder.AtticKeyId);

        var hatch = Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
        hatch.Interact(); // Step 1: unlock
        bool step1Unlocked = !hatch.IsLocked && !hatch.IsDeployed && !hatch.IsAnimating;
        hatch.Interact(); // Step 2: start smooth animation (not instant teleport!)
        bool animatingSmoothly = hatch.IsAnimating && !hatch.IsDeployed;

        // Now complete immediately to test physical climb clearance along the entire ramp
        hatch.DeployLadder(immediate: true);
        Physics.SyncTransforms();

        int blockedSamples = 0;
        const int samples = 12;
        for (int i = 1; i <= samples; i++)
        {
            float frac = i / (float)samples;
            float x = Mathf.Lerp(-4.85f, 0.15f, frac);
            float feetY = Mathf.Lerp(3.85f, 7.72f, frac) + 0.18f; // slight clearance above ramp surface
            Vector3 pBottom = new Vector3(x, feetY + 0.35f, -14.45f);
            Vector3 pTop = new Vector3(x, feetY + 1.45f, -14.45f);
            Collider[] hits = Physics.OverlapCapsule(pBottom, pTop, 0.30f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.name.Contains("Roof") || h.name.Contains("Hatch_DoorPanel") || h.name.Contains("HatchRail"))
                {
                    blockedSamples++;
                    sb.AppendLine($"  BLOCKED at frac={frac:F2} x={x:F2} feetY={feetY:F2} by {h.name}");
                }
            }
        }
        sb.AppendLine($"Check 4 (Attic Animation & Climb): step1Unlocked={step1Unlocked}, animatingSmoothly={animatingSmoothly}, blockedSamples={blockedSamples}");
        if (!step1Unlocked || !animatingSmoothly || blockedSamples > 0) return "FAIL Check 4\n" + sb;

        // 5. Save & Load roundtrip
        bool saved = GameSaveManager.SaveCurrentGame();
        bool loaded = GameSaveManager.TryLoadIntoCurrentScene();
        sb.AppendLine($"Check 5 (Save/Load Roundtrip): saved={saved}, loaded={loaded}");
        if (!saved || !loaded) return "FAIL Check 5\n" + sb;

        return "ALL_POLISH_CHECKS_PASS\n" + sb;
    }
}
