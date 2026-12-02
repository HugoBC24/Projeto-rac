using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Editor.Enemy;
using ProjectRac.Enemy;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Map;
using ProjectRac.UI;

namespace ProjectRac.Editor.Map
{
    public static class MansionAtticBuilder
    {
        public const string AtticRootName = "Mansion_Attic";

        private static readonly Color RoofWood = new Color(0.28f, 0.21f, 0.16f, 1f);
        private static readonly Color AtticWall = new Color(0.24f, 0.19f, 0.15f, 1f);
        private static readonly Color BeamDark = new Color(0.16f, 0.11f, 0.08f, 1f);
        private static readonly Color LadderWood = new Color(0.44f, 0.31f, 0.19f, 1f);
        private static readonly Color CordRope = new Color(0.84f, 0.78f, 0.62f, 1f);
        private static readonly Color BrassGold = new Color(0.86f, 0.70f, 0.24f, 1f);

        // Wide hatch opening in Floor 2 South Corridor directly above Door_MainEntrance:
        // World bounds: X in [-3.65, 0.30] (length 3.95m -> >0.9m head clearance all the way up!), Z in [-15.20, -13.70]
        private const float HatchMinX = -3.65f;
        private const float HatchMaxX = 0.30f;
        private const float HatchMinZ = -15.20f;
        private const float HatchMaxZ = -13.70f;
        private const float AtticFloorY = 7.70f;

        [MenuItem("Tools/Build Mansion Attic, Hatch & Key")]
        public static GameObject BuildAll()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();

            CarveRoofOpeningForAttic();

            GameObject existing = GameObject.Find(AtticRootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(AtticRootName);
            root.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(root, "Build Mansion Attic & Retractable Ladder");

            BuildAtticHatchAndRetractableLadder(root.transform);
            BuildAtticRoom(root.transform);
            PlaceAtticKeyInParentsChest();
            RebakeMansionNavMesh();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MansionAtticBuilder] Sotao no 2o andar, alcapao com fio/escada retratil e Chave do Sotao no ParentsChest montados.");
            return root;
        }

        private static void CarveRoofOpeningForAttic()
        {
            GameObject mansion = GameObject.Find(MansionMapBuilder.MansionRootName);
            if (mansion == null) return;

            Transform roof = mansion.transform.Find("Roof");
            if (roof == null) return;

            for (int i = roof.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(roof.GetChild(i).gameObject);
            }

            // Convert world hatch bounds into MansionMap local coordinates (scale 1.5, 1.0, 1.5)
            float sx = mansion.transform.lossyScale.x;
            float sz = mansion.transform.lossyScale.z;
            float hMinX = HatchMinX / sx;
            float hMaxX = HatchMaxX / sx;
            float hMinZ = HatchMinZ / sz;
            float hMaxZ = HatchMaxZ / sz;
            float yCenter = MansionLayoutData.Floor2SurfaceY + MansionLayoutData.FloorHeight + (MansionLayoutData.SlabThickness * 0.5f);

            CreateRoofPanel(roof, "Roof_North", MansionLayoutData.XWest, MansionLayoutData.XEast, hMaxZ, MansionLayoutData.ZNorth, yCenter);
            CreateRoofPanel(roof, "Roof_South", MansionLayoutData.XWest, MansionLayoutData.XEast, MansionLayoutData.ZSouth, hMinZ, yCenter);
            CreateRoofPanel(roof, "Roof_West", MansionLayoutData.XWest, hMinX, hMinZ, hMaxZ, yCenter);
            CreateRoofPanel(roof, "Roof_East", hMaxX, MansionLayoutData.XEast, hMinZ, hMaxZ, yCenter);
        }

        private static void CreateRoofPanel(Transform parent, string name, float minX, float maxX, float minZ, float maxZ, float yCenter)
        {
            float sizeX = maxX - minX;
            float sizeZ = maxZ - minZ;
            if (sizeX <= 0.02f || sizeZ <= 0.02f) return;

            MansionDoorFactory.CreateLocalBox(
                parent,
                name,
                new Vector3((minX + maxX) * 0.5f, yCenter, (minZ + maxZ) * 0.5f),
                new Vector3(sizeX, MansionLayoutData.SlabThickness, sizeZ),
                RoofWood);
        }

