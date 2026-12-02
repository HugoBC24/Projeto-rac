using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Interaction;
using ProjectRac.Puzzle;

namespace ProjectRac.Editor.Map
{
    public static class MansionKitchenAndDrawersBuilder
    {
        public const string RootName = "Mansion_ClockKitchenAndDrawers";

        private static readonly Color WoodDark = new Color(0.22f, 0.13f, 0.08f, 1f);
        private static readonly Color WoodMedium = new Color(0.36f, 0.22f, 0.13f, 1f);
        private static readonly Color StoneCounter = new Color(0.46f, 0.45f, 0.43f, 1f);
        private static readonly Color IronDark = new Color(0.14f, 0.14f, 0.16f, 1f);
        private static readonly Color CopperPot = new Color(0.68f, 0.36f, 0.18f, 1f);
        private static readonly Color CeramicCream = new Color(0.90f, 0.87f, 0.78f, 1f);
        private static readonly Color BrassGold = new Color(0.84f, 0.68f, 0.26f, 1f);
        private static readonly Color ClockDial = new Color(0.93f, 0.88f, 0.75f, 1f);

        [MenuItem("Tools/Build Attic Clock, Kitchen Furnishings & Extra Drawers")]
        public static GameObject BuildAll()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();

            GameObject existing = GameObject.Find(RootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(root, "Build Attic Clock, Kitchen & Extra Drawers");

            BuildAtticGrandClock(root.transform);
            BuildKitchenFurnishings(root.transform);
            BuildExtraEmptyDrawers(root.transform);
            RebakeMansionNavMesh();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MansionKitchenAndDrawersBuilder] Relogio do Sotao, Cozinha mobiliada e gavetas vazias extras montados.");
            return root;
        }

        private static void BuildAtticGrandClock(Transform parent)
        {
            // North center wall of Attic (Y = 7.70), facing South (-Z) toward the hatch ladder landing
            GameObject clock = new GameObject("Attic_GrandClock");
            clock.transform.SetParent(parent, false);
            clock.transform.position = new Vector3(-1.00f, 7.70f, -1.85f);
            clock.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Local +Z faces South into Attic

            var col = clock.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, 0f);
            col.size = new Vector3(1.25f, 2.70f, 0.90f);

