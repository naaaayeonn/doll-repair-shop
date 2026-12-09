using UnityEngine;

namespace DollShop.View
{
    public enum CutFeedback { Ready, Cutting, TooSlow, TooFast, OffPath }

    /// <summary>Distance and elapsed input time determine quality; waiting never advances a cut.</summary>
    public sealed class CutTrace
    {
        private readonly SeamTrace path;
        private readonly float minimumSpeed, maximumSpeed;
        private Vector2 previous;
        private double timestamp;
        private bool held;
        private float traveled, badDistance;
        public float Progress => path.Progress;
        public float Speed { get; private set; }
        public float Accuracy => Mathf.Min(path.Accuracy, traveled <= 0 ? 100 : 100 * (1 - badDistance / traveled));
        public CutFeedback Feedback { get; private set; }

        public CutTrace(Vector2[] points, float tolerance, float minSpeed, float maxSpeed)
        {
            path = new SeamTrace(points, tolerance);
            minimumSpeed = minSpeed; maximumSpeed = maxSpeed;
        }
        public bool Begin(Vector2 point, double time)
        {
            held = path.TryBegin(point); previous = point; timestamp = time;
            Speed = 0; Feedback = CutFeedback.Ready; return held;
        }
        public bool Move(Vector2 point, double time)
        {
            if (!held || time <= timestamp) return false;
            float distance = Vector2.Distance(previous, point);
            Speed = distance / (float)(time - timestamp);
            previous = point; timestamp = time;
            if (distance < .1f) { Feedback = CutFeedback.TooSlow; return false; }
            bool onPath = path.Move(point);
            Feedback = !onPath ? CutFeedback.OffPath : Speed < minimumSpeed ? CutFeedback.TooSlow :
                Speed > maximumSpeed ? CutFeedback.TooFast : CutFeedback.Cutting;
            traveled += distance;
            if (Feedback != CutFeedback.Cutting) badDistance += distance;
            return onPath;
        }
        public void End() { held = false; path.End(); Speed = 0; }
    }
}
