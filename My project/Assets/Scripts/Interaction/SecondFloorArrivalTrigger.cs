using System.Collections.Generic;
using UnityEngine;
using ProjectRac.Player;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// One-shot trigger at the top of the staircase landing on Floor 2.
    /// Plays a Visual Novel style dialogue sequence the first time the player reaches the second floor.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SecondFloorArrivalTrigger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VisualNovelDialogueUI visualNovelUI;

        [Header("Second Floor Visual Novel Dialogues")]
        [SerializeField] private List<VisualNovelDialogueLine> arrivalDialogues = new List<VisualNovelDialogueLine>();

        public bool HasTriggered => _hasTriggered;
        public int DialogueCount => arrivalDialogues != null ? arrivalDialogues.Count : 0;

        private bool _hasTriggered;

        public void MarkAlreadyTriggered()
        {
            _hasTriggered = true;
        }

        public void Configure(VisualNovelDialogueUI vnUI, List<VisualNovelDialogueLine> dialogues)
        {
            visualNovelUI = vnUI;
            arrivalDialogues = dialogues ?? new List<VisualNovelDialogueLine>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasTriggered) return;
            if (!IsPlayerCollider(other)) return;

            TriggerDialogue();
        }

        public void TriggerDialogue()
        {
            if (_hasTriggered) return;
            _hasTriggered = true;

            if (visualNovelUI == null)
            {
                visualNovelUI = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            }

            if (visualNovelUI != null && arrivalDialogues != null && arrivalDialogues.Count > 0)
            {
                visualNovelUI.StartDialogue(arrivalDialogues);
            }
        }

        private static bool IsPlayerCollider(Collider col)
        {
            if (col == null) return false;
            return col.CompareTag("Player") || col.GetComponentInParent<FirstPersonController>() != null;
        }
    }
}
