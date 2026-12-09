using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private bool designSanityMeter;

        // Apply the reference layout and retain the existing repair and navigation controls.
        private void ApplyDesignUi()
        {
            var parent = workshop.transform;
            ApplyWorkshopReference();
            ApplyReferenceHud();

            ApplyRotationArt(parent.Find("TurnLeft"), false);
            ApplyRotationArt(parent.Find("TurnRight"), true);
            ApplyToolArt(repairTools[0], DesignUiAsset.Needle);
            ApplyToolArt(repairTools[1], DesignUiAsset.Buttons);
            ApplyToolArt(repairTools[2], DesignUiAsset.Scissors);
            ApplyToolArt(toolButtons[0], DesignUiAsset.Thread);
            ApplyToolArt(toolButtons[1], DesignUiAsset.Scissors);
            // Desk props must remain behind the active work surface and its controls.
            seamPanel.transform.SetAsLastSibling();
            // The existing four navigation buttons intentionally have no bindings
            // for the excluded exports 14, 15, 16 and 17.
        }

        private void UpdateSanityMeter(float fraction)
        {
            var fill = (RectTransform)sanityFill.transform;
            if (designSanityMeter)
            {
                fill.anchorMin = new Vector2(.205f, .28f);
                fill.anchorMax = new Vector2(.205f + .72f * Mathf.Clamp01(fraction), .73f);
            }
            else fill.anchorMax = new Vector2(.07f + .86f * Mathf.Clamp01(fraction), .395f);
        }

        private static void ApplyToolArt(Button button, DesignUiAsset asset)
        {
            var icon = DesignUiAssets.Art(button.transform, "DesignTool", asset, .02f, .09f, .20f, .82f);
            if (icon == null) return;
            var caption = button.GetComponentInChildren<TextMeshProUGUI>();
            SetDesignRect(caption.rectTransform, .24f, .04f, .73f, .92f);
        }

        private static void ApplyRotationArt(Transform button, bool right)
        {
            var texture = DesignUiAssets.Texture(DesignUiAsset.RotationArrows);
            if (texture == null) return;
            // Export 20 contains the two arrows side by side. Keep separate targets.
            var rect = ShopUi.Box("DesignArrow", button, .1f, .1f, .8f, .8f);
            var graphic = rect.gameObject.AddComponent<RawImage>();
            graphic.texture = texture;
            // Each arrow occupies only a small part of its half of the source canvas.
            graphic.uvRect = texture.width == 1983 && texture.height == 793
                ? new Rect((right ? 1319f : 340f) / 1983, 141f / 793, 324f / 1983, 516f / 793)
                : new Rect(right ? .5f : 0, 0, .5f, 1);
            graphic.raycastTarget = false;
            var aspect = rect.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = texture.width * graphic.uvRect.width / (texture.height * graphic.uvRect.height);
            button.GetComponentInChildren<TextMeshProUGUI>().enabled = false;
            button.GetComponent<Image>().color = new Color(.34f, .23f, .19f, .65f);
        }

        private static void SetDesignRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x + width, y + height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
