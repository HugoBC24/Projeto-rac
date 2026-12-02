using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.Audio
{
    public static class MansionAudioWiringBuilder
    {
        private const string SfxFolder = "Assets/Audios/SFX";

        [MenuItem("Tools/Wire Mansion SFX Audio Clips")]
        public static string WireAll()
        {
            AudioClip doorOpen = LoadClip("sfx_door_open.ogg");
            AudioClip doorClose = LoadClip("sfx_door_close.ogg");
            AudioClip doorLocked = LoadClip("sfx_door_locked.ogg");
            AudioClip drawerOpen = LoadClip("sfx_drawer_open.ogg");
            AudioClip drawerClose = LoadClip("sfx_drawer_close.ogg");
            AudioClip chestSlide = LoadClip("sfx_chest_slide.ogg");
            AudioClip chestOpen = LoadClip("sfx_chest_open.ogg");
            AudioClip paperNote = LoadClip("sfx_paper_note.ogg");
            AudioClip typewriterSave = LoadClip("sfx_typewriter_save.ogg");
            AudioClip candlePull = LoadClip("sfx_candlestick_pull.ogg");
            AudioClip candleStuck = LoadClip("sfx_candlestick_stuck.ogg");
            AudioClip puzzleStep = LoadClip("sfx_puzzle_step.ogg");
            AudioClip puzzleReset = LoadClip("sfx_puzzle_reset.ogg");
            AudioClip puzzleSolved = LoadClip("sfx_puzzle_solved.wav");
            AudioClip itemPickup = LoadClip("sfx_item_pickup.wav");
            AudioClip platesShatter = LoadClip("sfx_plates_shatter.ogg");
            AudioClip secretPassage = LoadClip("sfx_secret_passage_open.wav");
            AudioClip slingshotShoot = LoadClip("sfx_slingshot_shoot.wav");
            AudioClip shotgunShoot = LoadClip("sfx_shotgun_shoot.wav");
            AudioClip shotgunReload = LoadClip("sfx_shotgun_reload.wav");
            AudioClip shotgunEmpty = LoadClip("sfx_shotgun_empty.wav");
            AudioClip keyPickup = LoadClip("sfx_key_pickup.wav");
            AudioClip doorUnlock = LoadClip("sfx_door_unlock.wav");

            int wired = 0;

            foreach (var d in Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include))
            {
                SetClip(d, "openSound", doorOpen);
                SetClip(d, "closeSound", doorClose);
                SetClip(d, "lockedSound", doorLocked);
                SetClip(d, "unlockSound", doorUnlock);
                wired++;
            }

            foreach (var dr in Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
            {
                SetClip(dr, "openSound", drawerOpen);
                SetClip(dr, "closeSound", drawerClose);
                wired++;
            }

            foreach (var cab in Object.FindObjectsByType<CabinetController>(FindObjectsInactive.Include))
            {
                SetClip(cab, "openSound", drawerOpen);
                SetClip(cab, "closeSound", drawerClose);
                wired++;
            }

            foreach (var ch in Object.FindObjectsByType<ChestController>(FindObjectsInactive.Include))
            {
                SetClip(ch, "slideSound", chestSlide);
                SetClip(ch, "openSound", chestOpen);
                wired++;
            }

            foreach (var n in Object.FindObjectsByType<InspectableNote>(FindObjectsInactive.Include))
            {
                SetClip(n, "paperSound", paperNote);
                wired++;
            }

            foreach (var tw in Object.FindObjectsByType<TypewriterSaveStation>(FindObjectsInactive.Include))
            {
                SetClip(tw, "saveSound", typewriterSave);
                wired++;
            }

            foreach (var cs in Object.FindObjectsByType<CandlestickInteractable>(FindObjectsInactive.Include))
            {
                SetClip(cs, "pullSound", candlePull);
                SetClip(cs, "stuckSound", candleStuck);
                wired++;
            }

            foreach (var cpm in Object.FindObjectsByType<CandlestickPuzzleManager>(FindObjectsInactive.Include))
            {
                SetClip(cpm, "stepSuccessSound", puzzleStep);
                SetClip(cpm, "resetSound", puzzleReset);
                SetClip(cpm, "solvedSound", puzzleSolved);
                wired++;
            }

            foreach (var opm in Object.FindObjectsByType<OrderPuzzleManager>(FindObjectsInactive.Include))
            {
                SetClip(opm, "placeSound", puzzleStep);
                SetClip(opm, "solvedSound", puzzleSolved);
                wired++;
            }

            foreach (var gpm in Object.FindObjectsByType<GeometricPuzzleManager>(FindObjectsInactive.Include))
            {
                SetClip(gpm, "swapSound", puzzleStep);
                SetClip(gpm, "solvedSound", puzzleSolved);
                wired++;
            }

            foreach (var cp in Object.FindObjectsByType<ClockPiecePickup>(FindObjectsInactive.Include))
            {
                SetClip(cp, "pickupSound", itemPickup);
                wired++;
            }

            foreach (var mt in Object.FindObjectsByType<MaidRoomEncounterTrigger>(FindObjectsInactive.Include))
            {
                SetClip(mt, "platesShatterSound", platesShatter);
                wired++;
            }

            foreach (var sp in Object.FindObjectsByType<SecretPassageDoor>(FindObjectsInactive.Include))
            {
                SetClip(sp, "openSound", secretPassage);
                wired++;
            }

            foreach (var sl in Object.FindObjectsByType<SlingshotWeapon>(FindObjectsInactive.Include))
            {
                SetClip(sl, "shootSound", slingshotShoot);
                wired++;
            }

            foreach (var sg in Object.FindObjectsByType<ShotgunWeapon>(FindObjectsInactive.Include))
            {
                SetClip(sg, "fireSound", shotgunShoot);
                SetClip(sg, "reloadSound", shotgunReload);
                SetClip(sg, "emptySound", shotgunEmpty);
                wired++;
            }

            foreach (var sgp in Object.FindObjectsByType<ShotgunPickup>(FindObjectsInactive.Include))
            {
                SetClip(sgp, "pickupSound", itemPickup);
                wired++;
            }

            foreach (var pf in Object.FindObjectsByType<AmnesiaPushableFurniture>(FindObjectsInactive.Include))
            {
                SetClip(pf, "scrapeSound", chestSlide);
                wired++;
            }

            foreach (var kp in Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include))
            {
                SetClip(kp, "pickupSound", keyPickup);
                wired++;
            }

            foreach (var ah in Object.FindObjectsByType<AtticHatchLadder>(FindObjectsInactive.Include))
            {
                SetClip(ah, "lockedSound", doorLocked);
                SetClip(ah, "unlockSound", doorUnlock);
                SetClip(ah, "deploySound", secretPassage);
                SetClip(ah, "slamCloseSound", doorClose);
                wired++;
            }

            foreach (var ammo in Object.FindObjectsByType<SlingshotAmmoPickup>(FindObjectsInactive.Include))
            {
                SetClip(ammo, "pickupSound", puzzleStep);
                wired++;
            }

            foreach (var sp in Object.FindObjectsByType<SlingshotPickup>(FindObjectsInactive.Include))
            {
                SetClip(sp, "pickupSound", itemPickup);
                wired++;
            }

            foreach (var ac in Object.FindObjectsByType<AtticGrandClock>(FindObjectsInactive.Include))
            {
                SetClip(ac, "placeGearSound", puzzleStep);
                SetClip(ac, "completedSound", puzzleSolved);
                wired++;
            }

            var scene = EditorSceneManager.GetActiveScene();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string summary = $"MansionAudioWiringBuilder OK: wired {wired} components (puzzleSolved={puzzleSolved != null}, doorOpen={doorOpen != null}, platesShatter={platesShatter != null}, secretPassage={secretPassage != null}).";
            Debug.Log("[MansionAudioWiringBuilder] " + summary);
            return summary;
        }

        private static AudioClip LoadClip(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{fileName}");
        }

        private static void SetClip(Object target, string propertyName, AudioClip clip)
        {
            if (target == null || clip == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }
    }
}
