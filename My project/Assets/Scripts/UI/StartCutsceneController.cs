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
    public class StartCutsceneController : MonoBehaviour
    {
        [Serializable]
        public class CutsceneBeat
        {
            public Sprite backgroundSprite;
            public bool useBlackScreen;
            public string speakerName;
            [TextArea(2, 5)] public string dialogueText;
        }

        [Header("Scene Transition")]
        [SerializeField] private string gameplaySceneName = "Game";

        [Header("UI References")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private GameObject nameBoxObject;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private GameObject continueIndicator;

        [Header("Typewriter")]
        [SerializeField] private float charactersPerSecond = 42f;

        [Header("Typewriter Audio")]
        [SerializeField] private AudioSource typingAudioSource;
        [SerializeField] private bool loopAudioWhileTyping = true;
        [SerializeField] private float blipMinInterval = 0.045f;

        [Header("Cutscene Beats")]
        [SerializeField] private List<CutsceneBeat> beats = new List<CutsceneBeat>();

        public int CurrentIndex => _currentIndex;
        public int BeatCount => beats != null ? beats.Count : 0;

        private int _currentIndex = -1;
        private bool _isTyping;
        private bool _finished;
        private Coroutine _typingRoutine;
        private string _currentFullText = "";
        private RectTransform _continueRect;
        private Vector2 _continueBasePos;
        private bool _hasContinueBasePos;

        private void Awake()
        {
            if (typingAudioSource == null)
            {
                typingAudioSource = GetComponent<AudioSource>();
            }

            CacheContinueIndicatorBasePos();
        }

        public void Configure(
            Image bg,
            GameObject nameBox,
            TMP_Text nameLabel,
            TMP_Text bodyLabel,
            GameObject indicator,
            List<CutsceneBeat> cutsceneBeats,
            string nextScene = "Game",
            AudioSource typingAudio = null)
        {
            backgroundImage = bg;
            nameBoxObject = nameBox;
            speakerNameText = nameLabel;
            dialogueText = bodyLabel;
            continueIndicator = indicator;
            beats = cutsceneBeats;
            gameplaySceneName = nextScene;
            if (typingAudio != null) typingAudioSource = typingAudio;
            CacheContinueIndicatorBasePos();
        }

        private void CacheContinueIndicatorBasePos()
        {
            if (continueIndicator != null)
            {
                _continueRect = continueIndicator.GetComponent<RectTransform>();
                if (_continueRect != null)
                {
                    _continueBasePos = _continueRect.anchoredPosition;
                    _hasContinueBasePos = true;
                }
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (beats == null || beats.Count == 0)
            {
                LoadGameplayScene();
                return;
            }

            ShowBeat(0);
        }

        private void OnDisable()
        {
            StopTypingAudio();
        }

        private void Update()
        {
            if (_finished) return;

            AnimateContinueIndicator();

            bool advancePressed = false;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) advancePressed = true;

            var kb = Keyboard.current;
            if (kb != null && (kb[Key.Space].wasPressedThisFrame || kb[Key.Enter].wasPressedThisFrame)) advancePressed = true;

            if (advancePressed) Advance();
        }

        private void AnimateContinueIndicator()
        {
            if (_continueRect == null || !continueIndicator.activeSelf || !_hasContinueBasePos) return;
            _continueRect.anchoredPosition = _continueBasePos + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 5.5f) * 3.5f);
        }

        public void Advance()
        {
            if (_finished) return;

            if (_isTyping)
            {
                CompleteCurrentLine();
                return;
            }

            int next = _currentIndex + 1;
            if (next < beats.Count)
            {
                ShowBeat(next);
            }
            else
            {
                _finished = true;
                LoadGameplayScene();
            }
        }

        private void ShowBeat(int index)
        {
            _currentIndex = index;
            CutsceneBeat beat = beats[index];

            if (backgroundImage != null)
            {
                if (beat.useBlackScreen || beat.backgroundSprite == null)
                {
                    backgroundImage.sprite = null;
                    backgroundImage.color = Color.black;
                }
                else
                {
                    backgroundImage.sprite = beat.backgroundSprite;
                    backgroundImage.color = Color.white;
                }
            }

            bool hasSpeaker = !string.IsNullOrWhiteSpace(beat.speakerName);
            if (nameBoxObject != null) nameBoxObject.SetActive(hasSpeaker);
            if (speakerNameText != null) speakerNameText.text = hasSpeaker ? beat.speakerName : "";

            _currentFullText = beat.dialogueText ?? "";
            StopTypingAudio();
            if (_typingRoutine != null) StopCoroutine(_typingRoutine);
            _typingRoutine = StartCoroutine(TypeLineRoutine(_currentFullText));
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
                int prevVisible = 0;
                int total = fullText.Length;
                float lastBlipTime = -10f;

                if (total > 0) StartTypingAudio();

                while (visible < total)
                {
                    visible += Mathf.Max(10f, charactersPerSecond) * Time.unscaledDeltaTime;
                    int nextVisible = Mathf.Min(total, Mathf.FloorToInt(visible));
                    if (nextVisible > prevVisible)
                    {
                        if (!loopAudioWhileTyping && typingAudioSource != null && typingAudioSource.clip != null)
                        {
                            char latestChar = fullText[nextVisible - 1];
                            if (!char.IsWhiteSpace(latestChar) && Time.unscaledTime - lastBlipTime >= blipMinInterval)
                            {
                                typingAudioSource.PlayOneShot(typingAudioSource.clip);
                                lastBlipTime = Time.unscaledTime;
                            }
                        }
                        prevVisible = nextVisible;
                    }
                    dialogueText.maxVisibleCharacters = nextVisible;
                    yield return null;
                }
                dialogueText.maxVisibleCharacters = total;
            }

            StopTypingAudio();
            _isTyping = false;
            _typingRoutine = null;
            if (continueIndicator != null) continueIndicator.SetActive(true);
        }

        private void CompleteCurrentLine()
        {
            if (_typingRoutine != null)
            {
                StopCoroutine(_typingRoutine);
                _typingRoutine = null;
            }
            StopTypingAudio();
            if (dialogueText != null)
            {
                dialogueText.text = _currentFullText;
                dialogueText.maxVisibleCharacters = _currentFullText.Length;
            }
            _isTyping = false;
            if (continueIndicator != null) continueIndicator.SetActive(true);
        }

        private void StartTypingAudio()
        {
            if (typingAudioSource == null || typingAudioSource.clip == null) return;
            if (loopAudioWhileTyping)
            {
                typingAudioSource.loop = true;
                if (!typingAudioSource.isPlaying) typingAudioSource.Play();
            }
        }

        private void StopTypingAudio()
        {
            if (typingAudioSource != null)
            {
                typingAudioSource.Stop();
            }
        }

        private void LoadGameplayScene()
        {
            StopTypingAudio();
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
        }
    }
}
