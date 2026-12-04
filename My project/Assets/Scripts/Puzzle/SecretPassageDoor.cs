using UnityEngine;
using UnityEngine.AI;

namespace ProjectRac.Puzzle
{
    /// <summary>
    /// Sliding secret wall/bookcase panel revealed when solving a room puzzle.
    /// </summary>
    public class SecretPassageDoor : MonoBehaviour
    {
        [Header("Sliding Motion")]
        [SerializeField] private Transform slidingPanel;
        [SerializeField] private Vector3 localSlideOffset = new Vector3(0f, 0f, -1.65f);
        [SerializeField] private float slideSpeed = 2.2f;

        [Header("Navigation, Lighting & Audio")]
        [SerializeField] private NavMeshObstacle navMeshObstacle;
        [SerializeField] private Light[] secretLights;
        [SerializeField] private AudioClip openSound;

        public bool IsOpen { get; private set; }

        private Vector3 _closedLocalPos;
        private Vector3 _openLocalPos;
        private bool _isMoving;
        private AudioSource _audioSource;

        private void Awake()
        {
            if (slidingPanel == null) slidingPanel = transform;
            if (navMeshObstacle == null) navMeshObstacle = slidingPanel.GetComponent<NavMeshObstacle>();

            _closedLocalPos = slidingPanel.localPosition;
            _openLocalPos = _closedLocalPos + localSlideOffset;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0.85f;
                _audioSource.playOnAwake = false;
            }

            if (secretLights == null || secretLights.Length == 0)
            {
                Transform root = transform.parent != null ? transform.parent : transform;
                secretLights = root.GetComponentsInChildren<Light>(true);
            }

            SyncObstacle();
            SyncSecretLights();
        }

        private void Update()
        {
            if (!_isMoving || slidingPanel == null) return;

            slidingPanel.localPosition = Vector3.Lerp(
                slidingPanel.localPosition,
                _openLocalPos,
                1f - Mathf.Exp(-slideSpeed * Time.deltaTime));

            if (Vector3.Distance(slidingPanel.localPosition, _openLocalPos) <= 0.01f)
            {
                slidingPanel.localPosition = _openLocalPos;
                _isMoving = false;
                SyncObstacle();
            }
        }

        public void Configure(Transform panel, Vector3 slideOffset, NavMeshObstacle obstacle = null, AudioClip clip = null)
        {
            slidingPanel = panel != null ? panel : transform;
            localSlideOffset = slideOffset;
            navMeshObstacle = obstacle;
            if (clip != null) openSound = clip;
            _closedLocalPos = slidingPanel.localPosition;
            _openLocalPos = _closedLocalPos + localSlideOffset;
        }

        public void OpenPassage(bool immediate = false)
        {
            if (IsOpen && !immediate) return;
            IsOpen = true;

            if (slidingPanel != null)
            {
                if (immediate)
                {
                    slidingPanel.localPosition = _openLocalPos;
                    _isMoving = false;
                }
                else
                {
                    _isMoving = true;
                    if (openSound != null && _audioSource != null)
                    {
                        _audioSource.PlayOneShot(openSound, 0.95f);
                    }
                }
            }

            if (secretLights == null || secretLights.Length == 0)
            {
                Transform root = transform.parent != null ? transform.parent : transform;
                secretLights = root.GetComponentsInChildren<Light>(true);
            }

            SyncObstacle();
            SyncSecretLights();
        }

        private void SyncSecretLights()
        {
            if (secretLights == null) return;
            for (int i = 0; i < secretLights.Length; i++)
            {
                if (secretLights[i] != null) secretLights[i].enabled = IsOpen;
            }
        }

        private void SyncObstacle()
        {
            if (navMeshObstacle == null) return;
            bool shouldBlock = !IsOpen;
            navMeshObstacle.carving = shouldBlock;
            navMeshObstacle.enabled = shouldBlock;
        }
    }
}
