using UnityEngine;

namespace ProjectRac.Audio
{
    /// <summary>
    /// Plays subtle ambient exploration BGM across the mansion and smoothly crossfades
    /// into the Boss Fight track when the Attic Boss Encounter begins.
    /// </summary>
    public class MansionMusicController : MonoBehaviour
    {
        public static MansionMusicController Instance { get; private set; }

        [Header("Music Clips")]
        [SerializeField] private AudioClip explorationClip;
        [SerializeField] private AudioClip bossFightClip;

        [Header("Volumes & Crossfade")]
        [Range(0f, 1f)] [SerializeField] private float explorationVolume = 0.24f;
        [Range(0f, 1f)] [SerializeField] private float bossVolume = 0.42f;
        [SerializeField] private float crossfadeSpeed = 1.2f;

        public bool IsBossMusicActive => _bossMode;
        public AudioClip ExplorationClip => explorationClip;
        public AudioClip BossFightClip => bossFightClip;

        private AudioSource _explorationSource;
        private AudioSource _bossSource;
        private bool _bossMode;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _explorationSource = CreateMusicSource("BGM_Exploration", explorationClip);
            _bossSource = CreateMusicSource("BGM_Boss", bossFightClip);
        }

        private void Start()
        {
            if (explorationClip != null && _explorationSource != null)
            {
                _explorationSource.volume = explorationVolume;
                if (!_explorationSource.isPlaying) _explorationSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ConfigureClips(AudioClip exploration, AudioClip boss)
        {
            explorationClip = exploration;
            bossFightClip = boss;
            if (_explorationSource != null) _explorationSource.clip = exploration;
            if (_bossSource != null) _bossSource.clip = boss;
        }

        public void StartBossMusic()
        {
            _bossMode = true;
            if (_bossSource != null && bossFightClip != null)
            {
                if (_bossSource.clip != bossFightClip) _bossSource.clip = bossFightClip;
                if (!_bossSource.isPlaying)
                {
                    _bossSource.volume = 0f;
                    _bossSource.Play();
                }
            }
        }

        public void StopBossMusic(bool returnToExploration = false)
        {
            _bossMode = false;
            if (!returnToExploration && _explorationSource != null)
            {
                _explorationSource.volume = 0f;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * crossfadeSpeed;

            if (_explorationSource != null)
            {
                float targetExp = _bossMode ? 0f : explorationVolume;
                _explorationSource.volume = Mathf.MoveTowards(_explorationSource.volume, targetExp, dt);
            }

            if (_bossSource != null)
            {
                float targetBoss = _bossMode ? bossVolume : 0f;
                _bossSource.volume = Mathf.MoveTowards(_bossSource.volume, targetBoss, dt);
                if (!_bossMode && _bossSource.volume <= 0.001f && _bossSource.isPlaying)
                {
                    _bossSource.Stop();
                }
            }
        }

        private AudioSource CreateMusicSource(string childName, AudioClip clip)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }
    }
}
