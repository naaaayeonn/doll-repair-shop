using UnityEngine;

namespace DollShop.View
{
    // Ordered checkpoints prevent holding still or jumping across a curved seam.
    public sealed class SeamTrace
    {
        private readonly Vector2[] points;
        private readonly float tolerance;
        private int next = 1;
        private bool held;
        private Vector2 previous;
        private float distance, errorDistance;
        public float Progress => (float)(next - 1) / (points.Length - 1);
        public float Accuracy => distance <= .01f ? 100 : Mathf.Clamp(100 * (1 - errorDistance / distance), 0, 100);
        public SeamTrace(Vector2[] points, float tolerance)
        {
            if (points == null || points.Length < 2) throw new System.ArgumentException("A seam needs at least two samples.");
            this.points = (Vector2[])points.Clone(); this.tolerance = Mathf.Max(1, tolerance);
        }
        public bool TryBegin(Vector2 point)
        {
            held = Vector2.Distance(point, points[Mathf.Max(0, next - 1)]) <= tolerance;
            previous = point; return held;
        }
        public void End() => held = false;
        public bool Move(Vector2 point)
        {
            if (!held || next >= points.Length) return false;
            float moved = Vector2.Distance(previous, point);
            if (moved < .1f) return true;
            distance += moved; bool valid = true;
            int samples = Mathf.Clamp(Mathf.CeilToInt(moved / (tolerance * .35f)), 1, 512);
            for (int i = 1; i <= samples; i++)
            {
                Vector2 p = Vector2.Lerp(previous, point, (float)i / samples);
                bool near = Vector2.Distance(p, points[Mathf.Max(0, next - 1)]) <= tolerance ||
                    (next < points.Length && Vector2.Distance(p, points[next]) <= tolerance);
                if (!near) { errorDistance += moved / samples; valid = false; continue; }
                // One input sample can cross several close checkpoints. Consume
                // each contiguous point so progress is not capped by event rate.
                while (next < points.Length && Vector2.Distance(p, points[next]) < tolerance * .42f) next++;
            }
            previous = point; return valid;
        }
    }
}
