using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Editor.UI;
using ProjectRac.Interaction;
using ProjectRac.Weapons;

public static class SetupUserParentsRoomProps
{
    public static object Apply()
    {
        // 1. Rebuild StartCutscene with SpeakerNameBox (no portraits)
        object cutsceneResult = MenuAndCutsceneBuilder.Apply();

        // 2. Open Game.unity and configure user-placed ParentsBed, ParentsChest, ParentsDesk
        var gameScene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);

        // Remove old duplicates under MansionLoot
        GameObject lootRoot = GameObject.Find("MansionLoot");
        if (lootRoot != null)
        {
            DestroyChildIfExists(lootRoot.transform, "Movel_QuartoPais");
            DestroyChildIfExists(lootRoot.transform, "Cama_QuartoPais");
            DestroyChildIfExists(lootRoot.transform, "Bau_QuartoPais");
            EditorUtility.SetDirty(lootRoot);
        }

        GameObject southWall = GameObject.Find("MansionMap/Floor2/F2_QuartoPais_South");
        if (southWall == null)
        {
            return new { ok = false, error = "MansionMap/Floor2/F2_QuartoPais_South not found." };
        }

        Transform bedTr = southWall.transform.Find("ParentsBed");
        Transform chestTr = southWall.transform.Find("ParentsChest");
        Transform deskTr = southWall.transform.Find("ParentsDesk");

        // --- A. PARENTS BED ---
        bool bedOk = false;
        if (bedTr != null)
        {
            var bedRend = bedTr.GetComponentInChildren<Renderer>();
            var bedCol = bedTr.GetComponent<BoxCollider>();
            if (bedCol == null) bedCol = bedTr.gameObject.AddComponent<BoxCollider>();
            if (bedRend != null)
            {
                // Collider covers upper portion of bed and trims 0.15m off the North edge (+Z)
                // so looking down at the chest under the bed never gets blocked by the bed collider.
                Bounds b = bedRend.bounds;
                float openBottom = 0.45f;
                float newMinY = Mathf.Min(b.max.y - 0.15f, b.min.y + openBottom);
                float trimNorthZ = 0.18f;
                float newMaxZ = Mathf.Max(b.min.z + 0.5f, b.max.z - trimNorthZ);
                Vector3 worldCenter = new Vector3(b.center.x, (newMinY + b.max.y) * 0.5f, (b.min.z + newMaxZ) * 0.5f);
                Vector3 worldSize = new Vector3(b.size.x, Mathf.Max(0.15f, b.max.y - newMinY), Mathf.Max(0.5f, newMaxZ - b.min.z));
                bedCol.center = bedTr.InverseTransformPoint(worldCenter);
                bedCol.size = AbsVector(bedTr.InverseTransformVector(worldSize));
            }
            EditorUtility.SetDirty(bedTr.gameObject);
            bedOk = true;
        }

