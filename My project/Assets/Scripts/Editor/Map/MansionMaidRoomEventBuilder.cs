using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Map;
using ProjectRac.Puzzle;
using ProjectRac.UI;

namespace ProjectRac.Editor.Map
{
    public static class MansionMaidRoomEventBuilder
    {
        public const string RootName = "MaidRoom_SecretAndEvent";

        private static readonly Color WoodDark = new Color(0.22f, 0.13f, 0.08f, 1f);
        private static readonly Color WoodPanel = new Color(0.32f, 0.21f, 0.13f, 1f);
        private static readonly Color StoneAlcove = new Color(0.18f, 0.17f, 0.19f, 1f);
        private static readonly Color PlateCeramic = new Color(0.92f, 0.90f, 0.84f, 1f);
        private static readonly Color BrassTrim = new Color(0.82f, 0.66f, 0.26f, 1f);

        private const string CaretakerDialogueText =
            "Eu limpei cada mancha, engoli cada insulto, cuidei de voc\u00ea quando seus pais nem olhavam para o seu rosto! " +
            "E quando adoeci, me deixaram morrer neste cub\u00edculo! Quer fugir? Ent\u00e3o v\u00e1 at\u00e9 o " +
            "<b>quarto dos seus queridos pais</b> \u2014 veja o que eles escondiam atr\u00e1s das roupas caras para se protegerem de gente como n\u00f3s!";

        [MenuItem("Tools/Build Maid Room Event & Secret Passage")]
        public static GameObject BuildAll()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();

            GameObject existing = GameObject.Find(RootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(root, "Build Maid Room Event & Secret Passage");

            BuildFirstEntryPlatesEvent(root.transform);
            BuildSecretPassageAndWireOrderPuzzle(root.transform);
            RebakeMansionNavMesh();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MansionMaidRoomEventBuilder] Evento de entrada do Quarto da Maid (pratos + dialogo da Cuidadora) e passagem secreta montados.");
            return root;
        }

        private static void BuildFirstEntryPlatesEvent(Transform parent)
        {
            const float floorY = 3.85f;

            // Service table with 5 ceramic plates directly ahead when entering Door_QuartoMaid (-19.65, 3.85, 6.90)
            GameObject tableRoot = new GameObject("Maid_PlatesTable");
            tableRoot.transform.SetParent(parent, false);
            tableRoot.transform.position = new Vector3(-18.60f, floorY, 10.60f);

            MansionDoorFactory.CreateLocalBox(tableRoot.transform, "Table_Top", new Vector3(0f, 0.78f, 0f), new Vector3(1.25f, 0.06f, 0.65f), WoodPanel);
            MansionDoorFactory.CreateLocalBox(tableRoot.transform, "Leg_FL", new Vector3(-0.55f, 0.38f, -0.26f), new Vector3(0.07f, 0.76f, 0.07f), WoodDark);
            MansionDoorFactory.CreateLocalBox(tableRoot.transform, "Leg_FR", new Vector3(0.55f, 0.38f, -0.26f), new Vector3(0.07f, 0.76f, 0.07f), WoodDark);
            MansionDoorFactory.CreateLocalBox(tableRoot.transform, "Leg_BL", new Vector3(-0.55f, 0.38f, 0.26f), new Vector3(0.07f, 0.76f, 0.07f), WoodDark);
            MansionDoorFactory.CreateLocalBox(tableRoot.transform, "Leg_BR", new Vector3(0.55f, 0.38f, 0.26f), new Vector3(0.07f, 0.76f, 0.07f), WoodDark);

            Vector3[] plateOffsets =
            {
                new Vector3(-0.36f, 0.83f, -0.08f),
                new Vector3(-0.18f, 0.83f, 0.12f),
                new Vector3(0.02f, 0.83f, -0.06f),
                new Vector3(0.22f, 0.83f, 0.10f),
                new Vector3(0.38f, 0.83f, -0.05f)
            };

            Transform[] plates = new Transform[plateOffsets.Length];
            for (int i = 0; i < plateOffsets.Length; i++)
            {
                GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plate.name = $"Plate_{i + 1:02}";
                plate.transform.SetParent(tableRoot.transform, false);
                plate.transform.localPosition = plateOffsets[i];
                plate.transform.localScale = new Vector3(0.24f, 0.014f, 0.24f);
                Object.DestroyImmediate(plate.GetComponent<Collider>());
                MansionDoorFactory.ApplyPersistentColor(plate, PlateCeramic);
                plates[i] = plate.transform;
            }

            // Shattered ceramic shards on the floor (hidden until plates crash)
            GameObject shardsRoot = new GameObject("Shattered_PlateShards");
            shardsRoot.transform.SetParent(tableRoot.transform, false);
            shardsRoot.transform.localPosition = Vector3.zero;
            for (int i = 0; i < 14; i++)
            {
                float angle = i * 0.78f;
                float dist = 0.25f + (i % 4) * 0.28f;
                GameObject shard = MansionDoorFactory.CreateLocalBox(
                    shardsRoot.transform,
                    $"Shard_{i + 1:02}",
                    new Vector3(Mathf.Cos(angle) * dist, 0.012f, Mathf.Sin(angle) * dist - 0.35f),
                    new Vector3(0.09f + (i % 3) * 0.03f, 0.012f, 0.06f + (i % 2) * 0.04f),
                    PlateCeramic,
                    removeCollider: true);
                shard.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
            }
            shardsRoot.SetActive(false);

            // Trigger volume right inside Door_QuartoMaid
            GameObject trigObj = new GameObject("MaidRoom_EncounterTrigger");
            trigObj.transform.SetParent(parent, false);
            trigObj.transform.position = new Vector3(-19.50f, floorY + 1.40f, 8.60f);

            var col = trigObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(4.20f, 2.80f, 2.80f);

            var vnUI = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            var shatterClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/SFX/sfx_plates_shatter.ogg");

            var dialogues = new List<VisualNovelDialogueLine>
            {
                new VisualNovelDialogueLine
                {
                    speakerName = "Cuidadora",
                    speakerNameColor = new Color(0.92f, 0.32f, 0.32f, 1f),
                    text = CaretakerDialogueText,
                    characterSprite = null,
                    slot = CharacterSlot.Center,
                    keepOtherCharacters = false
                }
            };

            var trigger = trigObj.AddComponent<MaidRoomEncounterTrigger>();
            trigger.Configure(vnUI, plates, shardsRoot, shatterClip, dialogues);
            EditorUtility.SetDirty(trigger);
        }

