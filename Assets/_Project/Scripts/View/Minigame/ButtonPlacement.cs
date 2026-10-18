using UnityEngine;

namespace DollShop.View
{
    /// <summary>Pointer-independent placement and hold state. Coordinates are canvas-local units.</summary>
    public sealed class ButtonPlacement
    {
        private readonly Vector2[] targets;
        private readonly float radius, duration;
        private float hold, positionError;
        private int interruptions;
        public int Attached { get; private set; }
        public bool Snapped { get; private set; }
        public bool Holding { get; private set; }
        public bool Finished => Attached == targets.Length;
        public Vector2 Target => targets[Mathf.Min(Attached, targets.Length - 1)];
        public float HoldProgress => hold / duration;
        public float Progress => (Attached + HoldProgress) / targets.Length;
        public float Accuracy => Mathf.Clamp(100 - positionError / targets.Length * 15 - interruptions * 3, 0, 100);

        public ButtonPlacement(Vector2[] points, float snapRadius, float holdSeconds)
        {
            if (points == null || points.Length == 0 || snapRadius <= 0 || holdSeconds <= 0)
                throw new System.ArgumentException("Button placement needs targets, a radius and a hold duration.");
            targets = (Vector2[])points.Clone(); radius = snapRadius; duration = holdSeconds;
        }

        public bool Drop(Vector2 position)
        {
            if (Finished || Snapped || Vector2.Distance(position, Target) > radius) return false;
            positionError += Vector2.Distance(position, Target) / radius;
            Snapped = true; return true;
        }
        public bool Press(Vector2 position)
        {
            Holding = !Finished && Snapped && Vector2.Distance(position, Target) <= radius;
            return Holding;
        }
        public void MoveHeld(Vector2 position)
        { if (Holding && Vector2.Distance(position, Target) > radius) Release(); }
        public void Release()
        {
            if (!Holding) return;
            Holding = false;
            if (hold > 0) { hold *= .7f; interruptions++; }
        }
        public bool Advance(float seconds)
        {
            if (!Holding || Finished || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return false;
            hold = Mathf.Min(duration, hold + seconds);
            if (hold < duration) return false;
            Attached++; hold = 0; Holding = false; Snapped = false;
            return true;
        }
    }
}