        private static void BuildAtticHatchAndRetractableLadder(Transform parent)
        {
            float hatchLen = HatchMaxX - HatchMinX; // 3.95m
            float centerX = (HatchMinX + HatchMaxX) * 0.5f; // -1.675
            float centerZ = (HatchMinZ + HatchMaxZ) * 0.5f; // -14.45

            GameObject hatchRoot = new GameObject("Attic_HatchAndLadder");
            hatchRoot.transform.SetParent(parent, false);
            hatchRoot.transform.position = new Vector3(centerX, 7.45f, centerZ);

            // Wooden hatch frame trim on ceiling
            MansionDoorFactory.CreateLocalBox(hatchRoot.transform, "Frame_N", new Vector3(0f, -0.02f, 0.78f), new Vector3(hatchLen + 0.16f, 0.10f, 0.10f), BeamDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(hatchRoot.transform, "Frame_S", new Vector3(0f, -0.02f, -0.78f), new Vector3(hatchLen + 0.16f, 0.10f, 0.10f), BeamDark, removeCollider: true);

            // Hinged ceiling trapdoor on the NORTH edge (Z = +0.74) so rotating +95 deg around X swings it
            // UPWARD flush against HatchRail_North — 100% clear of the ladder walkway!
            GameObject hatchPivot = new GameObject("Hatch_Pivot");
            hatchPivot.transform.SetParent(hatchRoot.transform, false);
            hatchPivot.transform.localPosition = new Vector3(0f, 0.04f, 0.74f);
            GameObject doorPanel = MansionDoorFactory.CreateLocalBox(hatchPivot.transform, "Hatch_DoorPanel",
                new Vector3(0f, 0f, -0.74f), new Vector3(hatchLen - 0.04f, 0.10f, 1.48f), LadderWood);
            Collider hatchDoorCol = doorPanel.GetComponent<Collider>();

            // Hanging pull cord + brass ring descending down into Floor 2 corridor (reachable at Y ~ 5.55)
            GameObject cordObj = new GameObject("Attic_PullCord");
            cordObj.transform.SetParent(hatchRoot.transform, false);
            cordObj.transform.localPosition = new Vector3(0.45f, -1.05f, 0f);

            var cordCol = cordObj.AddComponent<BoxCollider>();
            cordCol.size = new Vector3(0.55f, 2.20f, 0.55f);

            MansionDoorFactory.CreateLocalBox(cordObj.transform, "Cord_Rope",
                new Vector3(0f, 0.12f, 0f), new Vector3(0.03f, 1.85f, 0.03f), CordRope, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(cordObj.transform, "Cord_BrassRing",
                new Vector3(0f, -0.82f, 0f), new Vector3(0.11f, 0.11f, 0.04f), BrassGold, removeCollider: true);

            // Smoothly extending wooden ladder anchored at the top-East hatch edge (world X = -0.10, Y = 7.70)
            // Scales smoothly from (0.12, 0.12, 1) -> (1, 1, 1) so it visibly drops down from the ceiling!
            GameObject ladderPivot = new GameObject("Attic_DeployedLadder");
            ladderPivot.transform.SetParent(hatchRoot.transform, false);
            ladderPivot.transform.localPosition = new Vector3(HatchMaxX - centerX - 0.25f, 0.25f, 0f);

            float totalRise = AtticFloorY - 3.85f; // 3.85m
            float totalRun = 4.70f;                // pitch ~39.3 deg (well below 45 deg CharacterController slopeLimit)
            float slopeLen = Mathf.Sqrt(totalRise * totalRise + totalRun * totalRun);
            float pitchDeg = Mathf.Atan2(totalRise, totalRun) * Mathf.Rad2Deg;
            Quaternion slopeRot = Quaternion.Euler(0f, 0f, pitchDeg);
            Vector3 midLocal = new Vector3(-totalRun * 0.5f, -totalRise * 0.5f, 0f);

            GameObject railN = MansionDoorFactory.CreateLocalBox(ladderPivot.transform, "Ladder_Rail_N",
                midLocal + new Vector3(0f, 0f, 0.44f), new Vector3(slopeLen, 0.12f, 0.08f), LadderWood, removeCollider: true);
            railN.transform.localRotation = slopeRot;
            GameObject railS = MansionDoorFactory.CreateLocalBox(ladderPivot.transform, "Ladder_Rail_S",
                midLocal + new Vector3(0f, 0f, -0.44f), new Vector3(slopeLen, 0.12f, 0.08f), LadderWood, removeCollider: true);
            railS.transform.localRotation = slopeRot;

            const int stepCount = 14;
            for (int i = 0; i < stepCount; i++)
            {
                float frac = (i + 0.5f) / stepCount;
                Vector3 stepPos = new Vector3(-totalRun * frac, -totalRise * frac, 0f);
                MansionDoorFactory.CreateLocalBox(ladderPivot.transform, $"Ladder_Step_{i + 1:02}",
                    stepPos, new Vector3(0.24f, 0.06f, 0.84f), LadderWood, removeCollider: true);
            }

            // Smooth climbable BoxCollider ramp (enabled once ladder finishes extending)
            GameObject rampObj = new GameObject("Ladder_WalkRampCollider");
            rampObj.transform.SetParent(ladderPivot.transform, false);
            rampObj.transform.SetLocalPositionAndRotation(midLocal + new Vector3(0f, -0.06f, 0f), slopeRot);
            var rampCol = rampObj.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(slopeLen + 0.20f, 0.14f, 0.96f);
            rampCol.enabled = false;

            ladderPivot.SetActive(false);

            var hatchComp = cordObj.AddComponent<AtticHatchLadder>();
            hatchComp.Configure(hatchPivot.transform, hatchDoorCol, ladderPivot.transform, rampCol, cordObj.transform);
            EditorUtility.SetDirty(hatchComp);
        }

        private static void BuildAtticRoom(Transform parent)
        {
            // Initial Attic room: X in [-11.5, 9.5], Z in [-15.6, -1.0]
            // Expanded Boss Arena (walls slide outward smoothly): X in [-16.5, 14.5], Z in [-15.6, +9.5]
            GameObject room = new GameObject("Attic_RoomStructure");
            room.transform.SetParent(parent, false);
            room.transform.position = Vector3.zero;

            const float minX = -11.5f, maxX = 9.5f, minZ = -15.6f, maxZ = -1.0f;
            const float expMinX = -16.5f, expMaxX = 14.5f, expMaxZ = 9.5f;
            const float wallH = 3.50f;
            float midY = AtticFloorY + wallH * 0.5f;

            // Perimeter walls (sized to cover the full expanded arena seamlessly as they slide outward!)
            GameObject wallNorth = MansionDoorFactory.CreateLocalBox(room.transform, "Attic_Wall_North",
                new Vector3((expMinX + expMaxX) * 0.5f, midY, maxZ), new Vector3(expMaxX - expMinX + 0.6f, wallH, 0.30f), AtticWall);
            MansionDoorFactory.CreateLocalBox(room.transform, "Attic_Wall_South",
                new Vector3((expMinX + expMaxX) * 0.5f, midY, minZ), new Vector3(expMaxX - expMinX + 0.6f, wallH, 0.30f), AtticWall);
            GameObject wallWest = MansionDoorFactory.CreateLocalBox(room.transform, "Attic_Wall_West",
                new Vector3(minX, midY, (minZ + expMaxZ) * 0.5f), new Vector3(0.30f, wallH, expMaxZ - minZ + 0.6f), AtticWall);
            GameObject wallEast = MansionDoorFactory.CreateLocalBox(room.transform, "Attic_Wall_East",
                new Vector3(maxX, midY, (minZ + expMaxZ) * 0.5f), new Vector3(0.30f, wallH, expMaxZ - minZ + 0.6f), AtticWall);

            // Full expanded ceiling + exposed dark wooden rafters
            MansionDoorFactory.CreateLocalBox(room.transform, "Attic_Ceiling",
                new Vector3((expMinX + expMaxX) * 0.5f, AtticFloorY + wallH, (minZ + expMaxZ) * 0.5f),
                new Vector3(expMaxX - expMinX + 0.8f, 0.25f, expMaxZ - minZ + 0.8f), BeamDark);

            for (float bx = -14.0f; bx <= 12.0f; bx += 4.5f)
            {
                MansionDoorFactory.CreateLocalBox(room.transform, $"Attic_Beam_{bx:F0}",
                    new Vector3(bx, AtticFloorY + wallH - 0.22f, (minZ + expMaxZ) * 0.5f),
                    new Vector3(0.28f, 0.32f, expMaxZ - minZ), BeamDark, removeCollider: true);
            }

            // Safety railing around North and West edges of the hatch opening (leaving East top landing open!)
            float rY = AtticFloorY + 0.52f;
            MansionDoorFactory.CreateLocalBox(room.transform, "HatchRail_North",
                new Vector3((HatchMinX + HatchMaxX) * 0.5f, rY, HatchMaxZ + 0.08f), new Vector3((HatchMaxX - HatchMinX) + 0.16f, 1.04f, 0.10f), BeamDark);
            MansionDoorFactory.CreateLocalBox(room.transform, "HatchRail_West",
                new Vector3(HatchMinX - 0.08f, rY, (HatchMinZ + HatchMaxZ) * 0.5f), new Vector3(0.10f, 1.04f, 1.60f), BeamDark);

            // Base Attic candlelight chandelier
            var mats = MansionCandleMeshFactory.LoadOrCreateMaterials();
            MansionCandleMeshFactory.CreateCeilingChandelier(
                room.transform, "Chandelier_Attic_Center", new Vector3(-1.0f, AtticFloorY + wallH - 0.12f, -7.8f),
                0.85f, 0.65f, 6, 7.5f, 16.0f, mats);

            // Extra lights revealed when the Boss Arena expands
            GameObject expandedLights = new GameObject("Attic_ExpandedArenaLights");
            expandedLights.transform.SetParent(room.transform, false);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                expandedLights.transform, "Chandelier_BossArena_North", new Vector3(-1.0f, AtticFloorY + wallH - 0.12f, 3.8f),
                0.85f, 0.72f, 6, 8.5f, 18.0f, mats);
            expandedLights.SetActive(false);

            // Instantiate Boss Cuidadora (inactive until 3rd Clock Piece is placed) + Boss Encounter Director
            EnemyRangedAI bossAI = null;
            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossCuidadoraAssetSetup.PrefabPath)
                                 ?? BossCuidadoraAssetSetup.BuildAll();
            if (bossPrefab != null)
            {
                GameObject bossInst = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, parent);
                bossInst.name = "Boss_Cuidadora";
                bossInst.transform.position = new Vector3(-1.0f, AtticFloorY, 2.5f);
                bossInst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                bossAI = bossInst.GetComponent<EnemyRangedAI>();
                bossInst.SetActive(false);
            }

