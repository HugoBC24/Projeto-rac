using UnityEngine;

namespace ProjectRac.Puzzle
{
    public class OrderPuzzleItem : MonoBehaviour
    {
        [Header("Puzzle Item Identity")]
        [SerializeField] private string itemId = "item_1";
        [SerializeField] private string displayName = "Objeto 1";
        [SerializeField] private int correctSlotIndex = 0;

        [Header("Replaceable Visual (Inspector)")]
        [Tooltip("Arraste aqui qualquer modelo/prefab 3D para substituir o visual placeholder deste objeto.")]
        [SerializeField] private GameObject customVisualPrefab;
        [SerializeField] private Transform visualRoot;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public int CorrectSlotIndex => correctSlotIndex;

        private void Awake()
        {
            ApplyCustomVisualIfAssigned();
        }

        public void Configure(string id, string label, int targetSlotIndex, Transform visualContainer)
        {
            itemId = id;
            displayName = label;
            correctSlotIndex = targetSlotIndex;
            visualRoot = visualContainer;
        }

        public void ApplyCustomVisualIfAssigned()
        {
            if (customVisualPrefab == null) return;
            if (visualRoot == null) visualRoot = transform;

            for (int i = visualRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(visualRoot.GetChild(i).gameObject);
            }

            GameObject instance = Instantiate(customVisualPrefab, visualRoot);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }
        }
    }
}
