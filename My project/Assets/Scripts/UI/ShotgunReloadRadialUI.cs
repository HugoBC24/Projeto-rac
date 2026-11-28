using UnityEngine;
using UnityEngine.UI;
using ProjectRac.Weapons;

namespace ProjectRac.UI
{
    public class ShotgunReloadRadialUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ShotgunWeapon shotgunWeapon;
        [SerializeField] private Image radialRingImage;

        [Header("Ring Appearance")]
        [SerializeField] private Color ringColor = Color.white;
        [SerializeField] private bool shrinkAsReloadCompletes = true;

        public bool IsShowing => radialRingImage != null && radialRingImage.enabled;
        public float CurrentFillAmount => radialRingImage != null ? radialRingImage.fillAmount : 0f;

        private static Sprite _cachedRingSprite;

        private void Awake()
        {
            ResolveReferences();
            EnsureRingSprite();
            if (radialRingImage != null)
            {
                radialRingImage.color = ringColor;
                radialRingImage.type = Image.Type.Filled;
                radialRingImage.fillMethod = Image.FillMethod.Radial360;
                radialRingImage.fillOrigin = (int)Image.Origin360.Top;
                radialRingImage.fillClockwise = true;
                radialRingImage.raycastTarget = false;
                radialRingImage.enabled = false;
            }
        }

        public void BindComponents(Image ringImage, ShotgunWeapon shotgun = null)
        {
            radialRingImage = ringImage;
            if (shotgun != null) shotgunWeapon = shotgun;
            EnsureRingSprite();
        }

        private void ResolveReferences()
        {
            if (radialRingImage == null) radialRingImage = GetComponent<Image>();
            if (shotgunWeapon == null) shotgunWeapon = FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);
        }

        private void EnsureRingSprite()
        {
            if (radialRingImage == null || radialRingImage.sprite != null) return;
            if (_cachedRingSprite == null) _cachedRingSprite = CreateThinRingSprite(128, 0.44f, 0.36f);
            radialRingImage.sprite = _cachedRingSprite;
        }

        private void Update()
        {
            if (radialRingImage == null) return;
            if (shotgunWeapon == null) shotgunWeapon = FindAnyObjectByType<ShotgunWeapon>(FindObjectsInactive.Include);

            bool reloading = shotgunWeapon != null && shotgunWeapon.IsEquipped && shotgunWeapon.IsReloading;
            if (!reloading)
            {
                if (radialRingImage.enabled) radialRingImage.enabled = false;
                return;
            }

            EnsureRingSprite();
            if (!radialRingImage.enabled) radialRingImage.enabled = true;
            radialRingImage.color = ringColor;

            float progress = shotgunWeapon.ReloadProgress;
            radialRingImage.fillAmount = shrinkAsReloadCompletes ? Mathf.Clamp01(1f - progress) : Mathf.Clamp01(progress);
        }

        public static Sprite CreateThinRingSprite(int size, float outerRadiusNorm, float innerRadiusNorm)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = size * 0.5f;
            float outerR = size * outerRadiusNorm;
            float innerR = size * innerRadiusNorm;
            float aa = 1.5f;

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerAlpha = Mathf.Clamp01((outerR - dist) / aa);
                    float innerAlpha = Mathf.Clamp01((dist - innerR) / aa);
                    byte a = (byte)Mathf.RoundToInt(outerAlpha * innerAlpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