            var director = parent.gameObject.AddComponent<AtticBossEncounterDirector>();
            var hatch = parent.GetComponentInChildren<AtticHatchLadder>(true);
            var vnUI = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            var expandClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/SFX/sfx_secret_passage_open.wav");
            var bossSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/VN/spriteBoss.png");
            var bossVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/VozBoss.mp3");
            var elitaSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/VN/spriteProtagonistaRaiva.png");
            var elitaVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/VozProta.mp3");

            var dialogues = new List<VisualNovelDialogueLine>
            {
                new VisualNovelDialogueLine
                {
                    speakerName = "Cuidadora",
                    speakerNameColor = new Color(0.92f, 0.30f, 0.30f, 1f),
                    text = "Voc\u00ea acha que pode simplesmente consertar o rel\u00f3gio e ir embora, como se o tempo apagasse tudo?! Esta casa vai cair amanh\u00e3... e voc\u00ea vai ficar presa aqui comigo, servindo \u00e0s mem\u00f3rias que tentou enterrar!",
                    characterSprite = bossSprite,
                    voiceClip = bossVoice,
                    slot = CharacterSlot.Right,
                    keepOtherCharacters = false
                },
                new VisualNovelDialogueLine
                {
                    speakerName = "Elita",
                    speakerNameColor = new Color(0.95f, 0.88f, 0.72f, 1f),
                    text = "Eu n\u00e3o escolhi o que eles fizeram! Mas eu n\u00e3o vou morrer presa no passado!",
                    characterSprite = elitaSprite,
                    voiceClip = elitaVoice,
                    slot = CharacterSlot.Left,
                    keepOtherCharacters = true
                }
            };

