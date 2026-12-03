using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ProjectRac.Audio;

namespace ProjectRac.UI
{
    /// <summary>
    /// Controls the dedicated Settings scene (Master Volume slider + Back to Menu).
    /// </summary>
    public class SettingsMenuController : MonoBehaviour
    {
        [SerializeField] private string menuSceneName = "Menu";
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            float current = MasterVolumeSettings.GetVolume();
            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.SetValueWithoutNotify(current);
                volumeSlider.onValueChanged.AddListener(HandleVolumeChanged);
            }
            UpdateVolumeLabel(current);
        }

        private void OnDestroy()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                BackToMenu();
            }
        }

        public void Configure(Slider slider, TMP_Text valueLabel, string menuScene = "Menu")
        {
            volumeSlider = slider;
            volumeValueText = valueLabel;
            menuSceneName = menuScene;
        }

        public void HandleVolumeChanged(float value)
        {
            MasterVolumeSettings.SetVolume(value);
            UpdateVolumeLabel(value);
        }

        public void BackToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        }

        private void UpdateVolumeLabel(float value)
        {
            if (volumeValueText != null)
            {
                volumeValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
            }
        }
    }
}
