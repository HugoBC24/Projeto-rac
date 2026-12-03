using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

namespace ProjectRac.UI
{
    /// <summary>
    /// Ending cutscene player supporting FadeFromWhite, FadeIn, and Glitch Effect transitions,
    /// typewriter dialogue, click/Space/Enter advance, and automatic return to Menu.
    /// </summary>
    public class EndCutsceneController : MonoBehaviour
    {
        public enum TransitionKind { Cut, FadeFromWhite, FadeIn, Glitch }

        [Serializable]
        public class EndBeat
        {
            public Sprite backgroundSprite;
            public TransitionKind transition = TransitionKind.Cut;
            public string speakerName;
            [TextArea(2, 5)] public string dialogueText;
        }

        [Header("Scene Transition")]
        [SerializeField] private string nextSceneName = "Menu";

        [Header("UI References")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image transitionOverlay;
        [SerializeField] private Image glitchGhostImage;
        [SerializeField] private GameObject nameBoxObject;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private GameObject continueIndicator;

        [Header("Typewriter & Transitions")]
        [SerializeField] private float charactersPerSecond = 40f;
        [SerializeField] private float fadeDuration = 0.85f;
        [SerializeField] private float glitchDuration = 0.60f;
        [SerializeField] private AudioSource typingAudioSource;

        [Header("Ending Beats")]
        [SerializeField] private List<EndBeat> beats = new List<EndBeat>();

        public int CurrentIndex => _currentIndex;
        public int BeatCount => beats != null ? beats.Count : 0;

        private int _currentIndex = -1;
        private bool _isTyping;
        private bool _isTransitioning;
        private bool _finished;
        private string _currentFullText = "";
        private Coroutine _typingRoutine;
        private RectTransform _bgRect;
        private RectTransform _ghostRect;
        private RectTransform _continueRect;
        private Vector2 _continueBasePos;
        private bool _hasContinueBase;

        private void Awake()
        {
            if (typingAudioSource == null) typingAudioSource = GetComponent<AudioSource>();
            if (backgroundImage != null) _bgRect = backgroundImage.rectTransform;
            if (glitchGhostImage != null)
            {
                _ghostRect = glitchGhostImage.rectTransform;
                glitchGhostImage.gameObject.SetActive(false);
            }
            if (continueIndicator != null)
            {
                _continueRect = continueIndicator.GetComponent<RectTransform>();
                if (_continueRect != null) { _continueBasePos = _continueRect.anchoredPosition; _hasContinueBase = true; }
            }
        }

        public void Configure(
            Image bg, Image overlay, Image glitchGhost,
            GameObject nameBox, TMP_Text nameLabel, TMP_Text bodyLabel, GameObject indicator,
            List<EndBeat> endBeats, string targetScene = "Menu", AudioSource typingAudio = null)
        {
            backgroundImage = bg;
            transitionOverlay = overlay;
            glitchGhostImage = glitchGhost;
            nameBoxObject = nameBox;
            speakerNameText = nameLabel;
            dialogueText = bodyLabel;
            continueIndicator = indicator;
            beats = endBeats;
            nextSceneName = targetScene;
            if (typingAudio != null) typingAudioSource = typingAudio;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (beats == null || beats.Count == 0) { LoadNextScene(); return; }
            StartCoroutine(ShowBeatRoutine(0));
        }

        private void OnDisable()
        {
            if (typingAudioSource != null) typingAudioSource.Stop();
        }

        private void Update()
        {
            if (_finished) return;

            if (_continueRect != null && continueIndicator.activeSelf && _hasContinueBase)
                _continueRect.anchoredPosition = _continueBasePos + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 5.5f) * 3.5f);

            if (_isTransitioning) return;

