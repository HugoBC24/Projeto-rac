using UnityEngine;
using ProjectRac.Save;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class TypewriterSaveStation : MonoBehaviour, IInteractable
    {
        [Header("Prompt & Feedback")]
        [SerializeField] private string firstReadPromptText = "[E] Ler Diário";
        [SerializeField] private string promptText = "[E] Salvar Jogo (Diário)";
        [SerializeField] private string savedMessage = "Progresso registrado no Diário!";
        [SerializeField] private string blockedPromptText = "Não há tempo para salvar! Fuja da mansão!";
        [SerializeField] private string blockedMessage = "A mansão está desmoronando! Não é mais possível salvar!";
        [SerializeField] private float saveCooldown = 1.0f;

        [Header("First Interaction Note (Editable)")]
        [SerializeField] private string diaryNoteTitle = "DIÁRIO";
        [TextArea(4, 10)]
        [SerializeField] private string diaryIntroText =
            "As páginas deste diário estão quase em branco...\n\n" +
            "Posso anotar aqui tudo o que descobrir nesta mansão para não perder minhas memórias.\n\n" +
            "(Interaja novamente com o Diário sempre que quiser salvar seu progresso.)";

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip openDiarySound;
        [SerializeField] private AudioClip saveSound;

        [Header("Replaceable Visual (Inspector)")]
        [Tooltip("Opcional: arraste aqui um modelo/prefab 3D customizado do diário.")]
        [SerializeField] private GameObject customVisualPrefab;
        [SerializeField] private Transform visualRoot;

        private AudioSource _audioSource;
        private float _lastSaveTime = -10f;
        private bool _hasReadFirstTime;

        public bool HasReadFirstTime => _hasReadFirstTime;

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

        public void MarkFirstReadCompleted()
        {
            _hasReadFirstTime = true;
        }

        public string GetInteractionPrompt()
        {
            if (GameSaveManager.IsSavingBlocked()) return blockedPromptText;
            return _hasReadFirstTime ? promptText : firstReadPromptText;
        }

        public void Interact()
        {
            if (GameSaveManager.IsSavingBlocked())
            {
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(blockedMessage, 3.0f);
                return;
            }

            if (!_hasReadFirstTime)
            {
                var noteUI = FindAnyObjectByType<NoteInspectionUI>(FindObjectsInactive.Include);
                if (noteUI != null)
                {
                    _hasReadFirstTime = true;
                    noteUI.OpenNote(diaryNoteTitle, diaryIntroText, openDiarySound != null ? openDiarySound : saveSound);
                    return;
                }
                _hasReadFirstTime = true;
            }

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