            var clockObj = GameObject.Find("Attic_GrandClock");
            director.Configure(
                hatch,
                wallNorth.transform,
                wallWest.transform,
                wallEast.transform,
                clockObj != null ? clockObj.transform : null,
                expandedLights,
                bossAI,
                vnUI,
                expandClip,
                dialogues);
            EditorUtility.SetDirty(director);
        }

        private static void PlaceAtticKeyInParentsChest()
        {
            var chest = Object.FindAnyObjectByType<ChestController>(FindObjectsInactive.Include);
            if (chest == null) return;

            Transform existing = chest.transform.Find("Key_Sotao");
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

            GameObject keyObj = new GameObject("Key_Sotao");
            keyObj.transform.SetParent(chest.transform, false);
            keyObj.transform.localPosition = new Vector3(-0.35f, 0.24f, 0.12f);

            var col = keyObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.32f, 0.20f, 0.42f);

            GameObject visual = new GameObject("Key_Visual");
            visual.transform.SetParent(keyObj.transform, false);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Key_Ring", new Vector3(0f, 0f, -0.10f), new Vector3(0.11f, 0.03f, 0.11f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Key_Shaft", new Vector3(0f, 0f, 0.04f), new Vector3(0.032f, 0.025f, 0.20f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Key_Teeth", new Vector3(0.04f, 0f, 0.11f), new Vector3(0.06f, 0.025f, 0.05f), BrassGold, removeCollider: true);

            var pickup = keyObj.AddComponent<KeyItemPickup>();
            pickup.Configure(
                AtticHatchLadder.AtticKeyId,
                "Chave",
                visual.transform,
                "[E] Pegar Chave",
                "Voce pegou uma chave.",
                freestandingAnimation: false);

            chest.SetAdditionalContainedColliders(new Collider[] { col });
            EditorUtility.SetDirty(pickup);
            EditorUtility.SetDirty(chest);
        }

        private static void RebakeMansionNavMesh()
        {
            GameObject mansion = GameObject.Find(MansionMapBuilder.MansionRootName);
            if (mansion == null) return;

            // Temporarily disable the 3 sliding Boss Arena wall colliders during bake so the expanded arena NavMesh is seamless
            var slidingWallNames = new[] { "Attic_Wall_North", "Attic_Wall_West", "Attic_Wall_East" };
            var disabledCols = new List<Collider>();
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