            bool pressed = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Keyboard.current != null && (Keyboard.current[Key.Space].wasPressedThisFrame || Keyboard.current[Key.Enter].wasPressedThisFrame));
            if (pressed) Advance();
        }

        public void Advance()
        {
            if (_finished || _isTransitioning) return;
            if (_isTyping) { CompleteCurrentLine(); return; }

            int next = _currentIndex + 1;
            if (next < beats.Count) StartCoroutine(ShowBeatRoutine(next));
            else { _finished = true; LoadNextScene(); }
        }

        private IEnumerator ShowBeatRoutine(int index)
        {
            _isTransitioning = true;
            _currentIndex = index;
            EndBeat beat = beats[index];

            if (continueIndicator != null) continueIndicator.SetActive(false);
            if (_typingRoutine != null) { StopCoroutine(_typingRoutine); _typingRoutine = null; }
            if (typingAudioSource != null) typingAudioSource.Stop();

            bool hasSpeaker = !string.IsNullOrWhiteSpace(beat.speakerName);
            if (nameBoxObject != null) nameBoxObject.SetActive(hasSpeaker);
            if (speakerNameText != null) speakerNameText.text = hasSpeaker ? beat.speakerName : "";
            if (dialogueText != null) { dialogueText.text = ""; dialogueText.maxVisibleCharacters = 0; }

            switch (beat.transition)
            {
                case TransitionKind.FadeFromWhite:
                    ApplySprite(beat.backgroundSprite);
                    yield return FadeOverlayRoutine(Color.white, 1f, 0f, fadeDuration * 1.35f);
                    break;

                case TransitionKind.FadeIn:
                    yield return FadeOverlayRoutine(Color.black, 0f, 1f, fadeDuration * 0.55f);
                    ApplySprite(beat.backgroundSprite);
                    yield return FadeOverlayRoutine(Color.black, 1f, 0f, fadeDuration * 0.85f);
                    break;

                case TransitionKind.Glitch:
                    yield return GlitchTransitionRoutine(beat.backgroundSprite);
                    break;

                default:
                    ApplySprite(beat.backgroundSprite);
                    break;
            }

            _isTransitioning = false;
            _currentFullText = beat.dialogueText ?? "";
            _typingRoutine = StartCoroutine(TypeLineRoutine(_currentFullText));
        }

        private void ApplySprite(Sprite sprite)
        {
            if (backgroundImage == null) return;
            backgroundImage.sprite = sprite;
            backgroundImage.color = sprite != null ? Color.white : Color.black;
        }

        private IEnumerator FadeOverlayRoutine(Color col, float fromAlpha, float toAlpha, float dur)
        {
            if (transitionOverlay == null) yield break;
            transitionOverlay.gameObject.SetActive(true);
            float t = 0f;
            float safe = Mathf.Max(0.05f, dur);
            while (t < safe)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(t / safe));
                transitionOverlay.color = new Color(col.r, col.g, col.b, a);
                yield return null;
            }
            transitionOverlay.color = new Color(col.r, col.g, col.b, toAlpha);
            if (toAlpha <= 0.001f) transitionOverlay.gameObject.SetActive(false);
        }

        private IEnumerator GlitchTransitionRoutine(Sprite nextSprite)
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.25f, glitchDuration);
            Sprite prevSprite = backgroundImage != null ? backgroundImage.sprite : null;
            if (glitchGhostImage != null) glitchGhostImage.gameObject.SetActive(true);
            if (transitionOverlay != null) transitionOverlay.gameObject.SetActive(true);

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                bool showNext = u > 0.45f ? (UnityEngine.Random.value > 0.25f) : (UnityEngine.Random.value > 0.72f);

                if (backgroundImage != null)
                {
                    backgroundImage.sprite = showNext ? nextSprite : prevSprite;
                    backgroundImage.color = Color.white;
                }
                if (_bgRect != null)
                {
                    float jitterX = UnityEngine.Random.Range(-38f, 38f) * (1f - u * 0.4f);
                    float jitterY = UnityEngine.Random.Range(-10f, 10f);
                    _bgRect.anchoredPosition = new Vector2(jitterX, jitterY);
                }
                if (glitchGhostImage != null && _ghostRect != null)
                {
                    glitchGhostImage.sprite = showNext ? prevSprite : nextSprite;
                    glitchGhostImage.color = (UnityEngine.Random.value > 0.5f)
                        ? new Color(1f, 0.15f, 0.28f, 0.42f)
                        : new Color(0.18f, 0.92f, 1f, 0.42f);
                    _ghostRect.anchoredPosition = new Vector2(UnityEngine.Random.Range(-65f, 65f), UnityEngine.Random.Range(-16f, 16f));
                }
                if (transitionOverlay != null)
                {
                    float flash = UnityEngine.Random.value > 0.75f ? 0.35f : 0f;
                    transitionOverlay.color = new Color(1f, 1f, 1f, flash);
                }
                yield return new WaitForSecondsRealtime(0.035f);
            }

            if (_bgRect != null) _bgRect.anchoredPosition = Vector2.zero;
            if (glitchGhostImage != null) glitchGhostImage.gameObject.SetActive(false);
            if (transitionOverlay != null) { transitionOverlay.color = new Color(0f, 0f, 0f, 0f); transitionOverlay.gameObject.SetActive(false); }
            ApplySprite(nextSprite);
        }

        private IEnumerator TypeLineRoutine(string fullText)
        {
            _isTyping = true;
            if (continueIndicator != null) continueIndicator.SetActive(false);

            if (dialogueText != null)
            {
                dialogueText.text = fullText;
                dialogueText.maxVisibleCharacters = 0;
                float visible = 0f;
                int total = fullText.Length;
                if (total > 0 && typingAudioSource != null && typingAudioSource.clip != null)
                {
                    typingAudioSource.loop = true;
                    typingAudioSource.Play();
                }

                while (visible < total)
                {
                    visible += Mathf.Max(10f, charactersPerSecond) * Time.unscaledDeltaTime;
                    dialogueText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(visible));
                    yield return null;
                }
                dialogueText.maxVisibleCharacters = total;
            }

            if (typingAudioSource != null) typingAudioSource.Stop();
            _isTyping = false;
            _typingRoutine = null;
            if (continueIndicator != null) continueIndicator.SetActive(true);
        }

        private void CompleteCurrentLine()
        {
            if (_typingRoutine != null) { StopCoroutine(_typingRoutine); _typingRoutine = null; }
            if (typingAudioSource != null) typingAudioSource.Stop();
            if (dialogueText != null)
            {
                dialogueText.text = _currentFullText;
                dialogueText.maxVisibleCharacters = _currentFullText.Length;
            }
            _isTyping = false;
            if (continueIndicator != null) continueIndicator.SetActive(true);
        }

        private void LoadNextScene()
        {
            if (typingAudioSource != null) typingAudioSource.Stop();
            if (!string.IsNullOrEmpty(nextSceneName)) SceneManager.LoadScene(nextSceneName);
        }
    }
}
