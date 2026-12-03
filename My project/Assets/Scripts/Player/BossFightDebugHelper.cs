using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Puzzle;
using ProjectRac.UI;
using ProjectRac.Weapons;

namespace ProjectRac.Player
{
    /// <summary>
    /// Helper de Playtest no Inspector do Player para testar facilmente o Sótão e a Boss Fight.
    /// Marque qualquer opção antes ou durante o Play Mode no Inspector do Player.
    /// </summary>
    public class BossFightDebugHelper : MonoBehaviour
    {
        [Header("Ativar no Inspector do Player (Antes ou Durante Play Mode)")]
        [Tooltip("Concede as 3 Peças do Relógio, a Chave do Sótão e a Escopeta com munição.")]
        [SerializeField] private bool giveThreeClockPieces = false;

        [Tooltip("Teleporta o Player direto para o Sótão em frente ao Relógio (também concede as 3 peças).")]
        [SerializeField] private bool teleportToAtticClock = false;

        [Tooltip("Concede as 3 peças, teleporta para o Sótão e encaixa automaticamente as 3 peças para iniciar a Boss Fight.")]
        [SerializeField] private bool startBossFightNow = false;

        [Tooltip("Dispara direto a Fase Touhou (70% de vida da Boss, câmera subindo fluida + modelo da protagonista).")]
        [SerializeField] private bool triggerTouhouPhaseNow = false;

        private bool _appliedPieces;
        private bool _appliedTeleport;
        private bool _appliedBossStart;
        private bool _appliedTouhou;

        private void Update()
        {
            if (giveThreeClockPieces && !_appliedPieces)
            {
                _appliedPieces = true;
                GrantClockPiecesAndGear();
            }
            else if (!giveThreeClockPieces)
            {
                _appliedPieces = false;
            }

            if (teleportToAtticClock && !_appliedTeleport)
            {
                _appliedTeleport = true;
                GrantClockPiecesAndGear();
                TeleportInFrontOfAtticClock();
            }
            else if (!teleportToAtticClock)
            {
                _appliedTeleport = false;
            }

            if (startBossFightNow && !_appliedBossStart)
            {
                _appliedBossStart = true;
                GrantClockPiecesAndGear();
                TeleportInFrontOfAtticClock();
                InsertAllClockPieces();
            }
            else if (!startBossFightNow)
            {
                _appliedBossStart = false;
            }

            if (triggerTouhouPhaseNow && !_appliedTouhou)
            {
                _appliedTouhou = true;
                TriggerTouhouDirectly();
            }
            else if (!triggerTouhouPhaseNow)
            {
                _appliedTouhou = false;
            }
        }

        [ContextMenu("Testar Fase Touhou Agora")]
        public void TriggerTouhouDirectly()
        {
            var vn = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            if (vn != null && VisualNovelDialogueUI.IsActive) vn.SkipDialogue();

            var touhou = FindAnyObjectByType<BossTouhouPhaseController>(FindObjectsInactive.Include);
            var boss = FindAnyObjectByType<ProjectRac.Enemy.EnemyRangedAI>(FindObjectsInactive.Include);
            if (boss != null && !boss.gameObject.activeInHierarchy)
            {
                boss.gameObject.SetActive(true);
            }
            TeleportInFrontOfAtticClock();
            touhou?.TriggerTouhouPhase();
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
            if (weaponInv != null)
            {
                weaponInv.UnlockShotgun(30);
            }

            FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(
                "[DEBUG] 3 Pecas do Relogio + Chave do Sotao + Escopeta concedidas!",
                3.5f);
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
            {
                clock.Interact();
            }
        }
    }
}
