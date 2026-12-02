using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.UI;

namespace ProjectRac.Editor.Map
{
    public static class MansionCandlestickPuzzleBuilder
    {
        public const string RootName = "Mansion_CandleLighting";

        private static readonly Color StoneDark = new Color(0.18f, 0.17f, 0.19f, 1f);
        private static readonly Color StoneTrim = new Color(0.30f, 0.29f, 0.31f, 1f);
        private static readonly Color BrassGold = new Color(0.86f, 0.70f, 0.24f, 1f);
        private static readonly Color SealColor = new Color(0.12f, 0.13f, 0.16f, 1f);
        private static readonly Color PaperColor = new Color(0.93f, 0.89f, 0.78f, 1f);

        private const string ClueNoteTitle = "Enigma das Tres Chamas";
        private const string ClueNoteBody =
            "Tres chamas guardam a ultima peca do relogio e a chave do quarto da empregada.\n\n" +
            "Muitos casticais iluminam seus muros, mas apenas tres cedem ao toque — " +
            "e exigem ser puxados na ordem da rotina da familia:\n\n" +
            "1. Primeiro, onde o banquete era servido.\n" +
            "2. Segundo, onde o fogo da lareira aquecia a noite.\n" +
            "3. Por fim, no andar de cima, no quarto da filha.\n\n" +
            "Um passo em falso fara as engrenagens recuarem.";

        [MenuItem("Tools/Build Mansion Candle Lighting & Puzzle")]
        public static GameObject BuildAll()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();

            DisableLegacyFloatingLights();

            GameObject existing = GameObject.Find(RootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(root, "Build Mansion Candle Lighting & Puzzle");

            var mats = MansionCandleMeshFactory.LoadOrCreateMaterials();
            var manager = root.AddComponent<CandlestickPuzzleManager>();

            GameObject chandeliersRoot = CreateGroup(root.transform, "Ceiling_Chandeliers");
            BuildCeilingChandeliers(chandeliersRoot.transform, mats);

            GameObject sconcesRoot = CreateGroup(root.transform, "Wall_Candlesticks");
            CandlestickInteractable[] mechanisms = BuildWallCandlesticks(sconcesRoot.transform, manager, mats);

            GameObject reliquaryRoot = CreateGroup(root.transform, "Hall_CandlestickReliquary");
            var (sealCover, clockPiece, maidKey) = BuildHallReliquaryAndClue(reliquaryRoot.transform);

            manager.Configure(mechanisms, sealCover, clockPiece, maidKey);
            EditorUtility.SetDirty(manager);

            RebakeMansionNavMesh();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MansionCandlestickPuzzleBuilder] Iluminacao por candelabros/casticais e puzzle dos 3 casticais montados em Game.unity.");
            return root;
        }

        private static void DisableLegacyFloatingLights()
        {
            GameObject mansion = GameObject.Find(MansionMapBuilder.MansionRootName);
            if (mansion == null) return;

            Transform legacyLighting = mansion.transform.Find("Lighting");
            if (legacyLighting == null) return;

            for (int i = legacyLighting.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(legacyLighting.GetChild(i).gameObject);
            }
        }

