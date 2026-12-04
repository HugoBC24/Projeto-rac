using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ProjectRac.Enemy;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Player;
using ProjectRac.Puzzle;
using ProjectRac.UI;
using ProjectRac.Weapons;

namespace ProjectRac.Save
{
    public static class GameSaveManager
    {
        public const int CurrentSaveVersion = 1;
        public static bool LoadOnNextGameScene { get; set; }

        private static readonly HashSet<string> RuntimeCollectedPickups = new HashSet<string>();
        private static readonly HashSet<string> RuntimeDefeatedEnemies = new HashSet<string>();

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "savegame.json");
        private static string BackupFilePath => SaveFilePath + ".bak";
        private static string TempFilePath => SaveFilePath + ".tmp";

        public static void ResetSessionTracking()
        {
            RuntimeCollectedPickups.Clear();
            RuntimeDefeatedEnemies.Clear();
        }

        public static void RecordCollectedPickup(Transform pickupTransform)
        {
            string path = GetHierarchyPath(pickupTransform);
            if (!string.IsNullOrEmpty(path)) RuntimeCollectedPickups.Add(path);
        }

        public static void RecordDefeatedEnemy(Transform enemyTransform)
        {
            string path = GetHierarchyPath(enemyTransform);
            if (!string.IsNullOrEmpty(path)) RuntimeDefeatedEnemies.Add(path);
        }

        public static bool HasSaveFile()
        {
            return File.Exists(SaveFilePath) || File.Exists(BackupFilePath);
        }

