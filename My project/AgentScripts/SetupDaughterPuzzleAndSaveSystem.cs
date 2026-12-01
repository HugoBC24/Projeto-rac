using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Editor.Map;
using ProjectRac.Editor.UI;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.Save;

public static class SetupDaughterPuzzleAndSaveSystem
{
    private static readonly Color WoodDark = new Color(0.24f, 0.14f, 0.08f, 1f);
    private static readonly Color WoodMedium = new Color(0.38f, 0.23f, 0.14f, 1f);
    private static readonly Color BrassGold = new Color(0.86f, 0.72f, 0.26f, 1f);
    private static readonly Color SilverBlue = new Color(0.68f, 0.78f, 0.92f, 1f);
    private static readonly Color AmberGlow = new Color(0.92f, 0.56f, 0.18f, 1f);
    private static readonly Color DarkIron = new Color(0.14f, 0.15f, 0.17f, 1f);
    private static readonly Color PaperWhite = new Color(0.92f, 0.90f, 0.84f, 1f);

    public static object Apply()
    {
        var gameScene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);

        BuildDaughterRoomOrderPuzzle();
        BuildLavanderiaTypewriter();
        EnsureSaveBootstrap();

        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);

        // Rebuild Menu.unity (and StartCutscene.unity, preserving AudioClip)
        object menuResult = MenuAndCutsceneBuilder.Apply();

        // Reopen Game.unity so Editor stays on Game
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);

        bool hasPuzzle = GameObject.Find("DaughterRoom_OrderPuzzle") != null;
        bool hasTypewriter = GameObject.Find("Lavanderia_SaveTypewriter") != null;
        bool hasBootstrap = Object.FindAnyObjectByType<GameSaveBootstrap>() != null;

        return new
        {
            ok = hasPuzzle && hasTypewriter && hasBootstrap,
            hasPuzzle,
            hasTypewriter,
            hasBootstrap,
            menuResult
        };
    }

    private static void BuildDaughterRoomOrderPuzzle()
    {
        GameObject old = GameObject.Find("DaughterRoom_OrderPuzzle");
        if (old != null) Object.DestroyImmediate(old);

        // Quarto da Filha (Floor 2, y = 3.85, North wall at z = 3.30, X from -22.5 to -9.75)
        GameObject root = new GameObject("DaughterRoom_OrderPuzzle");
        root.transform.position = new Vector3(-16.0f, 3.85f, 2.25f);
        root.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // faces South (-Z) into room

        // Display table
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Top", new Vector3(0f, 0.82f, 0f), new Vector3(2.40f, 0.08f, 0.72f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_FL", new Vector3(-1.08f, 0.40f, 0.28f), new Vector3(0.10f, 0.80f, 0.10f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_FR", new Vector3(1.08f, 0.40f, 0.28f), new Vector3(0.10f, 0.80f, 0.10f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_BL", new Vector3(-1.08f, 0.40f, -0.28f), new Vector3(0.10f, 0.80f, 0.10f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_BR", new Vector3(1.08f, 0.40f, -0.28f), new Vector3(0.10f, 0.80f, 0.10f), WoodDark);

        var manager = root.AddComponent<OrderPuzzleManager>();

        // 3 numbered pedestals along X (-0.65, 0.0, +0.65)
        var slots = new OrderPuzzleSlot[3];
        float[] slotXs = { -0.65f, 0.0f, 0.65f };
        string[] slotNames = { "Espaco 1", "Espaco 2", "Espaco 3" };

        for (int i = 0; i < 3; i++)
        {
            GameObject slotObj = new GameObject($"Slot_{i + 1}");
            slotObj.transform.SetParent(root.transform, false);
            slotObj.transform.localPosition = new Vector3(slotXs[i], 0.88f, 0f);

            MansionDoorFactory.CreateLocalBox(slotObj.transform, "PedestalBase", Vector3.zero, new Vector3(0.42f, 0.06f, 0.42f), WoodMedium, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(slotObj.transform, "Trim", new Vector3(0f, 0.035f, 0f), new Vector3(0.34f, 0.015f, 0.34f), BrassGold, removeCollider: true);

            GameObject anchor = new GameObject("ItemAnchor");
            anchor.transform.SetParent(slotObj.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            var col = slotObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.46f, 0.46f, 0.46f);

            var slotComp = slotObj.AddComponent<OrderPuzzleSlot>();
            slotComp.Configure(manager, i, slotNames[i], anchor.transform);
            slots[i] = slotComp;
        }

        // 3 replaceable placeholder items (Sol -> 0, Lua -> 1, Estrela -> 2)
        OrderPuzzleItem itemSol = CreateOrderItem(root.transform, "Objeto_Sol", "sol", "Sol", 0, PrimitiveType.Sphere, new Vector3(0.24f, 0.24f, 0.24f), new Vector3(0f, 0.14f, 0f), BrassGold);
        OrderPuzzleItem itemLua = CreateOrderItem(root.transform, "Objeto_Lua", "lua", "Lua", 1, PrimitiveType.Cylinder, new Vector3(0.18f, 0.15f, 0.18f), new Vector3(0f, 0.15f, 0f), SilverBlue);
        OrderPuzzleItem itemEstrela = CreateOrderItem(root.transform, "Objeto_Estrela", "estrela", "Estrela", 2, PrimitiveType.Cube, new Vector3(0.20f, 0.20f, 0.20f), new Vector3(0f, 0.15f, 0f), AmberGlow, new Vector3(45f, 45f, 0f));

        // Initial scrambled order: [Lua, Estrela, Sol]
        var initialItems = new[] { itemLua, itemEstrela, itemSol };

        // Reward compartment next to table (right side)
        GameObject rewardBox = new GameObject("RewardCompartment");
        rewardBox.transform.SetParent(root.transform, false);
        rewardBox.transform.localPosition = new Vector3(1.55f, 0f, 0f);
        MansionDoorFactory.CreateLocalBox(rewardBox.transform, "Pillar", new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.90f, 0.46f), WoodDark);

        GameObject sealCover = MansionDoorFactory.CreateLocalBox(rewardBox.transform, "RewardSealCover", new Vector3(0f, 1.06f, 0f), new Vector3(0.42f, 0.30f, 0.42f), WoodMedium);

        // Clock Piece 2/3 inside reward compartment
        GameObject clockObj = new GameObject("ClockPiece_QuartoFilha");
        clockObj.transform.SetParent(rewardBox.transform, false);
        clockObj.transform.localPosition = new Vector3(0f, 1.06f, 0f);
        var clockCol = clockObj.AddComponent<BoxCollider>();
        clockCol.size = new Vector3(0.32f, 0.32f, 0.32f);

        GameObject clockVisual = new GameObject("Visual");
        clockVisual.transform.SetParent(clockObj.transform, false);
        MansionDoorFactory.CreateLocalBox(clockVisual.transform, "GearBody", Vector3.zero, new Vector3(0.18f, 0.18f, 0.05f), BrassGold, removeCollider: true);
        GameObject gearCross = MansionDoorFactory.CreateLocalBox(clockVisual.transform, "GearCross", Vector3.zero, new Vector3(0.18f, 0.18f, 0.05f), BrassGold, removeCollider: true);
        gearCross.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        var clockPickup = clockObj.AddComponent<ClockPiecePickup>();
        clockPickup.Configure("clock_piece_daughter_room", clockVisual.transform);

        manager.Configure(slots, initialItems, sealCover, clockPickup);

        // Hint note on the left end of the table
        GameObject noteObj = new GameObject("Nota_Enigma_QuartoFilha");
        noteObj.transform.SetParent(root.transform, false);
        noteObj.transform.localPosition = new Vector3(-1.05f, 0.87f, 0.14f);
        noteObj.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
        MansionDoorFactory.CreateLocalBox(noteObj.transform, "Paper", Vector3.zero, new Vector3(0.24f, 0.01f, 0.30f), PaperWhite, removeCollider: true);
        var noteCol = noteObj.AddComponent<BoxCollider>();
        noteCol.size = new Vector3(0.28f, 0.08f, 0.34f);
        var note = noteObj.AddComponent<InspectableNote>();
        var noteSo = new SerializedObject(note);
        var titleProp = noteSo.FindProperty("noteTitle");
        if (titleProp != null) titleProp.stringValue = "Diario de Elita";
        var bodyProp = noteSo.FindProperty("noteContent");
        if (bodyProp != null) bodyProp.stringValue = "A ordem correta na prateleira:\n\n1. Primeiro o SOL desperta o dia.\n2. Depois a LUA ilumina a noite.\n3. Por fim, a ESTRELA guia os sonhos.";
        noteSo.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(root);
    }

    private static OrderPuzzleItem CreateOrderItem(
        Transform parent, string objName, string id, string displayName, int targetSlot,
        PrimitiveType shape, Vector3 scale, Vector3 localOffset, Color color, Vector3? rotEuler = null)
    {
        GameObject itemObj = new GameObject(objName);
        itemObj.transform.SetParent(parent, false);

        GameObject visualRoot = new GameObject("VisualModel");
        visualRoot.transform.SetParent(itemObj.transform, false);

        GameObject prim = GameObject.CreatePrimitive(shape);
        prim.name = "PlaceholderMesh";
        prim.transform.SetParent(visualRoot.transform, false);
        prim.transform.localPosition = localOffset;
        prim.transform.localScale = scale;
        if (rotEuler.HasValue) prim.transform.localRotation = Quaternion.Euler(rotEuler.Value);
        Object.DestroyImmediate(prim.GetComponent<Collider>());
        MansionDoorFactory.ApplyPersistentColor(prim, color);

        var item = itemObj.AddComponent<OrderPuzzleItem>();
        item.Configure(id, displayName, targetSlot, visualRoot.transform);
        return item;
    }

    private static void BuildLavanderiaTypewriter()
    {
        GameObject old = GameObject.Find("Lavanderia_SaveTypewriter");
        if (old != null) Object.DestroyImmediate(old);

        // Lavanderia (Floor 1, y = 0.0, X from -6.9 to +5.48, Z from 6.9 to 15.9)
        GameObject root = new GameObject("Lavanderia_SaveTypewriter");
        root.transform.position = new Vector3(-1.0f, 0.0f, 14.6f);
        root.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // faces South (-Z) toward entrance door

        // Small wooden desk/table
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Top", new Vector3(0f, 0.80f, 0f), new Vector3(1.10f, 0.06f, 0.65f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_FL", new Vector3(-0.48f, 0.39f, 0.25f), new Vector3(0.08f, 0.78f, 0.08f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_FR", new Vector3(0.48f, 0.39f, 0.25f), new Vector3(0.08f, 0.78f, 0.08f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_BL", new Vector3(-0.48f, 0.39f, -0.25f), new Vector3(0.08f, 0.78f, 0.08f), WoodDark);
        MansionDoorFactory.CreateLocalBox(root.transform, "Table_Leg_BR", new Vector3(0.48f, 0.39f, -0.25f), new Vector3(0.08f, 0.78f, 0.08f), WoodDark);

        // Interactive typewriter on top of table
        GameObject twObj = new GameObject("MaquinaDeEscrever");
        twObj.transform.SetParent(root.transform, false);
        twObj.transform.localPosition = new Vector3(0f, 0.83f, 0.02f);

        GameObject visualRoot = new GameObject("VisualRoot");
        visualRoot.transform.SetParent(twObj.transform, false);

        // Stylized retro typewriter placeholder (body + angled keyboard + carriage roller + white paper)
        MansionDoorFactory.CreateLocalBox(visualRoot.transform, "Chassis", new Vector3(0f, 0.07f, -0.02f), new Vector3(0.40f, 0.14f, 0.32f), DarkIron, removeCollider: true);
        GameObject keys = MansionDoorFactory.CreateLocalBox(visualRoot.transform, "Keybed", new Vector3(0f, 0.05f, 0.14f), new Vector3(0.36f, 0.05f, 0.14f), WoodMedium, removeCollider: true);
        keys.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
        MansionDoorFactory.CreateLocalBox(visualRoot.transform, "Carriage", new Vector3(0f, 0.17f, -0.10f), new Vector3(0.46f, 0.07f, 0.09f), DarkIron, removeCollider: true);
        GameObject paper = MansionDoorFactory.CreateLocalBox(visualRoot.transform, "PaperSheet", new Vector3(0f, 0.27f, -0.12f), new Vector3(0.24f, 0.22f, 0.01f), PaperWhite, removeCollider: true);
        paper.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

        var col = twObj.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.16f, 0f);
        col.size = new Vector3(0.52f, 0.36f, 0.44f);

        var saveStation = twObj.AddComponent<TypewriterSaveStation>();
        saveStation.ConfigureVisualRoot(visualRoot.transform);

        EditorUtility.SetDirty(root);
    }

    private static void EnsureSaveBootstrap()
    {
        if (Object.FindAnyObjectByType<GameSaveBootstrap>() != null) return;
        GameObject go = new GameObject("GameSaveBootstrap");
        go.AddComponent<GameSaveBootstrap>();
        EditorUtility.SetDirty(go);
    }
}
