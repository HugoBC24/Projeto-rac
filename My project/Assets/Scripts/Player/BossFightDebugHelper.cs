using UnityEngine;
using ProjectRac.Enemy;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.UI;
using ProjectRac.Weapons;

namespace ProjectRac.Player
{
    /// <summary>
    /// Helper de Playtest no Inspector do Player para testar facilmente o Sótão, as fases e o final da Boss Fight.
    /// </summary>
    public class BossFightDebugHelper : MonoBehaviour
    {
        [Header("Ativar no Inspector do Player (Antes ou Durante Play Mode)")]
        [SerializeField] private bool giveThreeClockPieces = false;
        [SerializeField] private bool teleportToAtticClock = false;
        [SerializeField] private bool startBossFightNow = false;
        [SerializeField] private bool triggerTopDownPhaseNow = false;
        [SerializeField] private bool defeatBossNow = false;

        private bool _appliedPieces, _appliedTeleport, _appliedBossStart, _appliedTopDown, _appliedDefeat;

        private void Update()
        {
            if (giveThreeClockPieces && !_appliedPieces) { _appliedPieces = true; GrantClockPiecesAndGear(); }
            else if (!giveThreeClockPieces) _appliedPieces = false;

            if (teleportToAtticClock && !_appliedTeleport) { _appliedTeleport = true; GrantClockPiecesAndGear(); TeleportInFrontOfAtticClock(); }
            else if (!teleportToAtticClock) _appliedTeleport = false;

            if (startBossFightNow && !_appliedBossStart) { _appliedBossStart = true; GrantClockPiecesAndGear(); TeleportInFrontOfAtticClock(); InsertAllClockPieces(); }
            else if (!startBossFightNow) _appliedBossStart = false;

            if (triggerTopDownPhaseNow && !_appliedTopDown) { _appliedTopDown = true; TriggerTopDownDirectly(); }
            else if (!triggerTopDownPhaseNow) _appliedTopDown = false;

            if (defeatBossNow && !_appliedDefeat) { _appliedDefeat = true; DefeatBossDirectly(); }
            else if (!defeatBossNow) _appliedDefeat = false;
        }

        [ContextMenu("Dar 3 Pecas do Relogio + Chave do Sotao")]
        public void GrantClockPiecesAndGear()
        {
            var inv = GetComponent<PlayerKeyItemInventory>() ?? FindAnyObjectByType<PlayerKeyItemInventory>();
            if (inv == null) inv = gameObject.AddComponent<PlayerKeyItemInventory>();

            inv.AddClockPiece("clock_piece_candlesticks");
            inv.AddClockPiece("clock_piece_daughter_room");
            inv.AddClockPiece("clock_piece_library");
            inv.AddKeyItem(AtticHatchLadder.AtticKeyId);

            var weaponInv = GetComponent<PlayerWeaponInventory>() ?? FindAnyObjectByType<PlayerWeaponInventory>();
            weaponInv?.UnlockShotgun(30);

            FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage("[DEBUG] 3 Pecas do Relogio + Chave do Sotao + Escopeta concedidas!", 3.5f);
        }

        [ContextMenu("Teleportar para o Relogio do Sotao")]
        public void TeleportInFrontOfAtticClock()
        {
            var vn = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = new Vector3(-1.0f, 7.80f, -3.50f);
            transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
        }

        [ContextMenu("Iniciar Boss Fight Agora")]
        public void InsertAllClockPieces()
        {
            var clock = FindAnyObjectByType<AtticGrandClock>(FindObjectsInactive.Include);
            if (clock == null) return;
            for (int i = 0; i < AtticGrandClock.RequiredPieces && !clock.IsCompleted; i++)
                clock.Interact();
        }

        [ContextMenu("Testar Fase Vista de Cima Agora")]
        public void TriggerTopDownDirectly()
        {
            var vn = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

            var phase = FindAnyObjectByType<BossTopDownPhaseController>(FindObjectsInactive.Include);
            var boss = FindAnyObjectByType<EnemyRangedAI>(FindObjectsInactive.Include);
            if (boss != null && !boss.gameObject.activeInHierarchy) boss.gameObject.SetActive(true);
            TeleportInFrontOfAtticClock();
            phase?.TriggerTopDownPhase(1);
        }

        [ContextMenu("Derrotar Boss Agora (Testar Final)")]
        public void DefeatBossDirectly()
        {
            var vn = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

            var boss = FindAnyObjectByType<EnemyRangedAI>(FindObjectsInactive.Include);
            if (boss != null)
            {
                if (!boss.gameObject.activeInHierarchy) boss.gameObject.SetActive(true);
                var hp = boss.GetComponent<EnemyHealth>();
                if (hp != null && !hp.IsDead)
                {
                    hp.SetInvulnerable(false);
                    hp.TakeDamage(hp.MaxHealth + 50f, boss.transform.position, Vector3.back);
                }
            }
        }
    }
}
