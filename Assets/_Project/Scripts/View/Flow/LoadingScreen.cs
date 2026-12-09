using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    /// <summary>Replace only VisualRoot (or Resources/W5LoadingVisual) when final loading art arrives.</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        public Transform VisualRoot { get; private set; }
        public float Progress { get; private set; }
        public event Action<float> OnProgress;
        private TextMeshProUGUI caption;
        private RectTransform fill;
        public void Initialize(ShopUi ui)
        {
            VisualRoot = ShopUi.Box("LoadingVisualRoot", transform, 0, 0, 1, 1);
            var prefab = Resources.Load<GameObject>("W5LoadingVisual");
            if (prefab != null) Instantiate(prefab, VisualRoot, false);
            caption = ui.Label("LoadingCaption", transform, "밤을 준비하고 있어요", .2f,.38f,.6f,.13f,28,ShopUi.Paper,TextAnchor.MiddleCenter);
            ui.Panel("LoadingTrack", transform,.3f,.3f,.4f,.014f,ShopUi.Wood);
            fill = (RectTransform)ui.Panel("LoadingProgress",transform,.3f,.3f,0,.014f,ShopUi.Sage).transform;
            gameObject.SetActive(false);
        }
        public void Show() { gameObject.SetActive(true); transform.SetAsLastSibling(); SetProgress(0); }
        public void Hide() => gameObject.SetActive(false);
        public void SetProgress(float value)
        {
            Progress = Mathf.Clamp01(value); fill.anchorMax = new Vector2(.3f + .4f * Progress,.314f);
            caption.text = $"밤을 준비하고 있어요  {Progress:P0}"; OnProgress?.Invoke(Progress);
        }
    }
}