        private static void BuildCeilingChandeliers(Transform parent, MansionCandleMeshFactory.CandleMaterials mats)
        {
            // 1st Floor ceilings are at Y = 3.60m (except Hall double-height void whose roof is at Y = 7.45m)
            // 2nd Floor ceilings are at Y = 7.45m (Floor2SurfaceY 3.85 + FloorHeight 3.60)
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_Hall_Grand", new Vector3(-1.20f, 7.45f, -6.75f), 2.55f, 0.85f, 6, 9.0f, 17.5f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_SalaDeJantar", new Vector3(-14.70f, 3.60f, -6.30f), 0.90f, 0.60f, 4, 6.8f, 14.0f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_SalaDeEstar", new Vector3(13.50f, 3.60f, -6.30f), 0.90f, 0.60f, 4, 6.4f, 13.5f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_Cozinha", new Vector3(-14.70f, 3.60f, 9.60f), 0.85f, 0.50f, 4, 6.5f, 13.5f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_Lavanderia", new Vector3(-0.75f, 3.60f, 11.40f), 0.85f, 0.48f, 4, 6.2f, 13.0f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_Biblioteca", new Vector3(14.50f, 3.60f, 9.60f), 0.90f, 0.58f, 4, 6.2f, 13.5f, mats);

            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_F2_QuartoMaid", new Vector3(-11.55f, 7.45f, 11.40f), 0.85f, 0.50f, 4, 6.5f, 14.0f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_F2_Suite", new Vector3(5.85f, 7.45f, 11.40f), 0.85f, 0.52f, 4, 6.5f, 13.5f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_F2_QuartoPais", new Vector3(15.75f, 7.45f, -3.75f), 0.90f, 0.58f, 4, 6.8f, 14.5f, mats);
            MansionCandleMeshFactory.CreateCeilingChandelier(
                parent, "Chandelier_F2_QuartoFilha", new Vector3(-16.20f, 7.45f, -4.80f), 0.85f, 0.52f, 4, 6.8f, 14.0f, mats);
        }

        private static CandlestickInteractable[] BuildWallCandlesticks(
            Transform parent,
            CandlestickPuzzleManager manager,
            MansionCandleMeshFactory.CandleMaterials mats)
        {
            const float f1Y = 1.65f;
            const float f2Y = 5.50f;

            // --- 3 Interactive Mechanism Candlesticks (Fixed Sequence: 1 -> 2 -> 3) ---
            var mech1 = MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Puzzle_01_SalaDeJantar",
                new Vector3(-16.20f, f1Y, 3.09f), Vector3.back,
                isMechanism: true, sequenceOrder: 1, locationLabel: "Sala de Jantar",
                manager, 4.0f, 8.5f, mats);

            var mech2 = MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Puzzle_02_SalaDeEstar",
                new Vector3(16.00f, f1Y, 3.09f), Vector3.back,
                isMechanism: true, sequenceOrder: 2, locationLabel: "Sala de Estar",
                manager, 4.0f, 8.5f, mats);

            var mech3 = MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Puzzle_03_QuartoFilha",
                new Vector3(-9.96f, f2Y, -2.20f), Vector3.left,
                isMechanism: true, sequenceOrder: 3, locationLabel: "Quarto da Filha",
                manager, 4.0f, 8.5f, mats);

            // --- 7 Fixed Decorative Wall Candlesticks (Non-pullable, report fixed to wall) ---
            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_HallEntrada",
                new Vector3(4.29f, f1Y, -14.20f), Vector3.left,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Hall",
                manager, 3.8f, 8.5f, mats);

            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_CorredorF1",
                new Vector3(8.00f, f1Y, 6.69f), Vector3.back,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Corredor 1o Andar",
                manager, 4.4f, 10.5f, mats);

            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_Cozinha",
                new Vector3(-22.29f, f1Y, 8.00f), Vector3.right,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Cozinha",
                manager, 3.6f, 8.0f, mats);

            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_Biblioteca",
                new Vector3(5.69f, f1Y, 11.40f), Vector3.right,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Biblioteca",
                manager, 3.6f, 8.0f, mats);

            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_CorredorNorteF2",
                new Vector3(3.20f, f2Y, 6.69f), Vector3.back,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Corredor Norte 2o Andar",
                manager, 4.8f, 11.5f, mats);

            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_CorredorSulF2",
                new Vector3(-1.05f, f2Y, -15.69f), Vector3.forward,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Corredor Sul 2o Andar",
                manager, 4.6f, 11.0f, mats);

            MansionCandleMeshFactory.CreateWallCandlestick(
                parent, "Castical_Fixo_QuartoMaid",
                new Vector3(-9.50f, f2Y, 7.11f), Vector3.forward,
                isMechanism: false, sequenceOrder: 0, locationLabel: "Quarto da Empregada",
                manager, 3.6f, 8.0f, mats);

            return new[] { mech1, mech2, mech3 };
        }

        private static (GameObject sealCover, ClockPiecePickup clockPiece, KeyItemPickup maidKey) BuildHallReliquaryAndClue(Transform parent)
        {
            // Flush against Hall East wall (X = 4.29) at Z = -8.00, clear of Door_SalaDeEstar_Hall (-11.4) and Test_Dresser (-5.0)
            parent.position = new Vector3(3.92f, 0f, -8.00f);
            parent.rotation = Quaternion.Euler(0f, -90f, 0f); // Local +Z faces West into Hall

            // Pedestal plinth & recessed niche
            MansionDoorFactory.CreateLocalBox(parent, "Reliquary_Base",
                new Vector3(0f, 0.50f, 0f), new Vector3(0.95f, 1.00f, 0.62f), StoneDark);
            MansionDoorFactory.CreateLocalBox(parent, "Reliquary_TopTrim",
                new Vector3(0f, 1.03f, 0f), new Vector3(1.04f, 0.06f, 0.68f), StoneTrim);

            // Sealed compartment cover (hides the Clock Piece and Maid Key until solved)
            GameObject sealCover = MansionDoorFactory.CreateLocalBox(parent, "RewardSealCover",
                new Vector3(0f, 1.28f, 0f), new Vector3(0.76f, 0.44f, 0.46f), SealColor);
            MansionDoorFactory.CreateLocalBox(sealCover.transform, "Seal_Crest",
                new Vector3(0f, 0f, 0.52f), new Vector3(0.24f, 0.24f, 0.06f), BrassGold, removeCollider: true);

            // 3rd Clock Piece inside the compartment
            GameObject pieceObj = new GameObject("ClockPiece_Candlesticks");
            pieceObj.transform.SetParent(parent, false);
            pieceObj.transform.localPosition = new Vector3(-0.18f, 1.26f, 0f);

            BoxCollider pieceCol = pieceObj.AddComponent<BoxCollider>();
            pieceCol.size = new Vector3(0.32f, 0.36f, 0.32f);

            GameObject visual = new GameObject("ClockPiece_Visual");
            visual.transform.SetParent(pieceObj.transform, false);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Gear_Core", Vector3.zero, new Vector3(0.18f, 0.18f, 0.06f), BrassGold, removeCollider: true);
            GameObject toothA = MansionDoorFactory.CreateLocalBox(visual.transform, "Gear_CrossA", Vector3.zero, new Vector3(0.26f, 0.07f, 0.05f), BrassGold, removeCollider: true);
            toothA.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            MansionDoorFactory.CreateLocalBox(visual.transform, "Gear_CrossB", Vector3.zero, new Vector3(0.07f, 0.26f, 0.05f), BrassGold, removeCollider: true);

            var clockPickup = pieceObj.AddComponent<ClockPiecePickup>();
            clockPickup.Configure(CandlestickPuzzleManager.RewardClockPieceId, visual.transform);
            pieceObj.SetActive(false);

            // Maid Room Key inside the compartment alongside the Clock Piece
            GameObject keyObj = new GameObject("Key_QuartoMaid");
            keyObj.transform.SetParent(parent, false);
            keyObj.transform.localPosition = new Vector3(0.18f, 1.24f, 0f);
            BoxCollider keyCol = keyObj.AddComponent<BoxCollider>();
            keyCol.size = new Vector3(0.28f, 0.34f, 0.28f);

            GameObject keyVisual = new GameObject("Key_Visual");
            keyVisual.transform.SetParent(keyObj.transform, false);
            MansionDoorFactory.CreateLocalBox(keyVisual.transform, "Key_Bow", new Vector3(0f, 0.09f, 0f), new Vector3(0.09f, 0.09f, 0.025f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(keyVisual.transform, "Key_Shaft", new Vector3(0f, -0.02f, 0f), new Vector3(0.025f, 0.16f, 0.022f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(keyVisual.transform, "Key_Tooth1", new Vector3(0.03f, -0.06f, 0f), new Vector3(0.045f, 0.022f, 0.02f), BrassGold, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(keyVisual.transform, "Key_Tooth2", new Vector3(0.028f, -0.095f, 0f), new Vector3(0.04f, 0.022f, 0.02f), BrassGold, removeCollider: true);

            var maidKey = keyObj.AddComponent<KeyItemPickup>();
            maidKey.Configure(CandlestickPuzzleManager.RewardKeyId, "Chave do Quarto da Empregada", keyVisual.transform);
            keyObj.SetActive(false);

            // Inspectable clue note resting on the front-left corner of the pedestal top
            GameObject noteObj = MansionDoorFactory.CreateLocalBox(parent, "Nota_EnigmaCasticais",
                new Vector3(-0.34f, 1.075f, 0.16f), new Vector3(0.26f, 0.014f, 0.34f), PaperColor);
            noteObj.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);

            NoteInspectionUI noteUI = Object.FindAnyObjectByType<NoteInspectionUI>(FindObjectsInactive.Include);
            var note = noteObj.AddComponent<InspectableNote>();
            note.Configure(ClueNoteTitle, ClueNoteBody, noteUI);

            return (sealCover, clockPickup, maidKey);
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

        private static GameObject CreateGroup(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group;
        }
    }
}
