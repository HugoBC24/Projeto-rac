using UnityEngine;

namespace ProjectRac.UI
{
    // Controls the Left/Center/Right character portrait slots and computes safe text margins.
    internal static class VisualNovelPortraitStage
    {
        private const float BaseHorizontalPadding = 44f;
        private const float TargetPortraitHeight = 945f;
        private const float MinPortraitWidth = 360f;
        private const float MaxPortraitWidth = 1100f;

        public static void ClearAll(UnityEngine.UI.Image left, UnityEngine.UI.Image center, UnityEngine.UI.Image right)
        {
            Hide(left);
            Hide(center);
            Hide(right);
        }

        public static void ApplyLine(
            VisualNovelDialogueLine line,
            UnityEngine.UI.Image left,
            UnityEngine.UI.Image center,
            UnityEngine.UI.Image right,
            bool dimInactive,
            Color inactiveColor)
        {
            if (!line.keepOtherCharacters)
            {
                ClearAll(left, center, right);
            }
            else if (dimInactive)
            {
                Dim(left, inactiveColor);
                Dim(center, inactiveColor);
                Dim(right, inactiveColor);
            }

            UnityEngine.UI.Image target = line.slot == CharacterSlot.Left ? left
                : line.slot == CharacterSlot.Center ? center
                : line.slot == CharacterSlot.Right ? right : null;
            if (target == null) return;

            if (line.characterSprite == null)
            {
                Hide(target);
                return;
            }

            target.sprite = line.characterSprite;
            target.color = Color.white;
            target.preserveAspect = true;

            // Keep uniform portrait height regardless of sprite aspect ratio (e.g. wider spriteBoss 1227x1536 vs 9:16 portraits).
            float spriteHeight = Mathf.Max(1f, line.characterSprite.rect.height);
            float aspect = line.characterSprite.rect.width / spriteHeight;
            float targetWidth = Mathf.Clamp(TargetPortraitHeight * aspect, MinPortraitWidth, MaxPortraitWidth);
            target.rectTransform.sizeDelta = new Vector2(targetWidth, TargetPortraitHeight);

            Vector3 scale = target.rectTransform.localScale;
            scale.x = line.flipHorizontal ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
            target.rectTransform.localScale = scale;
            target.gameObject.SetActive(true);
        }

        public static void ApplySafeTextMargins(
            RectTransform textRect,
            UnityEngine.UI.Image left,
            UnityEngine.UI.Image right)
        {
            if (textRect == null) return;

            // Portraits render behind the dialogue box, so text uses clean symmetric padding across the bar.
            textRect.offsetMin = new Vector2(BaseHorizontalPadding, 28f);
            textRect.offsetMax = new Vector2(-BaseHorizontalPadding, -26f);
        }

        private static void Hide(UnityEngine.UI.Image img)
        {
            if (img == null) return;
            img.sprite = null;
            img.gameObject.SetActive(false);
        }

        private static void Dim(UnityEngine.UI.Image img, Color color)
        {
            if (img != null && img.gameObject.activeSelf) img.color = color;
        }
    }
}
