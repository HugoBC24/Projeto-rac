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
        [SerializeField] private float charactersPerSecond = 45f;

        [Header("Cutscene Beats")]
        [SerializeField] private List<CutsceneBeat> beats = new List<CutsceneBeat>();

        public int CurrentIndex => _currentIndex;
        public int BeatCount => beats != null ? beats.Count : 0;

        private int _currentIndex = -1;
        private bool _isTyping;
        private bool _finished;
        private Coroutine _typingRoutine;
        private string _currentFullText = "";

        public void Configure(
            Image bg,
            GameObject nameBox,
            TMP_Text nameLabel,
            TMP_Text bodyLabel,
            GameObject indicator,
            List<CutsceneBeat> cutsceneBeats,
            string nextScene = "Game")
        {
            backgroundImage = bg;
            nameBoxObject = nameBox;
            speakerNameText = nameLabel;
            dialogueText = bodyLabel;
            continueIndicator = indicator;
            beats = cutsceneBeats;
            gameplaySceneName = nextScene;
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

        private void Update()
        {
            if (_finished) return;

            bool advancePressed = false;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) advancePressed = true;

            var kb = Keyboard.current;
            if (kb != null && (kb[Key.Space].wasPressedThisFrame || kb[Key.Enter].wasPressedThisFrame)) advancePressed = true;

            if (advancePressed) Advance();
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
                int total = fullText.Length;
                while (visible < total)
                {
                    visible += Mathf.Max(10f, charactersPerSecond) * Time.unscaledDeltaTime;
                    dialogueText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(visible));
                    yield return null;
                }
                dialogueText.maxVisibleCharacters = total;
            }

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
            if (dialogueText != null)
            {
                dialogueText.text = _currentFullText;
                dialogueText.maxVisibleCharacters = _currentFullText.Length;
            }
            _isTyping = false;
            if (continueIndicator != null) continueIndicator.SetActive(true);
        }

        private void LoadGameplayScene()
        {
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
        }
    }
}
