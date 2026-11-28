using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ProjectRac.UI
{
    public class AmmoHUD : MonoBehaviour
    {
        [Header("UI Component References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private TMP_Text ammoCountText;
        [SerializeField] private TMP_Text reloadStatusText;

        [Header("Color Palette (Inspector)")]
        [SerializeField] private Color normalColor = new Color(1f, 0.95f, 0.85f, 1f);
        [SerializeField] private Color lowAmmoColor = new Color(1f, 0.65f, 0.2f, 1f);
        [SerializeField] private Color emptyColor = new Color(1f, 0.25f, 0.2f, 1f);

        [Header("Infinite Ammo Symbol")]
        [SerializeField] private string infiniteSymbol = "∞";

        private void Awake()
        {
            ResolveReferences();
            ApplyMinimalistLayout();
        }

        public void BindComponents(CanvasGroup group, Image bg, TMP_Text nameText, TMP_Text countText, TMP_Text statusText)
        {
            canvasGroup = group;
            backgroundImage = bg;
            weaponNameText = nameText;
            ammoCountText = countText;
            reloadStatusText = statusText;
            ApplyMinimalistLayout();
        }

        private void ResolveReferences()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (backgroundImage == null) backgroundImage = GetComponent<Image>();

            if (weaponNameText == null)
            {
                var t = transform.Find("WeaponName");
                if (t != null) weaponNameText = t.GetComponent<TMP_Text>();
            }

            if (ammoCountText == null)
            {
                var t = transform.Find("AmmoCount");
                if (t != null) ammoCountText = t.GetComponent<TMP_Text>();
            }

            if (reloadStatusText == null)
            {
                var t = transform.Find("ReloadStatus");
                if (t != null) reloadStatusText = t.GetComponent<TMP_Text>();
            }
        }

        private void ApplyMinimalistLayout()
        {
            if (backgroundImage != null) backgroundImage.enabled = false;
            var images = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++) images[i].enabled = false;
            if (weaponNameText != null) weaponNameText.gameObject.SetActive(false);
            if (reloadStatusText != null) reloadStatusText.gameObject.SetActive(false);
        }

        public void UpdateAmmo(string weaponName, int currentAmmo, int maxAmmo, bool isReloading)
        {
            ResolveReferences();
            ApplyMinimalistLayout();

            if (ammoCountText == null) return;
            ammoCountText.gameObject.SetActive(true);

            if (maxAmmo < 0)
            {
                ammoCountText.text = infiniteSymbol;
                ammoCountText.color = normalColor;
                return;
            }

            ammoCountText.text = $"{currentAmmo} / {maxAmmo}";

            if (currentAmmo == 0)
            {
                ammoCountText.color = emptyColor;
            }
            else if (maxAmmo > 0 && currentAmmo <= maxAmmo * 0.35f)
            {
                ammoCountText.color = lowAmmoColor;
            }
            else
            {
                ammoCountText.color = normalColor;
            }
        }

        public void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }
    }
}
