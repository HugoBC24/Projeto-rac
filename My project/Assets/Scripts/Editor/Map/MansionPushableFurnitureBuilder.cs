using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Interaction;
using ProjectRac.UI;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.Map
{
    public static class MansionPushableFurnitureBuilder
    {
        public const string ArmchairName = "Poltrona_Empurravel_SalaDeEstar";

        private static readonly Color WoodFrame = new Color(0.22f, 0.13f, 0.08f, 1f);
        private static readonly Color VelvetBurgundy = new Color(0.36f, 0.10f, 0.12f, 1f);
        private static readonly Color VelvetDark = new Color(0.26f, 0.07f, 0.09f, 1f);
        private static readonly Color BrassStud = new Color(0.78f, 0.62f, 0.24f, 1f);

        private const string ShotgunDialogueText =
            "Uma escopeta... Eles mantinham isso escondido esse tempo todo. E essa chave... \u00e9 do s\u00f3t\u00e3o.";

        [MenuItem("Tools/Build Pushable Living Room Armchair")]
        public static GameObject BuildAll()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();

            GameObject armchair = BuildLivingRoomArmchair();
            ConfigureShotgunPickupDialogue();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MansionPushableFurnitureBuilder] Poltrona empurravel (estilo Amnesia / RMB) e dialogo da Escopeta configurados.");
            return armchair;
        }

        private static GameObject BuildLivingRoomArmchair()
        {
            GameObject existing = GameObject.Find(ArmchairName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(ArmchairName);
            // Open center of Sala de Estar, facing East toward the fireplace (X = 21.45, Z = -6.30)
            root.transform.position = new Vector3(11.80f, 0f, -6.30f);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Undo.RegisterCreatedObjectUndo(root, "Create Pushable Armchair");

            // Single clean BoxCollider on root for smooth Rigidbody sliding & raycast targeting
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.56f, 0f);
            col.size = new Vector3(1.12f, 1.12f, 1.02f);

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 18f;
            rb.linearDamping = 10f;
            rb.angularDamping = 10f;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezePositionY
                           | RigidbodyConstraints.FreezeRotationX
                           | RigidbodyConstraints.FreezeRotationY
                           | RigidbodyConstraints.FreezeRotationZ;

            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = col.center;
            obstacle.size = col.size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;

            // Victorian armchair geometry (all child colliders removed)
            MansionDoorFactory.CreateLocalBox(root.transform, "Leg_FL", new Vector3(-0.46f, 0.11f, 0.40f), new Vector3(0.09f, 0.22f, 0.09f), WoodFrame, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Leg_FR", new Vector3(0.46f, 0.11f, 0.40f), new Vector3(0.09f, 0.22f, 0.09f), WoodFrame, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Leg_BL", new Vector3(-0.46f, 0.11f, -0.40f), new Vector3(0.09f, 0.22f, 0.09f), WoodFrame, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Leg_BR", new Vector3(0.46f, 0.11f, -0.40f), new Vector3(0.09f, 0.22f, 0.09f), WoodFrame, removeCollider: true);

            MansionDoorFactory.CreateLocalBox(root.transform, "Seat_Base", new Vector3(0f, 0.30f, 0f), new Vector3(1.04f, 0.16f, 0.94f), WoodFrame, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Seat_Cushion", new Vector3(0f, 0.45f, 0.04f), new Vector3(0.84f, 0.16f, 0.80f), VelvetBurgundy, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Backrest", new Vector3(0f, 0.80f, -0.38f), new Vector3(1.04f, 0.72f, 0.20f), VelvetDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Backrest_Trim", new Vector3(0f, 1.15f, -0.38f), new Vector3(1.06f, 0.07f, 0.22f), WoodFrame, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Armrest_L", new Vector3(-0.48f, 0.56f, 0.02f), new Vector3(0.16f, 0.36f, 0.88f), VelvetDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Armrest_R", new Vector3(0.48f, 0.56f, 0.02f), new Vector3(0.16f, 0.36f, 0.88f), VelvetDark, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Stud_L", new Vector3(-0.48f, 0.62f, 0.47f), new Vector3(0.06f, 0.06f, 0.03f), BrassStud, removeCollider: true);
            MansionDoorFactory.CreateLocalBox(root.transform, "Stud_R", new Vector3(0.48f, 0.62f, 0.47f), new Vector3(0.06f, 0.06f, 0.03f), BrassStud, removeCollider: true);

            var pushable = root.AddComponent<AmnesiaPushableFurniture>();
            EditorUtility.SetDirty(pushable);
            return root;
        }

        private static void ConfigureShotgunPickupDialogue()
        {
            var shotgunPickup = Object.FindAnyObjectByType<ShotgunPickup>(FindObjectsInactive.Include);
            if (shotgunPickup == null) return;

            var vnUI = Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            var elitaSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/VN/spriteProtagonistaDesconfiada.png")
                           ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/VN/spriteProtagonistaNormal.png");
            var elitaVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/VozProta.mp3");

            var dialogues = new List<VisualNovelDialogueLine>
            {
                new VisualNovelDialogueLine
                {
                    speakerName = "Elita",
                    speakerNameColor = new Color(0.95f, 0.88f, 0.72f, 1f),
                    text = ShotgunDialogueText,
                    characterSprite = elitaSprite,
                    voiceClip = elitaVoice,
                    slot = CharacterSlot.Left,
                    keepOtherCharacters = false
                }
            };

            shotgunPickup.ConfigureDialogue(vnUI, dialogues);
            EditorUtility.SetDirty(shotgunPickup);
        }
    }
}