        // --- B. PARENTS CHEST (UNDER BED, 2-STAGE: PULL OUT + OPEN + SHOTGUN) ---
        bool chestOk = false;
        if (chestTr != null)
        {
            // Unpack prefab instance so Bau cima can be reparented under Lid_Pivot
            if (PrefabUtility.IsPartOfPrefabInstance(chestTr.gameObject))
            {
                PrefabUtility.UnpackPrefabInstance(chestTr.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            Transform bauBaixo = FindChildContains(chestTr, "Baixo");
            Transform bauCima = FindChildContains(chestTr, "cima");

            // Compute combined chest bounds
            Bounds chestBounds = new Bounds(chestTr.position, Vector3.one * 0.5f);
            bool hasBounds = false;
            foreach (var r in chestTr.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { chestBounds = r.bounds; hasBounds = true; }
                else chestBounds.Encapsulate(r.bounds);
            }

            // Extend collider slightly forward (+Z) and upward so it's easy to target under the bed
            Vector3 colWorldCenter = chestBounds.center + new Vector3(0f, 0.04f, 0.12f);
            Vector3 colWorldSize = chestBounds.size + new Vector3(0.06f, 0.10f, 0.28f);
            var chestCol = chestTr.GetComponent<BoxCollider>();
            if (chestCol == null) chestCol = chestTr.gameObject.AddComponent<BoxCollider>();
            chestCol.center = chestTr.InverseTransformPoint(colWorldCenter);
            chestCol.size = AbsVector(chestTr.InverseTransformVector(colWorldSize));

            // Setup Lid_Pivot at back-bottom edge (-Z) of Bau cima
            Transform lidPivot = chestTr.Find("Lid_Pivot");
            if (lidPivot == null)
            {
                GameObject lp = new GameObject("Lid_Pivot");
                lp.transform.SetParent(chestTr, false);
                lidPivot = lp.transform;
            }

            if (bauCima != null)
            {
                var lidRend = bauCima.GetComponentInChildren<Renderer>();
                if (lidRend != null)
                {
                    Bounds lb = lidRend.bounds;
                    Vector3 hingeWorld = new Vector3(lb.center.x, lb.min.y, lb.min.z);
                    // Detach temporarily if already parented to Lid_Pivot
                    if (bauCima.parent == lidPivot) bauCima.SetParent(chestTr, true);
                    lidPivot.position = hingeWorld;
                    lidPivot.rotation = chestTr.rotation;
                    bauCima.SetParent(lidPivot, true);
                }
            }

            // Setup Shotgun_Pickup inside chest
            DestroyChildIfExists(chestTr, "Shotgun_Pickup");
            GameObject sgObj = new GameObject("Shotgun_Pickup");
            sgObj.transform.SetParent(chestTr, false);
            Bounds baseBounds = bauBaixo != null && bauBaixo.GetComponentInChildren<Renderer>() != null
                ? bauBaixo.GetComponentInChildren<Renderer>().bounds
                : chestBounds;
            sgObj.transform.position = new Vector3(baseBounds.center.x, baseBounds.center.y + 0.04f, baseBounds.center.z);
            sgObj.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            // Compensate parent lossyScale so shotgun has normal 1:1:1 world scale
            Vector3 pScale = chestTr.lossyScale;
            sgObj.transform.localScale = new Vector3(
                Mathf.Abs(pScale.x) > 0.0001f ? 1f / pScale.x : 1f,
                Mathf.Abs(pScale.y) > 0.0001f ? 1f / pScale.y : 1f,
                Mathf.Abs(pScale.z) > 0.0001f ? 1f / pScale.z : 1f);

            var sgCol = sgObj.AddComponent<BoxCollider>();
            sgCol.size = new Vector3(0.40f, 0.25f, 1.05f);
            var sgPickup = sgObj.AddComponent<ShotgunPickup>();
            sgPickup.ConfigureAmmo(30);
            sgPickup.ResolveWorldModel();

            var chestCtrl = chestTr.GetComponent<ChestController>();
            if (chestCtrl == null) chestCtrl = chestTr.gameObject.AddComponent<ChestController>();
            chestCtrl.Configure(lidPivot, sgCol);
            // Slide +1.05m along +Z (North, out from under the bed) smoothly over 0.9s
            chestCtrl.ConfigureSlideOut(new Vector3(0f, 0f, 1.05f), 0.9f);

            EditorUtility.SetDirty(chestTr.gameObject);
            chestOk = bauCima != null && sgPickup != null;
        }

        // --- C. PARENTS DESK (ESCRIVANINHA COM GAVETA INTERATIVA) ---
        bool deskOk = false;
        if (deskTr != null)
        {
            Transform deskBody = FindChildExact(deskTr, "Gaveta");
            Transform deskDrawer = FindChildContains(deskTr, "Gaveta 2");
            if (deskDrawer == null) deskDrawer = FindChildContains(deskTr, "Gaveta_2");

            if (deskBody != null && deskBody.GetComponent<Collider>() == null)
            {
                deskBody.gameObject.AddComponent<BoxCollider>();
                EditorUtility.SetDirty(deskBody.gameObject);
            }

            if (deskDrawer != null)
            {
                if (deskDrawer.GetComponent<Collider>() == null)
                {
                    deskDrawer.gameObject.AddComponent<BoxCollider>();
                }
                var drawerCtrl = deskDrawer.GetComponent<DrawerController>();
                if (drawerCtrl == null) drawerCtrl = deskDrawer.gameObject.AddComponent<DrawerController>();
                // Slide -0.35m along world -X (West, into the room) converted to deskDrawer.parent local space
                Vector3 localDelta = deskDrawer.parent != null
                    ? deskDrawer.parent.InverseTransformVector(new Vector3(-0.35f, 0f, 0f))
                    : new Vector3(-0.35f, 0f, 0f);
                drawerCtrl.Configure(deskDrawer, localDelta.normalized, localDelta.magnitude);
                EditorUtility.SetDirty(deskDrawer.gameObject);
                deskOk = true;
            }
        }

        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);

        return new
        {
            ok = bedOk && chestOk && deskOk,
            cutsceneResult,
            bedOk,
            chestOk,
            deskOk
        };
    }

    private static Vector3 AbsVector(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    private static Transform FindChildContains(Transform root, string part)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return t;
        }
        return null;
    }

    private static Transform FindChildExact(Transform root, string exactName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Equals(exactName, System.StringComparison.OrdinalIgnoreCase)) return t;
        }
        return null;
    }
}