        public static void DeleteSaveFiles()
        {
            LoadOnNextGameScene = false;
            ResetSessionTracking();

            string[] paths = { SaveFilePath, BackupFilePath, TempFilePath };
            foreach (string path in paths)
            {
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameSaveManager] Falha ao remover arquivo de save {path}: {ex.Message}");
                }
            }

            Debug.Log("[GameSaveManager] Arquivos de save anteriores removidos para Novo Jogo.");
        }

        public static bool IsSavingBlocked()
        {
            var escapeDirector = UnityEngine.Object.FindAnyObjectByType<BossDefeatEscapeDirector>(FindObjectsInactive.Include);
            if (escapeDirector != null && escapeDirector.EscapeActive) return true;

            var keyInv = UnityEngine.Object.FindAnyObjectByType<PlayerKeyItemInventory>(FindObjectsInactive.Include);
            if (keyInv != null && keyInv.HasItem(BossDefeatEscapeDirector.GoldenEntranceKeyId)) return true;

            return false;
        }

        public static bool SaveCurrentGame()
        {
            if (IsSavingBlocked())
            {
                Debug.Log("[GameSaveManager] Salvamento bloqueado: fuga final após a chave da Boss já está ativa.");
                return false;
            }

            try
            {
                GameSaveData data = CaptureCurrentState();
                string json = JsonUtility.ToJson(data, true);

                // Atomic write: write to .tmp, keep previous save as .bak, rename .tmp -> savegame.json
                File.WriteAllText(TempFilePath, json);
                if (File.Exists(SaveFilePath))
                {
                    File.Copy(SaveFilePath, BackupFilePath, true);
                    File.Delete(SaveFilePath);
                }
                File.Move(TempFilePath, SaveFilePath);

                Debug.Log($"[GameSaveManager] Jogo salvo com sucesso em: {SaveFilePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameSaveManager] Erro ao salvar jogo: {ex.Message}");
                return false;
            }
        }

        public static GameSaveData ReadSaveFile()
        {
            string[] candidates = { SaveFilePath, BackupFilePath };
            foreach (string path in candidates)
            {
                if (!File.Exists(path)) continue;
                try
                {
                    string json = File.ReadAllText(path);
                    var data = JsonUtility.FromJson<GameSaveData>(json);
                    if (data != null && data.version > 0 && data.version <= CurrentSaveVersion)
                    {
                        return data;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameSaveManager] Falha ao ler {path}: {ex.Message}");
                }
            }
            return null;
        }

        public static bool TryLoadIntoCurrentScene()
        {
            GameSaveData data = ReadSaveFile();
            if (data == null)
            {
                Debug.LogWarning("[GameSaveManager] Nenhum save valido encontrado para carregar.");
                return false;
            }

            ApplyState(data);
            Debug.Log($"[GameSaveManager] Save carregado (salvo em {data.savedAtUtc}).");
            return true;
        }

        private static GameSaveData CaptureCurrentState()
        {
            var data = new GameSaveData
            {
                version = CurrentSaveVersion,
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                introDialogueCompleted = true
            };

            // 1. Player transform & health
            GameObject player = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            if (player != null)
            {
                data.playerPosition = player.transform.position;
                data.playerYaw = player.transform.eulerAngles.y;

                var health = player.GetComponent<PlayerHealth>();
                if (health != null) data.playerHealth = health.CurrentHealth;
            }

            // 2. Weapons & ammo
            var weaponInv = UnityEngine.Object.FindAnyObjectByType<PlayerWeaponInventory>();
            if (weaponInv != null)
            {
                data.hasSlingshot = weaponInv.HasSlingshot;
                data.hasShotgun = weaponInv.HasShotgun;
                data.activeWeaponSlot = weaponInv.ActiveSlot;
            }

            var slingshot = UnityEngine.Object.FindAnyObjectByType<SlingshotWeapon>(FindObjectsInactive.Include);
            if (slingshot != null) data.slingshotAmmo = slingshot.CurrentAmmo;

            var shotgun = UnityEngine.Object.FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);
            if (shotgun != null)
            {
                data.shotgunCurrentAmmo = shotgun.CurrentAmmo;
                data.shotgunReserveAmmo = shotgun.ReserveAmmo;
            }

            // 3. Key items & clock pieces
            var keyInv = UnityEngine.Object.FindAnyObjectByType<PlayerKeyItemInventory>();
            if (keyInv != null)
            {
                data.clockPieceCount = keyInv.ClockPieceCount;
                data.collectedKeyItemIds = new List<string>(keyInv.CollectedItemIds);
            }

            // 4. Puzzles
            var libPuzzle = UnityEngine.Object.FindAnyObjectByType<GeometricPuzzleManager>(FindObjectsInactive.Include);
            if (libPuzzle != null) data.libraryPuzzleSolved = libPuzzle.IsSolved;

            var daughterPuzzle = UnityEngine.Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
            if (daughterPuzzle != null) data.daughterPuzzleSolved = daughterPuzzle.IsSolved;

            var candlestickPuzzle = UnityEngine.Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
            if (candlestickPuzzle != null) data.candlestickPuzzleSolved = candlestickPuzzle.IsSolved;

            // 5. Parents Chest & Attic Hatch
            var chest = UnityEngine.Object.FindAnyObjectByType<ChestController>(FindObjectsInactive.Include);
            if (chest != null)
            {
                data.parentsChestPulledOut = chest.IsPulledOut;
                data.parentsChestOpen = chest.IsOpen;
            }

            var atticHatch = UnityEngine.Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
            if (atticHatch != null)
            {
                data.atticHatchUnlocked = !atticHatch.IsLocked;
                data.atticLadderDeployed = atticHatch.IsDeployed;
            }

            var atticClock = UnityEngine.Object.FindAnyObjectByType<AtticGrandClock>(FindObjectsInactive.Include);
            if (atticClock != null)
            {
                data.atticClockPlacedPieces = atticClock.PlacedPieces;
            }

            var armchair = UnityEngine.Object.FindAnyObjectByType<AmnesiaPushableFurniture>(FindObjectsInactive.Include);
            if (armchair != null)
            {
                data.hasArmchairPosition = true;
                data.armchairPosition = armchair.transform.position;
            }

            // 6. Collected pickups (both runtime-destroyed and inactive pickups in scene)
            foreach (string path in RuntimeCollectedPickups)
            {
                if (!data.collectedPickupNames.Contains(path)) data.collectedPickupNames.Add(path);
            }
            CollectInactivePaths<SlingshotPickup>(data.collectedPickupNames);
            CollectInactivePaths<ShotgunPickup>(data.collectedPickupNames);
            CollectInactivePaths<SlingshotAmmoPickup>(data.collectedPickupNames);
            CollectInactivePaths<HealthItemPickup>(data.collectedPickupNames);
            // Clock pieces & keys can start inactive inside unsolved puzzle compartments,
            // so only mark them collected when explicitly picked up or present in collectedKeyItemIds.
            foreach (var cp in UnityEngine.Object.FindObjectsByType<ClockPiecePickup>(FindObjectsInactive.Include))
            {
                if (cp != null && (cp.IsCollected || data.collectedKeyItemIds.Contains(cp.PieceId)))
                {
                    string path = GetHierarchyPath(cp.transform);
                    if (!data.collectedPickupNames.Contains(path)) data.collectedPickupNames.Add(path);
                }
            }
            foreach (var kp in UnityEngine.Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include))
            {
                if (kp != null && (kp.IsCollected || data.collectedKeyItemIds.Contains(kp.KeyId)))
                {
                    string path = GetHierarchyPath(kp.transform);
                    if (!data.collectedPickupNames.Contains(path)) data.collectedPickupNames.Add(path);
                }
            }

            // 7. Open & unlocked doors, drawers, and cabinets (by full hierarchy path)
            foreach (var door in UnityEngine.Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include))
            {
                if (door == null) continue;
                string path = GetHierarchyPath(door.transform);
                if (door.IsOpen) data.openDoorNames.Add(path);
                if (!door.IsLocked && !string.IsNullOrEmpty(door.RequiredKeyId))
                {
                    data.unlockedDoorPaths.Add(path);
                }
            }

            foreach (var drawer in UnityEngine.Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
            {
                if (drawer != null && drawer.IsOpen)
                {
                    data.openDrawerPaths.Add(GetHierarchyPath(drawer.transform));
                }
            }

            foreach (var cabinet in UnityEngine.Object.FindObjectsByType<CabinetController>(FindObjectsInactive.Include))
            {
                if (cabinet == null) continue;
                string path = GetHierarchyPath(cabinet.transform);
                if (cabinet.IsViewerLeftOpen) data.openCabinetLeftPaths.Add(path);
                if (cabinet.IsViewerRightOpen) data.openCabinetRightPaths.Add(path);
            }

            // 8. Defeated enemies (both runtime-destroyed and inactive/dead enemies in scene)
            foreach (string path in RuntimeDefeatedEnemies)
            {
                if (!data.defeatedEnemyNames.Contains(path)) data.defeatedEnemyNames.Add(path);
            }
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include))
            {
                if (enemy != null && (!enemy.gameObject.activeInHierarchy || enemy.IsDead))
                {
                    string path = GetHierarchyPath(enemy.transform);
                    if (!data.defeatedEnemyNames.Contains(path)) data.defeatedEnemyNames.Add(path);
                }
            }

            // 9. Triggered narrative VN encounters (read HasTriggered flag directly!)
            foreach (var tr in UnityEngine.Object.FindObjectsByType<DiningRoomEncounterTrigger>(FindObjectsInactive.Include))
            {
                if (tr != null && (tr.HasTriggered || !tr.gameObject.activeInHierarchy))
                {
                    data.triggeredEventNames.Add(GetHierarchyPath(tr.transform));
                }
            }

            foreach (var tr in UnityEngine.Object.FindObjectsByType<FireplaceNoteAmbushTrigger>(FindObjectsInactive.Include))
            {
                if (tr != null && (tr.HasTriggered || !tr.gameObject.activeInHierarchy))
                {
                    data.triggeredEventNames.Add(GetHierarchyPath(tr.transform));
                }
            }

            foreach (var tr in UnityEngine.Object.FindObjectsByType<MaidRoomEncounterTrigger>(FindObjectsInactive.Include))
            {
                if (tr != null && (tr.HasTriggered || !tr.gameObject.activeInHierarchy))
                {
                    data.triggeredEventNames.Add(GetHierarchyPath(tr.transform));
                }
            }

            foreach (var tr in UnityEngine.Object.FindObjectsByType<SecondFloorArrivalTrigger>(FindObjectsInactive.Include))
            {
                if (tr != null && (tr.HasTriggered || !tr.gameObject.activeInHierarchy))
                {
                    data.triggeredEventNames.Add(GetHierarchyPath(tr.transform));
                }
            }

            foreach (var tr in UnityEngine.Object.FindObjectsByType<SecondFloorArrivalTrigger>(FindObjectsInactive.Include))
            {
                if (tr != null && (tr.HasTriggered || !tr.gameObject.activeInHierarchy))
                {
                    data.triggeredEventNames.Add(GetHierarchyPath(tr.transform));
                }
            }

            return data;
        }

        private static void ApplyState(GameSaveData data)
        {
            // 1. Skip intro dialogue on Continue
            if (data.introDialogueCompleted)
            {
                var vn = UnityEngine.Object.FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
                if (vn != null && VisualNovelDialogueUI.IsActive)
                {
                    vn.SkipDialogue();
                }
            }

            // 2. Player position, rotation & health
            GameObject player = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = data.playerPosition;
                player.transform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
                if (cc != null) cc.enabled = true;

                var health = player.GetComponent<PlayerHealth>();
                if (health != null) health.SetCurrentHealth(data.playerHealth);
            }

            // 3. Weapons & ammo
            var slingshot = UnityEngine.Object.FindAnyObjectByType<SlingshotWeapon>(FindObjectsInactive.Include);
            if (slingshot != null) slingshot.SetAmmo(data.slingshotAmmo);

            var shotgun = UnityEngine.Object.FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);
            if (shotgun != null) shotgun.SetAmmoState(data.shotgunCurrentAmmo, data.shotgunReserveAmmo);

            var weaponInv = UnityEngine.Object.FindAnyObjectByType<PlayerWeaponInventory>();
            if (weaponInv != null)
            {
                weaponInv.RestoreLoadout(data.hasSlingshot, data.hasShotgun, data.activeWeaponSlot);
            }

            // 4. Clock pieces & key items
            var keyInv = UnityEngine.Object.FindAnyObjectByType<PlayerKeyItemInventory>();
            if (keyInv == null && player != null) keyInv = player.AddComponent<PlayerKeyItemInventory>();
            if (keyInv != null) keyInv.RestoreState(data.clockPieceCount, data.collectedKeyItemIds);

            // 5. Puzzles
            var libPuzzle = UnityEngine.Object.FindAnyObjectByType<GeometricPuzzleManager>(FindObjectsInactive.Include);
            if (libPuzzle != null && data.libraryPuzzleSolved)
            {
                bool libPieceCollected = data.collectedKeyItemIds.Contains("clock_piece_library");
                libPuzzle.RestoreSolvedState(libPieceCollected);
            }

            var daughterPuzzle = UnityEngine.Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
            if (daughterPuzzle != null && data.daughterPuzzleSolved)
            {
                bool daughterPieceCollected = data.collectedKeyItemIds.Contains(OrderPuzzleManager.RewardClockPieceId);
                bool parentsKeyCollected = data.collectedKeyItemIds.Contains(OrderPuzzleManager.RewardKeyId);
                daughterPuzzle.RestoreSolvedState(daughterPieceCollected, parentsKeyCollected);
            }

            var candlestickPuzzle = UnityEngine.Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
            if (candlestickPuzzle != null && data.candlestickPuzzleSolved)
            {
                bool candlestickPieceCollected = data.collectedKeyItemIds.Contains(CandlestickPuzzleManager.RewardClockPieceId);
                bool maidKeyCollected = data.collectedKeyItemIds.Contains(CandlestickPuzzleManager.RewardKeyId);
                candlestickPuzzle.RestoreSolvedState(candlestickPieceCollected, maidKeyCollected);
            }

            // 6. Parents Chest & Attic Hatch
            var chest = UnityEngine.Object.FindAnyObjectByType<ChestController>(FindObjectsInactive.Include);
            if (chest != null)
            {
                chest.RestoreState(data.parentsChestPulledOut, data.parentsChestOpen);
            }

            var atticHatch = UnityEngine.Object.FindAnyObjectByType<AtticHatchLadder>(FindObjectsInactive.Include);
            if (atticHatch != null)
            {
                atticHatch.RestoreState(data.atticHatchUnlocked, data.atticLadderDeployed);
            }

            var atticClock = UnityEngine.Object.FindAnyObjectByType<AtticGrandClock>(FindObjectsInactive.Include);
            if (atticClock != null)
            {
                atticClock.RestoreState(data.atticClockPlacedPieces);
            }

            if (data.hasArmchairPosition)
            {
                var armchair = UnityEngine.Object.FindAnyObjectByType<AmnesiaPushableFurniture>(FindObjectsInactive.Include);
                if (armchair != null) armchair.transform.position = data.armchairPosition;
            }

            // Seed session registries from loaded save so subsequent saves preserve full history
            RuntimeCollectedPickups.Clear();
            if (data.collectedPickupNames != null)
            {
                foreach (string p in data.collectedPickupNames) RuntimeCollectedPickups.Add(p);
            }
            RuntimeDefeatedEnemies.Clear();
            if (data.defeatedEnemyNames != null)
            {
                foreach (string e in data.defeatedEnemyNames) RuntimeDefeatedEnemies.Add(e);
            }

            // 7. Disable already-collected pickups (by full hierarchy path + inventory ownership safeguards)
            if (data.collectedPickupNames != null && data.collectedPickupNames.Count > 0)
            {
                var set = new HashSet<string>(data.collectedPickupNames);
                DisableMatchingPaths<SlingshotPickup>(set);
                DisableMatchingPaths<ShotgunPickup>(set);
                DisableMatchingPaths<SlingshotAmmoPickup>(set);
                DisableMatchingPaths<HealthItemPickup>(set);
                DisableMatchingPaths<ClockPiecePickup>(set);
                DisableMatchingPaths<KeyItemPickup>(set);
            }
            if (data.collectedKeyItemIds != null && data.collectedKeyItemIds.Count > 0)
            {
                var keySet = new HashSet<string>(data.collectedKeyItemIds);
                foreach (var cp in UnityEngine.Object.FindObjectsByType<ClockPiecePickup>(FindObjectsInactive.Include))
                {
                    if (cp != null && !string.IsNullOrEmpty(cp.PieceId) && keySet.Contains(cp.PieceId))
                    {
                        DisablePickupAndClearDrawer(cp);
                    }
                }
                foreach (var kp in UnityEngine.Object.FindObjectsByType<KeyItemPickup>(FindObjectsInactive.Include))
                {
                    if (kp != null && !string.IsNullOrEmpty(kp.KeyId) && keySet.Contains(kp.KeyId))
                    {
                        DisablePickupAndClearDrawer(kp);
                    }
                }
            }
            if (data.hasSlingshot)
            {
                foreach (var sp in UnityEngine.Object.FindObjectsByType<SlingshotPickup>(FindObjectsInactive.Include))
                {
                    if (sp != null) DisablePickupAndClearDrawer(sp);
                }
            }
            if (data.hasShotgun)
            {
                foreach (var sgp in UnityEngine.Object.FindObjectsByType<ShotgunPickup>(FindObjectsInactive.Include))
                {
                    if (sgp != null) DisablePickupAndClearDrawer(sgp);
                }
            }

            // 8. Restore unlocked & open doors (strictly by full hierarchy path)
            var unlockedSet = data.unlockedDoorPaths != null ? new HashSet<string>(data.unlockedDoorPaths) : new HashSet<string>();
            var openDoorSet = data.openDoorNames != null ? new HashSet<string>(data.openDoorNames) : new HashSet<string>();
            foreach (var door in UnityEngine.Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include))
            {
                if (door == null) continue;
                string path = GetHierarchyPath(door.transform);
                if (unlockedSet.Contains(path))
                {
                    door.SetUnlocked(true);
                }
                if (openDoorSet.Contains(path) && !door.IsLocked && !door.IsOpen)
                {
                    door.Open();
                }
            }

            // 8b. Restore open drawers & cabinets
            if (data.openDrawerPaths != null && data.openDrawerPaths.Count > 0)
            {
                var drawerSet = new HashSet<string>(data.openDrawerPaths);
                foreach (var drawer in UnityEngine.Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
                {
                    if (drawer != null && drawerSet.Contains(GetHierarchyPath(drawer.transform)))
                    {
                        drawer.RestoreState(true);
                    }
                }
            }

            var cabLeftSet = data.openCabinetLeftPaths != null ? new HashSet<string>(data.openCabinetLeftPaths) : new HashSet<string>();
            var cabRightSet = data.openCabinetRightPaths != null ? new HashSet<string>(data.openCabinetRightPaths) : new HashSet<string>();
            if (cabLeftSet.Count > 0 || cabRightSet.Count > 0)
            {
                foreach (var cabinet in UnityEngine.Object.FindObjectsByType<CabinetController>(FindObjectsInactive.Include))
                {
                    if (cabinet == null) continue;
                    string path = GetHierarchyPath(cabinet.transform);
                    bool lOpen = cabLeftSet.Contains(path);
                    bool rOpen = cabRightSet.Contains(path);
                    if (lOpen || rOpen)
                    {
                        cabinet.RestoreState(lOpen, rOpen);
                    }
                }
            }

            // 9. Disable defeated enemies (by full hierarchy path)
            var enemySet = data.defeatedEnemyNames != null ? new HashSet<string>(data.defeatedEnemyNames) : new HashSet<string>();
            if (enemySet.Count > 0)
            {
                foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include))
                {
                    if (enemy != null && enemySet.Contains(GetHierarchyPath(enemy.transform)))
                    {
                        enemy.gameObject.SetActive(false);
                    }
                }
            }

            // 10. Mark already-triggered VN encounter events so they never replay on Continue,
            // and resume Mordomo chase if he was encountered but not yet defeated.
            if (data.triggeredEventNames != null && data.triggeredEventNames.Count > 0)
            {
                var evtSet = new HashSet<string>(data.triggeredEventNames);
                foreach (var tr in UnityEngine.Object.FindObjectsByType<DiningRoomEncounterTrigger>(FindObjectsInactive.Include))
                {
                    if (tr == null || !evtSet.Contains(GetHierarchyPath(tr.transform))) continue;
                    tr.MarkAlreadyTriggered();
                    if (tr.MordomoEnemy != null && tr.MordomoEnemy.gameObject.activeInHierarchy && player != null)
                    {
                        tr.MordomoEnemy.StartRelentlessChase(player.transform);
                    }
                }
                foreach (var tr in UnityEngine.Object.FindObjectsByType<FireplaceNoteAmbushTrigger>(FindObjectsInactive.Include))
                {
                    if (tr != null && evtSet.Contains(GetHierarchyPath(tr.transform))) tr.MarkAlreadyTriggered();
                }
                foreach (var tr in UnityEngine.Object.FindObjectsByType<MaidRoomEncounterTrigger>(FindObjectsInactive.Include))
                {
                    if (tr != null && evtSet.Contains(GetHierarchyPath(tr.transform))) tr.MarkAlreadyTriggered();
                }
                foreach (var tr in UnityEngine.Object.FindObjectsByType<SecondFloorArrivalTrigger>(FindObjectsInactive.Include))
                {
                    if (tr != null && evtSet.Contains(GetHierarchyPath(tr.transform))) tr.MarkAlreadyTriggered();
                }
                foreach (var tr in UnityEngine.Object.FindObjectsByType<SecondFloorArrivalTrigger>(FindObjectsInactive.Include))
                {
                    if (tr != null && evtSet.Contains(GetHierarchyPath(tr.transform))) tr.MarkAlreadyTriggered();
                }
            }

            foreach (var station in UnityEngine.Object.FindObjectsByType<TypewriterSaveStation>(FindObjectsInactive.Include))
            {
                if (station != null) station.MarkFirstReadCompleted();
            }

            FindAnyObjectByTypeSafe<CrosshairHUD>()?.ShowTemporaryMessage("Jogo carregado!", 2.5f);
        }

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return "";
            return t.parent == null ? t.name : GetHierarchyPath(t.parent) + "/" + t.name;
        }

        private static void CollectInactivePaths<T>(List<string> targetList) where T : Component
        {
            foreach (var comp in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include))
            {
                if (comp == null || comp.gameObject.activeInHierarchy) continue;
                string path = GetHierarchyPath(comp.transform);
                if (!targetList.Contains(path)) targetList.Add(path);
            }
        }

        private static void DisableMatchingPaths<T>(HashSet<string> paths) where T : Component
        {
            foreach (var comp in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include))
            {
                if (comp != null && paths.Contains(GetHierarchyPath(comp.transform)))
                {
                    DisablePickupAndClearDrawer(comp);
                }
            }
        }

        private static void DisablePickupAndClearDrawer(Component comp)
        {
            var drawer = comp.GetComponentInParent<DrawerController>();
            if (drawer != null) drawer.ClearContainedInteractable();
            comp.gameObject.SetActive(false);
        }

        private static T FindAnyObjectByTypeSafe<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindAnyObjectByType<T>();
        }
    }
}
