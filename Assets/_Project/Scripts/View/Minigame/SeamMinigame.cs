using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DollShop.View
{
    [RequireComponent(typeof(StitchPathGraphic))]
    public sealed class SeamMinigame : MinigameBase, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField, Min(4)] private float tolerance = 26;
        private StitchPathGraphic path;
        private SeamTrace trace;
        private int pointerId = int.MinValue, lastStitch;
        public event Action<float, float> OnProgress;
        public float Progress => trace?.Progress ?? 0;
        public Vector2[] PathPoints => path.Points;
        protected override void OnBegin()
        {
            path = GetComponent<StitchPathGraphic>();
            path.Generate(); trace = new SeamTrace(path.Points, tolerance);
            pointerId = int.MinValue; lastStitch = 0;
            path.Show(0, false); OnProgress?.Invoke(0, 100);
        }
        protected override void OnAbort() { pointerId = int.MinValue; }
        private void OnDisable() { pointerId = int.MinValue; trace?.End(); }
        public void OnPointerDown(PointerEventData data)
        {
            if (!isActiveAndEnabled || !IsActive || pointerId != int.MinValue || data.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var point)) return;
            if (trace.TryBegin(point)) { pointerId = data.pointerId; path.Show(trace.Progress, false); }
        }
        public void OnDrag(PointerEventData data)
        {
            if (!isActiveAndEnabled || !IsActive || data.pointerId != pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var point);
            bool valid = trace.Move(point); Accuracy = trace.Accuracy;
            path.Show(trace.Progress, !valid); OnProgress?.Invoke(trace.Progress, Accuracy);
            int stitch = (int)(trace.Progress * 24);
            if (stitch > lastStitch) { lastStitch = stitch; AudioService.Instance?.PlaySfx("stitch"); Haptics.Light(); }
            if (trace.Progress >= 1) { pointerId = int.MinValue; Complete(); }
        }
        public void OnPointerUp(PointerEventData data)
        { if (pointerId == data.pointerId) { pointerId = int.MinValue; trace.End(); } }
    }
}
