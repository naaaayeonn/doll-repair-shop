using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private bool designSanityMeter;

        // Apply only art that has actually been imported. Missing exports keep the
        // existing presentation and all buttons retain their original listeners.
        private void ApplyDesignUi()
        {
            var parent = workshop.transform;
            ApplyDesignClipboard(parent);
            ApplyDesignMonitor(parent);
            ApplyDesignHud();

            var cloth = DesignUiAssets.Art(parent, "DesignGingham", DesignUiAsset.Gingham, .335f, .151f, .33f, .10f);
            if (cloth != null) cloth.transform.SetSiblingIndex(portrait.transform.GetSiblingIndex());
            DesignUiAssets.Art(parent, "DesignDeskLamp", DesignUiAsset.DeskLamp, .81f, .69f, .12f, .17f);
            DesignUiAssets.Art(parent, "DesignScissors", DesignUiAsset.Scissors, .53f, .035f, .12f, .06f);
            DesignUiAssets.Art(parent, "DesignThread", DesignUiAsset.Thread, .305f, .18f, .065f, .10f);
            DesignUiAssets.Art(parent, "DesignCotton", DesignUiAsset.Cotton, .855f, .145f, .11f, .075f);
            DesignUiAssets.Art(parent, "DesignButtons", DesignUiAsset.Buttons, .724f, .10f, .09f, .067f);
            DesignUiAssets.Art(parent, "DesignNeedle", DesignUiAsset.Needle, .34f, .077f, .105f, .035f);
            DesignUiAssets.Art(parent, "DesignFabricScraps", DesignUiAsset.FabricScraps, .20f, .075f, .075f, .085f);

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

        private void ApplyDesignClipboard(Transform parent)
        {
            var board = parent.Find("Clipboard");
            if (!DesignUiAssets.TryApply(board.GetComponent<Image>(), DesignUiAsset.InspectionBoard)) return;
            board.localRotation = Quaternion.identity;
            board.Find("Clip").gameObject.SetActive(false);
            SetDesignRect((RectTransform)board, .026f, .365f, .296f, .37f);
            KeepDesignAspect(board);
            var paper = board.Find("OrderNote");
            paper.GetComponent<Image>().enabled = false;
            paper.GetComponent<Outline>().enabled = false;
            SetDesignRect((RectTransform)paper, .053f, .075f, .894f, .78f);
            SetDesignRect((RectTransform)paper.Find("NoteHeader"), .035f, .85f, .93f, .13f);
            paper.Find("NoteHeader").GetComponent<Text>().fontSize = 18;
            SetDesignRect((RectTransform)paper.Find("OrderPhoto"), .035f, .42f, .32f, .40f);
            SetDesignRect(noteTitle.rectTransform, .40f, .61f, .56f, .21f);
            noteTitle.fontSize = 18;
            var story = paper.Find("StoryLabel").GetComponent<Text>();
            SetDesignRect(story.rectTransform, .40f, .42f, .56f, .18f);
            story.fontSize = 15;
            SetDesignRect(noteBody.rectTransform, .035f, .26f, .93f, .14f);
            noteBody.fontSize = 13;
            SetDesignRect(steps.rectTransform, .035f, .01f, .93f, .23f);
            steps.fontSize = 13;
            // The landscape original has a shallow paper area. Keep the full letter
            // available on a separate, comfortably sized button below the clipboard.
            var read = paper.Find("ReadRequest");
            read.SetParent(parent, false);
            SetDesignRect((RectTransform)read, .045f, .286f, .26f, .042f);
            read.GetComponentInChildren<Text>().fontSize = 17;
            SetDesignRect((RectTransform)accept.transform, .045f, .228f, .119f, .048f);
            SetDesignRect((RectTransform)reject.transform, .177f, .228f, .128f, .048f);
        }

        private void ApplyDesignMonitor(Transform parent)
        {
            var monitor = parent.Find("DeskMonitor");
            if (!DesignUiAssets.TryApply(monitor.GetComponent<Image>(), DesignUiAsset.CctvMonitor)) return;
            // The supplied monitor includes its own stand, sticker and screen rim.
            parent.Find("MonitorStand").gameObject.SetActive(false);
            parent.Find("MonitorFoot").gameObject.SetActive(false);
            monitor.Find("MonitorSticker").gameObject.SetActive(false);
            monitor.Find("MonitorGlass").gameObject.SetActive(false);
            monitor.Find("PowerLight").gameObject.SetActive(false);
            SetDesignRect((RectTransform)monitor, .728f, .32f, .258f, .40f);
            KeepDesignAspect(monitor);
            for (int i = 0; i < 4; i++)
            {
                var feed = monitor.Find("DeskChannel" + i);
                SetDesignRect((RectTransform)feed, .079f + (i % 2) * .433f,
                    i < 2 ? .605f : .280f, .409f, .296f);
                feed.GetComponent<Outline>().enabled = false;
            }
            SetDesignRect((RectTransform)cctvButton.transform, .27f, -.10f, .56f, .10f);
            cctvButton.GetComponentInChildren<Text>().fontSize = 16;
        }

        private void ApplyDesignHud()
        {
            var day = safe.Find("DayCard");
            if (DesignUiAssets.TryApply(day.GetComponent<Image>(), DesignUiAsset.DayHud))
            {
                day.Find("Sun").gameObject.SetActive(false);
                KeepDesignAspect(day);
                SetDesignRect(clock.rectTransform, .34f, .18f, .61f, .64f);
                clock.fontSize = 20;
                clock.color = ShopUi.Ink;
            }
            var calm = safe.Find("CalmCard");
            designSanityMeter = DesignUiAssets.TryApply(calm.GetComponent<Image>(), DesignUiAsset.SanityHud);
            if (designSanityMeter)
            {
                KeepDesignAspect(calm);
                calm.Find("SanityTrack").gameObject.SetActive(false);
                SetDesignRect(sanity.rectTransform, .27f, .35f, .67f, .29f);
                sanity.fontSize = 15;
                sanity.color = ShopUi.Ink;
                sanity.alignment = TextAnchor.MiddleCenter;
                sanityFill.GetComponent<Outline>().enabled = false;
                sanity.transform.SetAsLastSibling();
            }
            var wallet = safe.Find("WalletCard");
            if (DesignUiAssets.TryApply(wallet.GetComponent<Image>(), DesignUiAsset.MoneyHud))
            {
                KeepDesignAspect(wallet);
                SetDesignRect(money.rectTransform, .29f, .22f, .65f, .58f);
                money.fontSize = 18;
            }
            var ledger = safe.Find("LedgerCard");
            if (DesignUiAssets.TryApply(ledger.GetComponent<Image>(), DesignUiAsset.DiamondHud))
            {
                // Decorative frame only: the project has no premium-currency system.
                KeepDesignAspect(ledger);
                SetDesignRect(orders.rectTransform, .20f, .13f, .60f, .75f);
                orders.fontSize = 12;
            }
        }

        private void UpdateSanityMeter(float fraction)
        {
            var fill = (RectTransform)sanityFill.transform;
            if (designSanityMeter)
            {
                fill.anchorMin = new Vector2(.265f, .35f);
                fill.anchorMax = new Vector2(.265f + .68f * Mathf.Clamp01(fraction), .63f);
            }
            else fill.anchorMax = new Vector2(.07f + .86f * Mathf.Clamp01(fraction), .395f);
        }

        private static void ApplyToolArt(Button button, DesignUiAsset asset)
        {
            var icon = DesignUiAssets.Art(button.transform, "DesignTool", asset, .02f, .09f, .20f, .82f);
            if (icon == null) return;
            var caption = button.GetComponentInChildren<Text>();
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
            button.GetComponentInChildren<Text>().enabled = false;
            button.GetComponent<Image>().color = new Color(.34f, .23f, .19f, .65f);
        }

        private static void KeepDesignAspect(Transform target)
        {
            var image = target.GetComponent<Image>();
            var fitter = target.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        }

        private static void SetDesignRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x + width, y + height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