        private static void BuildSecretPassageAndWireOrderPuzzle(Transform parent)
        {
            const float floorY = 3.85f;
            const float wallH = 3.60f;

            // Imposing floor-to-ceiling Victorian Wardrobe occupying the entire East-North nook of Quarto da Maid.
            // Rotated -90 Y so local +Z faces West (-X) into Quarto da Maid (required by CabinetController),
            // local +X = North (+Z), local -X = South (-Z), local -Z = East (+X wall).
            GameObject wardrobe = new GameObject("Armario_Secreto_QuartoMaid");
            wardrobe.transform.SetParent(parent, false);
            wardrobe.transform.position = new Vector3(-2.20f, floorY, 13.72f);
            wardrobe.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            // Outer wooden carcass (local X in [-1.94, +1.94], local Z in [-1.39, +1.39])
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_SouthSide",
                new Vector3(-1.90f, wallH * 0.5f, 0f), new Vector3(0.14f, wallH, 2.78f), WoodDark);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_NorthSide",
                new Vector3(1.90f, wallH * 0.5f, 0f), new Vector3(0.14f, wallH, 2.78f), WoodDark);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_CrownTop",
                new Vector3(0f, 3.25f, 0f), new Vector3(3.94f, 0.70f, 2.84f), WoodDark);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_BasePlinth",
                new Vector3(0f, 0.05f, 0f), new Vector3(3.92f, 0.10f, 2.82f), WoodDark, removeCollider: true);

            // Front side frames (at local Z = +1.34) framing the 1.64m central double-door opening (X in [-0.82, +0.82])
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_FrontFrame_N",
                new Vector3(1.36f, 1.45f, 1.34f), new Vector3(1.08f, 2.90f, 0.12f), WoodPanel);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_FrontFrame_S",
                new Vector3(-1.36f, 1.45f, 1.34f), new Vector3(1.08f, 2.90f, 0.12f), WoodPanel);

            // Interactive double doors controlled by CabinetController (start closed; open & close with [E])
            GameObject leftPivot = new GameObject("LeftDoor_Pivot");
            leftPivot.transform.SetParent(wardrobe.transform, false);
            leftPivot.transform.localPosition = new Vector3(0.82f, 1.44f, 1.36f);
            MansionDoorFactory.CreateLocalBox(leftPivot.transform, "Door_Leaf_L",
                new Vector3(-0.405f, 0f, 0f), new Vector3(0.80f, 2.76f, 0.06f), WoodPanel);
            MansionDoorFactory.CreateLocalBox(leftPivot.transform, "Handle_L",
                new Vector3(-0.72f, -0.05f, 0.05f), new Vector3(0.04f, 0.22f, 0.05f), BrassTrim, removeCollider: true);

            GameObject rightPivot = new GameObject("RightDoor_Pivot");
            rightPivot.transform.SetParent(wardrobe.transform, false);
            rightPivot.transform.localPosition = new Vector3(-0.82f, 1.44f, 1.36f);
            MansionDoorFactory.CreateLocalBox(rightPivot.transform, "Door_Leaf_R",
                new Vector3(0.405f, 0f, 0f), new Vector3(0.80f, 2.76f, 0.06f), WoodPanel);
            MansionDoorFactory.CreateLocalBox(rightPivot.transform, "Handle_R",
                new Vector3(0.72f, -0.05f, 0.05f), new Vector3(0.04f, 0.22f, 0.05f), BrassTrim, removeCollider: true);

            var cabinetCtrl = wardrobe.AddComponent<CabinetController>();
            cabinetCtrl.Configure(leftPivot.transform, rightPivot.transform, 105f, -105f);
            EditorUtility.SetDirty(cabinetCtrl);

            // Interior shelves & brass clothes hanging rod
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_Shelf_Top",
                new Vector3(0f, 2.28f, 0.78f), new Vector3(3.66f, 0.06f, 0.96f), WoodDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_CoatRod",
                new Vector3(0f, 2.08f, 0.90f), new Vector3(3.56f, 0.05f, 0.05f), BrassTrim, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_Shelf_SideN",
                new Vector3(1.36f, 1.25f, 0.78f), new Vector3(0.96f, 0.06f, 0.96f), WoodDark);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Wardrobe_Shelf_SideS",
                new Vector3(-1.36f, 1.25f, 0.78f), new Vector3(0.96f, 0.06f, 0.96f), WoodDark);

            // Interior partition framing the 1.22m false-back secret doorway (X in [-0.61, +0.61] at Z = +0.20)
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "FalseBack_FrameN",
                new Vector3(1.24f, 1.45f, 0.20f), new Vector3(1.24f, 2.90f, 0.14f), WoodDark);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "FalseBack_FrameS",
                new Vector3(-1.24f, 1.45f, 0.20f), new Vector3(1.24f, 2.90f, 0.14f), WoodDark);

            // Sliding false back panel (width 1.22m; slides -1.20m along local X -> outer edge at -1.81m, 100% INSIDE -1.90m side wall!)
            GameObject slidingDoorObj = new GameObject("SecretPassage_SlidingWall");
            slidingDoorObj.transform.SetParent(wardrobe.transform, false);
            slidingDoorObj.transform.localPosition = new Vector3(0f, 1.40f, 0.22f);

            MansionDoorFactory.CreateLocalBox(slidingDoorObj.transform, "FalseBack_Wood",
                Vector3.zero, new Vector3(1.22f, 2.75f, 0.10f), WoodPanel);
            MansionDoorFactory.CreateLocalBox(slidingDoorObj.transform, "FalseBack_Molding",
                new Vector3(0f, 0f, 0.06f), new Vector3(0.08f, 2.55f, 0.03f), WoodDark, removeCollider: true);

            var obstacle = slidingDoorObj.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1.24f, 2.75f, 0.22f);
            obstacle.carving = true;

            var openClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/SFX/sfx_secret_passage_open.wav");
            var passageDoor = slidingDoorObj.AddComponent<SecretPassageDoor>();
            passageDoor.Configure(slidingDoorObj.transform, new Vector3(-1.20f, 0f, 0f), obstacle, openClip);
            EditorUtility.SetDirty(passageDoor);

            // Hidden compartment behind the false back (local Z in [-1.30, +0.10]): pedestal + candlelight
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Secret_Shelf_Base",
                new Vector3(0f, 0.46f, -0.62f), new Vector3(1.38f, 0.92f, 0.72f), StoneAlcove);
            MansionDoorFactory.CreateLocalBox(wardrobe.transform, "Secret_Shelf_Top",
                new Vector3(0f, 0.95f, -0.62f), new Vector3(1.46f, 0.06f, 0.78f), BrassTrim);

            GameObject alcoveLightObj = new GameObject("Secret_Wardrobe_Light");
            alcoveLightObj.transform.SetParent(wardrobe.transform, false);
            alcoveLightObj.transform.localPosition = new Vector3(0f, 2.20f, -0.45f);
            var light = alcoveLightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.74f, 0.42f, 1f);
            light.intensity = 4.2f;
            light.range = 6.5f;
            light.shadows = LightShadows.None;
            alcoveLightObj.AddComponent<CandlelightFlicker>().Configure(4.2f, 0.35f, 5.0f);

            // Ensure BOTH ClockPiece_QuartoFilha AND Key_QuartoPais exist inside the wardrobe's hidden compartment (idempotent!)
            var orderPuzzle = Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
            if (orderPuzzle != null)
            {
                var so = new SerializedObject(orderPuzzle);
                var clockPiece = so.FindProperty("rewardClockPiece")?.objectReferenceValue as ClockPiecePickup;
                var oldSeal = so.FindProperty("rewardSealCover")?.objectReferenceValue as GameObject;
                KeyItemPickup parentsKey = null;
                foreach (var k in Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include))
                {
                    if (k != null && k.KeyId == "key_quarto_pais") { parentsKey = k; break; }
                }

                if (clockPiece == null)
                {
                    clockPiece = CreateWardrobeClockPiece(wardrobe.transform);
                }
                else
                {
                    clockPiece.transform.SetParent(wardrobe.transform, false);
                }
                clockPiece.transform.localPosition = new Vector3(0.34f, 1.24f, -0.62f);
                clockPiece.gameObject.SetActive(false);
                EditorUtility.SetDirty(clockPiece);

                if (parentsKey == null)
                {
                    parentsKey = CreateWardrobeParentsKey(wardrobe.transform);
                }
                else
                {
                    parentsKey.transform.SetParent(wardrobe.transform, false);
                }
                parentsKey.transform.localPosition = new Vector3(-0.34f, 1.18f, -0.62f);
                parentsKey.gameObject.SetActive(false);
                EditorUtility.SetDirty(parentsKey);

                Transform oldComp = orderPuzzle.transform.Find("RewardCompartment");
                if (oldComp != null) oldComp.gameObject.SetActive(false);
                if (oldSeal != null) oldSeal.SetActive(false);

                orderPuzzle.SetSecretPassageDoor(passageDoor, clockPiece, parentsKey);
                EditorUtility.SetDirty(orderPuzzle);
            }
        }

        private static ClockPiecePickup CreateWardrobeClockPiece(Transform parent)
        {
            GameObject pieceObj = new GameObject("ClockPiece_QuartoFilha");
            pieceObj.transform.SetParent(parent, false);
            var col = pieceObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.40f, 0.40f, 0.40f);

            GameObject visual = new GameObject("ClockPiece_Visual");
            visual.transform.SetParent(pieceObj.transform, false);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Gear_Core", Vector3.zero, new Vector3(0.18f, 0.18f, 0.06f), BrassTrim, removeCollider: true);
            GameObject crossA = MansionDoorFactory.CreateLocalBox(visual.transform, "Gear_CrossA", Vector3.zero, new Vector3(0.26f, 0.07f, 0.05f), BrassTrim, removeCollider: true);
            crossA.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Gear_CrossB", Vector3.zero, new Vector3(0.07f, 0.26f, 0.05f), BrassTrim, removeCollider: true);

            var pickup = pieceObj.AddComponent<ClockPiecePickup>();
            pickup.Configure("clock_piece_daughter_room", visual.transform);
            return pickup;
        }

        private static KeyItemPickup CreateWardrobeParentsKey(Transform parent)
        {
            GameObject keyObj = new GameObject("Key_QuartoPais");
            keyObj.transform.SetParent(parent, false);
            var col = keyObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.32f, 0.24f, 0.42f);

            GameObject visual = new GameObject("Key_Visual");
            visual.transform.SetParent(keyObj.transform, false);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Key_Ring", new Vector3(0f, 0f, -0.10f), new Vector3(0.11f, 0.03f, 0.11f), BrassTrim, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Key_Shaft", new Vector3(0f, 0f, 0.04f), new Vector3(0.032f, 0.025f, 0.20f), BrassTrim, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Key_Teeth", new Vector3(0.04f, 0f, 0.11f), new Vector3(0.06f, 0.025f, 0.05f), BrassTrim, removeCollider: true);

            var pickup = keyObj.AddComponent<KeyItemPickup>();
            pickup.Configure("key_quarto_pais", "Chave", visual.transform, "[E] Pegar Chave", "Voce pegou uma chave.", freestandingAnimation: true);
            return pickup;
        }

        private static void RebakeMansionNavMesh()
        {
            GameObject mansion = GameObject.Find(MansionMapBuilder.MansionRootName);
            if (mansion == null) return;
            Physics.SyncTransforms();

            var surface = mansion.GetComponent<NavMeshSurface>();
            if (surface != null)
            {
                surface.collectObjects = CollectObjects.Volume;
                surface.center = new Vector3(0f, 3.8f, 0f);
                surface.size = new Vector3(48f, 10f, 36f);
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();
            }
        }
    }
}
