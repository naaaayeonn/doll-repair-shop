using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DollShop.View
{
    public sealed class TouchInput : MonoBehaviour
    {
        [SerializeField] private float dragThresholdPx = 12, holdSeconds = .5f;
        public static event Action<Vector2> OnTap, OnDragBegin, OnDragEnd, OnHoldBegin, OnHoldEnd;
        public static event Action<Vector2,Vector2> OnDragMove;
        public static event Action<float> OnPinch;
        private bool pressed, dragging, holding, suppressUntilRelease;
        private Vector2 start, previous;
        private float startedAt, pinchDistance;
        private int finger;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents()
        { OnTap=null; OnDragBegin=null; OnDragEnd=null; OnHoldBegin=null; OnHoldEnd=null; OnDragMove=null; OnPinch=null; }
        private void Update()
        {
            var screen = Touchscreen.current; int count = 0, id = 0; Vector2 a = default, b = default;
            if (screen != null)
                foreach (var touch in screen.touches)
                    if (touch.press.isPressed)
                    { if (count == 0) { a = touch.position.ReadValue(); id = touch.touchId.ReadValue(); } else b = touch.position.ReadValue(); count++; }
            if (count >= 2)
            {
                Cancel(); suppressUntilRelease = true;
                float distance = Vector2.Distance(a,b);
                if (pinchDistance > 1) OnPinch?.Invoke(distance/pinchDistance);
                pinchDistance = distance; return;
            }
            pinchDistance = 0;
            if (count == 0 && Mouse.current != null && Mouse.current.leftButton.isPressed)
            { count = 1; a = Mouse.current.position.ReadValue(); id = -1; }
            if (count == 0)
            {
                if (pressed) { if (holding) OnHoldEnd?.Invoke(previous); else if (dragging) OnDragEnd?.Invoke(previous); else OnTap?.Invoke(previous); }
                pressed = dragging = holding = suppressUntilRelease = false; return;
            }
            if (suppressUntilRelease) return;
            if (!pressed) { pressed=true; start=previous=a; startedAt=Time.unscaledTime; finger=id; return; }
            if (id != finger) { Cancel(); suppressUntilRelease=true; return; }
            if (!dragging && (a-start).sqrMagnitude >= dragThresholdPx*dragThresholdPx)
            { if (holding) { OnHoldEnd?.Invoke(previous); holding=false; } dragging=true; OnDragBegin?.Invoke(start); }
            if (dragging && a != previous) OnDragMove?.Invoke(a,a-previous);
            else if (!dragging && !holding && Time.unscaledTime-startedAt >= holdSeconds) { holding=true; OnHoldBegin?.Invoke(a); }
            previous=a;
        }
        private void Cancel()
        { if (dragging) OnDragEnd?.Invoke(previous); if (holding) OnHoldEnd?.Invoke(previous); pressed=dragging=holding=false; }
        private void OnDisable() { Cancel(); pinchDistance=0; suppressUntilRelease=true; }
        private void OnApplicationFocus(bool focus) { if (!focus) OnDisable(); }
    }
}
