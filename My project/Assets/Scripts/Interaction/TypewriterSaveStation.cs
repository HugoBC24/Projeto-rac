using UnityEngine;
using ProjectRac.Save;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class TypewriterSaveStation : MonoBehaviour, IInteractable
    {
        [Header("Prompt & Feedback")]
        [SerializeField] private string promptText = "[E] Salvar Jogo (Maquina de Escrever)";
        [SerializeField] private string savedMessage = "Jogo salvo na Maquina de Escrever!";
        [SerializeField] private float saveCooldown = 1.0f;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip saveSound;

        [Header("Replaceable Visual (Inspector)")]
        [Tooltip("Opcional: arraste aqui um modelo/prefab 3D customizado da maquina de escrever.")]
        [SerializeField] private GameObject customVisualPrefab;
        [SerializeField] private Transform visualRoot;

        private AudioSource _audioSource;
        private float _lastSaveTime = -10f;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 1f;
                _audioSource.playOnAwake = false;
            }

            if (customVisualPrefab != null && visualRoot != null)
            {
                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(visualRoot.GetChild(i).gameObject);
                }
                GameObject model = Instantiate(customVisualPrefab, visualRoot);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                foreach (var col in model.GetComponentsInChildren<Collider>(true)) Destroy(col);
            }
        }

        public void ConfigureVisualRoot(Transform root)
        {
            visualRoot = root;
        }

        public string GetInteractionPrompt() => promptText;

        public void Interact()
        {
            if (Time.unscaledTime - _lastSaveTime < saveCooldown) return;
            _lastSaveTime = Time.unscaledTime;

            bool ok = GameSaveManager.SaveCurrentGame();
            if (ok)
            {
                if (saveSound != null && _audioSource != null) _audioSource.PlayOneShot(saveSound, 0.9f);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(savedMessage, 3.0f);
            }
            else
            {
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage("Erro ao salvar o jogo.", 3.0f);
            }
        }
    }
}
