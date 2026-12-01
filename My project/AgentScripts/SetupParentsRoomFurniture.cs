using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Weapons;

public static class SetupParentsRoomFurniture
{
    private const string BedFbxPath = "Assets/Models/Props/ParentsRoom/ParentsBed.fbx";
    private const string ChestFbxPath = "Assets/Models/Props/ParentsRoom/ParentsChest.fbx";
    private const string DeskFbxPath = "Assets/Models/Props/ParentsRoom/ParentsDesk.fbx";

    public static object Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureModelImporter(BedFbxPath);
        ConfigureModelImporter(ChestFbxPath);
        ConfigureModelImporter(DeskFbxPath);

        GameObject bedAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BedFbxPath);
        GameObject chestAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ChestFbxPath);
        GameObject deskAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DeskFbxPath);

        if (bedAsset == null || chestAsset == null || deskAsset == null)
        {
            return new
            {
                ok = false,
                error = "One or more FBX assets failed to load.",
                hasBed = bedAsset != null,
                hasChest = chestAsset != null,
                hasDesk = deskAsset != null
            };
        }

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        GameObject lootRoot = GameObject.Find("MansionLoot");
        if (lootRoot == null)
        {
            lootRoot = new GameObject("MansionLoot");
        }

        // Clean up previous placeholders/instances in Quarto dos Pais
        DestroyChildIfExists(lootRoot.transform, "Cama_QuartoPais");
        DestroyChildIfExists(lootRoot.transform, "Bau_QuartoPais");
        DestroyChildIfExists(lootRoot.transform, "Movel_QuartoPais");
        DestroyChildIfExists(lootRoot.transform, "Escrivaninha_QuartoPais");

        // 1. CAMA DOS PAIS (Quarto dos Pais, Floor 2 y = 3.85)
        Vector3 bedWorldPos = new Vector3(19.0f, 3.85f, -3.5f);
        GameObject bedRoot = new GameObject("Cama_QuartoPais");
        bedRoot.transform.SetParent(lootRoot.transform, false);
        bedRoot.transform.position = bedWorldPos;
        bedRoot.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

        GameObject bedModel = (GameObject)PrefabUtility.InstantiatePrefab(bedAsset);
        bedModel.name = "BedModel";
        bedModel.transform.SetParent(bedRoot.transform, false);
        bedModel.transform.localPosition = Vector3.zero;
        bedModel.transform.localRotation = Quaternion.identity;
        bedModel.transform.localScale = Vector3.one * 0.185f;
        RemoveAllColliders(bedModel);

        // Add collider only on the mattress/upper frame so raycasts can hit the chest underneath
        var bedCol = bedRoot.AddComponent<BoxCollider>();
        bedCol.center = new Vector3(0f, 0.72f, 0f);
        bedCol.size = new Vector3(1.85f, 0.55f, 2.40f);

        // 2. BAU EMBAIXO DA CAMA (1o E arrasta pra fora, 2o E abre e revela a Escopeta)
        GameObject chestRoot = new GameObject("Bau_QuartoPais");
        chestRoot.transform.SetParent(lootRoot.transform, false);
        chestRoot.transform.position = new Vector3(18.85f, 3.85f, -3.5f);
        chestRoot.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

        GameObject chestModel = (GameObject)PrefabUtility.InstantiatePrefab(chestAsset);
        chestModel.name = "ChestModel";
        chestModel.transform.SetParent(chestRoot.transform, false);
        chestModel.transform.localPosition = Vector3.zero;
        chestModel.transform.localRotation = Quaternion.identity;
        chestModel.transform.localScale = Vector3.one * 0.22f;
        RemoveAllColliders(chestModel);

        // Find lid ("Bau cima") and create hinge pivot at its back edge
        Transform lidMesh = FindChildContains(chestModel.transform, "cima");
        GameObject lidPivot = new GameObject("Lid_Pivot");
        lidPivot.transform.SetParent(chestRoot.transform, false);
        if (lidMesh != null)
        {
            var lidRenderer = lidMesh.GetComponentInChildren<Renderer>();
            if (lidRenderer != null)
            {
                Bounds b = lidRenderer.bounds;
                Vector3 hingeWorld = new Vector3(b.center.x, b.min.y, b.center.z) - chestRoot.transform.forward * (b.extents.x * 0.45f);
                // Convert back-edge of lid in chestRoot local space
                Vector3 localCenter = chestRoot.transform.InverseTransformPoint(b.center);
                Vector3 localMin = chestRoot.transform.InverseTransformPoint(b.min);
                Vector3 localMax = chestRoot.transform.InverseTransformPoint(b.max);
                float hingeY = Mathf.Min(localMin.y, localMax.y);
                float hingeZ = Mathf.Min(localMin.z, localMax.z);
                lidPivot.transform.localPosition = new Vector3(localCenter.x, hingeY, hingeZ);
                lidPivot.transform.localRotation = Quaternion.identity;
            }
            lidMesh.SetParent(lidPivot.transform, true);
        }
        else
        {
            lidPivot.transform.localPosition = new Vector3(0f, 0.22f, -0.24f);
        }

        // Shotgun Pickup inside chest
        GameObject sgObj = new GameObject("Shotgun_Pickup");
        sgObj.transform.SetParent(chestRoot.transform, false);
        sgObj.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        sgObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var sgCol = sgObj.AddComponent<BoxCollider>();
        sgCol.size = new Vector3(0.42f, 0.26f, 1.05f);
        var sgPickup = sgObj.AddComponent<ShotgunPickup>();
        sgPickup.ConfigureAmmo(30);
        sgPickup.ResolveWorldModel();

        // Chest root collider & two-stage ChestController
        var chestCol = chestRoot.AddComponent<BoxCollider>();
        chestCol.center = new Vector3(0f, 0.16f, 0f);
        chestCol.size = new Vector3(1.22f, 0.34f, 0.56f);

        var chestCtrl = chestRoot.AddComponent<ChestController>();
        chestCtrl.Configure(lidPivot.transform, sgCol);
        chestCtrl.ConfigureSlideOut(new Vector3(0f, 0f, 1.55f), 0.9f);

        // 3. ESCRIVANINHA ("Gaveta" + "Gaveta 2" interativa)
        GameObject deskRoot = new GameObject("Movel_QuartoPais");
        deskRoot.transform.SetParent(lootRoot.transform, false);
        deskRoot.transform.position = new Vector3(11.0f, 3.85f, -10.5f);
        deskRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject deskModel = (GameObject)PrefabUtility.InstantiatePrefab(deskAsset);
        deskModel.name = "DeskModel";
        deskModel.transform.SetParent(deskRoot.transform, false);
        deskModel.transform.localPosition = Vector3.zero;
        deskModel.transform.localRotation = Quaternion.identity;
        deskModel.transform.localScale = Vector3.one * 0.24f;
        RemoveAllColliders(deskModel);

        Transform deskBody = FindChildExact(deskModel.transform, "Gaveta");
        Transform deskDrawer = FindChildContains(deskModel.transform, "Gaveta 2") ?? FindChildContains(deskModel.transform, "Gaveta_2");

        if (deskBody != null)
        {
            deskBody.gameObject.AddComponent<BoxCollider>();
        }

        bool drawerConfigured = false;
        if (deskDrawer != null)
        {
            var drawerCol = deskDrawer.gameObject.AddComponent<BoxCollider>();
            var drawerCtrl = deskDrawer.gameObject.AddComponent<DrawerController>();
            // Slide outward along local +X (front of desk in Blender export) by ~1.6 local units (~0.38m world at 0.24 scale)
            drawerCtrl.Configure(deskDrawer, Vector3.right, 1.6f);
            drawerConfigured = true;
        }

        EditorUtility.SetDirty(lootRoot);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return new
        {
            ok = lidMesh != null && drawerConfigured,
            hasLidMesh = lidMesh != null,
            lidName = lidMesh != null ? lidMesh.name : "null",
            hasDeskBody = deskBody != null,
            hasDeskDrawer = deskDrawer != null,
            drawerName = deskDrawer != null ? deskDrawer.name : "null",
            drawerConfigured
        };
    }

    private static void ConfigureModelImporter(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null) return;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.addCollider = false;
        importer.SaveAndReimport();
    }

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    private static void RemoveAllColliders(GameObject go)
    {
        var cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);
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