            // Use real imported relogio.blend (AtticClock.fbx) if available, scaled cleanly to 2.60m tall
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/AtticClock.fbx");
            if (fbxAsset != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, clock.transform);
                model.name = "AtticClock_Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                var rends = model.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    if (b.size.y > 0.01f)
                    {
                        float s = 2.60f / b.size.y;
                        model.transform.localScale = Vector3.one * s;
                        b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        model.transform.localPosition = new Vector3(0f, clock.transform.position.y - b.min.y, 0f);
                    }
                }
            }
            else
            {
                MansionDoorFactory.CreateLocalBox(clock.transform, "Clock_FallbackBody", new Vector3(0f, 1.30f, 0f), new Vector3(1.0f, 2.60f, 0.65f), WoodDark, removeCollider: true);
            }

            // 3 visible golden gear slots on the lower front (appear one by one as player inserts Clock Pieces!)
            GameObject[] gearSlots = new GameObject[3];
            float[] gx = { -0.24f, 0f, 0.24f };
            for (int i = 0; i < 3; i++)
            {
                GameObject slot = MansionDoorFactory.CreateLocalBox(clock.transform, $"GearSlot_{i + 1:02}",
                    new Vector3(gx[i], 0.72f, 0.36f), new Vector3(0.15f, 0.15f, 0.05f), BrassGold, removeCollider: true);
                slot.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                slot.SetActive(false);
                gearSlots[i] = slot;
            }

            var director = Object.FindAnyObjectByType<AtticBossEncounterDirector>(FindObjectsInactive.Include);
            var clockCtrl = clock.AddComponent<AtticGrandClock>();
            clockCtrl.Configure(gearSlots, null, null, null, director);
            if (director != null)
            {
                var dSo = new SerializedObject(director);
                var cp = dSo.FindProperty("grandClockTransform");
                if (cp != null) cp.objectReferenceValue = clock.transform;
                dSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(director);
            }
            EditorUtility.SetDirty(clockCtrl);
        }

        private static void BuildKitchenFurnishings(Transform parent)
        {
            GameObject kitchen = new GameObject("Mansion_KitchenFurnishings");
            kitchen.transform.SetParent(parent, false);

            // 1. North Counter with Stone Sink, Brass Faucet & Wall Shelf (X: -13.1..-9.9, Z = 15.15 — clear of Movel_Cozinha at X=-18.5)
            GameObject sinkCounter = new GameObject("Kitchen_SinkCounter");
            sinkCounter.transform.SetParent(kitchen.transform, false);
            sinkCounter.transform.position = new Vector3(-11.50f, 0f, 15.15f);
            MansionDoorFactory.CreateLocalBox(sinkCounter.transform, "Cabinet_Body", new Vector3(0f, 0.44f, 0f), new Vector3(3.20f, 0.88f, 0.80f), WoodDark);
            MansionDoorFactory.CreateLocalBox(sinkCounter.transform, "Counter_Top", new Vector3(0f, 0.91f, 0f), new Vector3(3.26f, 0.06f, 0.86f), StoneCounter);
            MansionDoorFactory.CreateLocalBox(sinkCounter.transform, "Sink_Basin", new Vector3(0f, 0.95f, 0.04f), new Vector3(0.86f, 0.06f, 0.54f), IronDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(sinkCounter.transform, "Faucet_Stem", new Vector3(0f, 1.12f, 0.30f), new Vector3(0.05f, 0.32f, 0.05f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(sinkCounter.transform, "Faucet_Spout", new Vector3(0f, 1.25f, 0.18f), new Vector3(0.05f, 0.05f, 0.24f), BrassGold, removeCollider: true);
            // Overhead shelf with ceramic dishes & jars
            MansionDoorFactory.CreateLocalBox(sinkCounter.transform, "Upper_Shelf", new Vector3(0f, 2.05f, 0.22f), new Vector3(2.80f, 0.06f, 0.36f), WoodMedium, removeCollider: true);
            for (int i = -2; i <= 2; i++)
            {
                MansionDoorFactory.CreateLocalBox(sinkCounter.transform, $"DishStack_{i + 3}", new Vector3(i * 0.48f, 2.18f, 0.22f), new Vector3(0.24f, 0.20f, 0.24f), CeramicCream, removeCollider: true);
            }

            // 2. Vintage Cast-Iron Wood Stove with Stovepipe & Copper Pots on East-North wall (X = -7.65, Z = 12.20 — far from Door at Z = 5.1)
            GameObject stove = new GameObject("Kitchen_WoodStove");
            stove.transform.SetParent(kitchen.transform, false);
            stove.transform.position = new Vector3(-7.65f, 0f, 12.20f);
            stove.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            MansionDoorFactory.CreateLocalBox(stove.transform, "Stove_Body", new Vector3(0f, 0.46f, 0f), new Vector3(1.50f, 0.92f, 0.86f), IronDark);
            MansionDoorFactory.CreateLocalBox(stove.transform, "Oven_Door", new Vector3(0f, 0.42f, 0.44f), new Vector3(0.68f, 0.46f, 0.04f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(stove.transform, "Chimney_Pipe", new Vector3(0f, 2.25f, -0.25f), new Vector3(0.24f, 2.70f, 0.24f), IronDark);
            // Burners & copper pot
            MansionDoorFactory.CreateLocalBox(stove.transform, "Burner_L", new Vector3(-0.36f, 0.94f, 0.05f), new Vector3(0.32f, 0.03f, 0.32f), WoodDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(stove.transform, "Copper_Pot", new Vector3(0.32f, 1.06f, 0.05f), new Vector3(0.34f, 0.26f, 0.34f), CopperPot, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(stove.transform, "Copper_Kettle", new Vector3(-0.36f, 1.04f, 0.05f), new Vector3(0.24f, 0.22f, 0.24f), CopperPot, removeCollider: true);

            // 3. Center Wooden Prep Island (X = -14.20, Z = 9.80) with cutting board, pots & 2 empty interactive drawers!
            GameObject island = new GameObject("Kitchen_PrepIsland");
            island.transform.SetParent(kitchen.transform, false);
            island.transform.position = new Vector3(-14.20f, 0f, 9.80f);
            MansionDoorFactory.CreateLocalBox(island.transform, "Island_Top", new Vector3(0f, 0.88f, 0f), new Vector3(2.10f, 0.08f, 1.02f), WoodMedium);
            MansionDoorFactory.CreateLocalBox(island.transform, "Island_Base", new Vector3(0f, 0.24f, 0f), new Vector3(1.96f, 0.48f, 0.90f), WoodDark);
            MansionDoorFactory.CreateLocalBox(island.transform, "Island_Back", new Vector3(0f, 0.66f, 0.42f), new Vector3(1.96f, 0.36f, 0.06f), WoodDark);
            MansionDoorFactory.CreateLocalBox(island.transform, "CuttingBoard", new Vector3(-0.42f, 0.94f, 0.04f), new Vector3(0.46f, 0.03f, 0.34f), CeramicCream, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(island.transform, "SpiceJar_1", new Vector3(0.55f, 1.02f, -0.18f), new Vector3(0.14f, 0.20f, 0.14f), CopperPot, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(island.transform, "SpiceJar_2", new Vector3(0.75f, 1.00f, -0.10f), new Vector3(0.12f, 0.16f, 0.12f), CeramicCream, removeCollider: true);

            CreateEmptySlidingDrawer(island.transform, "KitchenIsland_Drawer_L", new Vector3(-0.48f, 0.66f, -0.02f), Vector3.back, 0.86f, 0.28f);
            CreateEmptySlidingDrawer(island.transform, "KitchenIsland_Drawer_R", new Vector3(0.48f, 0.66f, -0.02f), Vector3.back, 0.86f, 0.28f);

            // 4. Pantry Shelving Unit in South-West corner (X = -21.55, Z = 4.80 — clear of Candlestick at Z = 8.0)
            GameObject pantry = new GameObject("Kitchen_PantryRack");
            pantry.transform.SetParent(kitchen.transform, false);
            pantry.transform.position = new Vector3(-21.55f, 0f, 4.80f);
            MansionDoorFactory.CreateLocalBox(pantry.transform, "Pantry_Frame", new Vector3(0f, 1.15f, 0f), new Vector3(0.70f, 2.30f, 1.80f), WoodDark);
            MansionDoorFactory.CreateLocalBox(pantry.transform, "Pantry_Sack1", new Vector3(0.28f, 0.35f, -0.40f), new Vector3(0.32f, 0.42f, 0.40f), CeramicCream, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(pantry.transform, "Pantry_Jar1", new Vector3(0.28f, 1.30f, 0.35f), new Vector3(0.24f, 0.30f, 0.24f), CopperPot, removeCollider: true);
        }

        private static void BuildExtraEmptyDrawers(Transform parent)
        {
            GameObject group = new GameObject("Mansion_ExtraEmptyDrawers");
            group.transform.SetParent(parent, false);

            // 4 extra interactive empty dressers placed in clear spaces around Floor 1 & Floor 2
            BuildEmptyDresser(group.transform, "GaveteiroVazio_CorredorF1", new Vector3(8.20f, 0f, 6.25f), 180f);
            BuildEmptyDresser(group.transform, "GaveteiroVazio_SalaDeJantar", new Vector3(-21.70f, 0f, -12.50f), 90f);
            BuildEmptyDresser(group.transform, "GaveteiroVazio_Suite", new Vector3(5.80f, 3.85f, 15.20f), 180f);
            BuildEmptyDresser(group.transform, "GaveteiroVazio_CorredorNorteF2", new Vector3(0.20f, 3.85f, 6.25f), 180f);
        }

        private static void BuildEmptyDresser(Transform parent, string name, Vector3 worldPos, float yawDeg)
        {
            GameObject dresser = new GameObject(name);
            dresser.transform.SetParent(parent, false);
            dresser.transform.position = worldPos;
            dresser.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            MansionDoorFactory.CreateLocalBox(dresser.transform, "TopBoard", new Vector3(0f, 0.84f, 0f), new Vector3(1.04f, 0.06f, 0.58f), WoodDark);
            MansionDoorFactory.CreateLocalBox(dresser.transform, "BottomBase", new Vector3(0f, 0.06f, 0f), new Vector3(0.98f, 0.12f, 0.52f), WoodDark);
            MansionDoorFactory.CreateLocalBox(dresser.transform, "BackPanel", new Vector3(0f, 0.46f, -0.24f), new Vector3(0.98f, 0.72f, 0.04f), WoodMedium);
            MansionDoorFactory.CreateLocalBox(dresser.transform, "Side_L", new Vector3(-0.47f, 0.46f, 0f), new Vector3(0.04f, 0.72f, 0.52f), WoodDark);
            MansionDoorFactory.CreateLocalBox(dresser.transform, "Side_R", new Vector3(0.47f, 0.46f, 0f), new Vector3(0.04f, 0.72f, 0.52f), WoodDark);

            CreateEmptySlidingDrawer(dresser.transform, "Drawer_Top", new Vector3(0f, 0.62f, 0.02f), Vector3.forward, 0.90f, 0.26f);
            CreateEmptySlidingDrawer(dresser.transform, "Drawer_Bottom", new Vector3(0f, 0.28f, 0.02f), Vector3.forward, 0.90f, 0.26f);
        }

        private static void CreateEmptySlidingDrawer(
            Transform parent, string name, Vector3 localPos, Vector3 slideDir, float width, float height)
        {
            GameObject drawer = new GameObject(name);
            drawer.transform.SetParent(parent, false);
            drawer.transform.localPosition = localPos;

            float frontZ = slideDir.z >= 0f ? 0.24f : -0.24f;
            float handleZ = slideDir.z >= 0f ? 0.28f : -0.28f;

            var col = drawer.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, frontZ * 0.25f);
            col.size = new Vector3(width, height, 0.50f);

            var ctrl = drawer.AddComponent<DrawerController>();
            ctrl.Configure(drawer.transform, slideDir, 0.42f);

            MansionDoorFactory.CreateLocalBox(drawer.transform, "Front", new Vector3(0f, 0f, frontZ), new Vector3(width, height, 0.04f), WoodMedium, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(drawer.transform, "Bottom", new Vector3(0f, -height * 0.42f, 0f), new Vector3(width - 0.06f, 0.03f, 0.44f), WoodDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(drawer.transform, "Left", new Vector3(-width * 0.46f, 0f, 0f), new Vector3(0.03f, height - 0.05f, 0.44f), WoodDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(drawer.transform, "Right", new Vector3(width * 0.46f, 0f, 0f), new Vector3(0.03f, height - 0.05f, 0.44f), WoodDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(drawer.transform, "Handle", new Vector3(0f, 0f, handleZ), new Vector3(0.18f, 0.04f, 0.04f), BrassGold, removeCollider: true);
            EditorUtility.SetDirty(ctrl);
        }

        private static void RebakeMansionNavMesh()
        {
            GameObject mansion = GameObject.Find(MansionMapBuilder.MansionRootName);
            if (mansion == null) return;

            var slidingWallNames = new[] { "Attic_Wall_North", "Attic_Wall_West", "Attic_Wall_East" };
            var disabledCols = new System.Collections.Generic.List<Collider>();
            foreach (string wallName in slidingWallNames)
            {
                var wallObj = GameObject.Find(wallName);
                var col = wallObj != null ? wallObj.GetComponent<Collider>() : null;
                if (col != null && col.enabled)
                {
                    col.enabled = false;
                    disabledCols.Add(col);
                }
            }

            Physics.SyncTransforms();

            var surface = mansion.GetComponent<NavMeshSurface>();
            if (surface != null)
            {
                surface.collectObjects = CollectObjects.Volume;
                surface.center = new Vector3(0f, 5.8f, 0f);
                surface.size = new Vector3(48f, 14f, 36f);
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();
            }

            foreach (var col in disabledCols) col.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
