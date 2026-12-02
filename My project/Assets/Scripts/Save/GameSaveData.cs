using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRac.Save
{
    [Serializable]
    public class GameSaveData
    {
        public int version = 1;
        public string savedAtUtc = "";

        // Player transform & vitals
        public Vector3 playerPosition;
        public float playerYaw;
        public float playerHealth = 100f;

        // Weapons & ammo
        public bool hasSlingshot;
        public int slingshotAmmo;
        public bool hasShotgun;
        public int shotgunCurrentAmmo;
        public int shotgunReserveAmmo;
        public int activeWeaponSlot;

        // Clock pieces & key items
        public int clockPieceCount;
        public List<string> collectedKeyItemIds = new List<string>();

        // Puzzles & story state
        public bool introDialogueCompleted = true;
        public bool libraryPuzzleSolved;
        public bool daughterPuzzleSolved;
        public bool candlestickPuzzleSolved;

        // Parents chest state
        public bool parentsChestPulledOut;
        public bool parentsChestOpen;

        // Attic hatch & clock state
        public bool atticHatchUnlocked;
        public bool atticLadderDeployed;
        public int atticClockPlacedPieces;

        // Pushable furniture state
        public bool hasArmchairPosition;
        public Vector3 armchairPosition;

        // World state (by unique hierarchy path)
        public List<string> collectedPickupNames = new List<string>();
        public List<string> openDoorNames = new List<string>();
        public List<string> unlockedDoorPaths = new List<string>();
        public List<string> openDrawerPaths = new List<string>();
        public List<string> openCabinetLeftPaths = new List<string>();
        public List<string> openCabinetRightPaths = new List<string>();
        public List<string> defeatedEnemyNames = new List<string>();
        public List<string> triggeredEventNames = new List<string>();
    }
}
