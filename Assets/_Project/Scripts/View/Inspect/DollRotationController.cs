using UnityEngine;

namespace DollShop.View
{
    /// <summary>Queued quarter turns around the fixed inspection stage axes.</summary>
    public sealed class DollRotationController : MonoBehaviour
    {
        private const int QueueCapacity = 16;
        private const float StepDuration = .18f;
        private readonly Vector2Int[] pending = new Vector2Int[QueueCapacity];
        private int first, count;
        private Vector3Int right = Vector3Int.right;
        private Vector3Int up = Vector3Int.up;
        private Vector3Int forward = new Vector3Int(0, 0, 1);
        private Quaternion start, target = Quaternion.identity;
        private float elapsed;
        private bool animating, locked;

        public bool IsLocked => locked;
        public bool IsRotating => animating || count > 0;
        public int PendingStepCount => count;

        public bool TryRotateStep(Vector2Int direction)
        {
            if (locked || !isActiveAndEnabled || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1)
                return false;
            if (count == QueueCapacity) return false;
            pending[(first + count) % QueueCapacity] = direction;
            count++;
            if (!animating) BeginNextStep();
            return true;
        }

        /// <summary>Discard pending turns and smoothly return to the exact initial orientation.</summary>
        public void ResetPose()
        {
            if (locked || !isActiveAndEnabled) return;
            first = count = 0;
            right = Vector3Int.right;
            up = Vector3Int.up;
            forward = new Vector3Int(0, 0, 1);
            BeginAnimation(Quaternion.identity);
        }

        /// <summary>Freeze rotation while a repair gesture or an input-blocking overlay owns input.</summary>
        public void SetLocked(bool value) => locked = value;

        private void BeginNextStep()
        {
            if (count == 0) return;
            Vector2Int direction = pending[first];
            first = (first + 1) % QueueCapacity;
            count--;
            right = QuarterTurn(right, direction);
            up = QuarterTurn(up, direction);
            forward = QuarterTurn(forward, direction);
            // Integer signed basis vectors have only 24 possible orientations. Rebuilding
            // the quaternion from this basis prevents repeated input from accumulating error.
            BeginAnimation(Quaternion.LookRotation((Vector3)forward, (Vector3)up));
        }

        private static Vector3Int QuarterTurn(Vector3Int vector, Vector2Int direction)
        {
            if (direction.x > 0) return new Vector3Int(-vector.z, vector.y, vector.x);
            if (direction.x < 0) return new Vector3Int(vector.z, vector.y, -vector.x);
            if (direction.y > 0) return new Vector3Int(vector.x, -vector.z, vector.y);
            return new Vector3Int(vector.x, vector.z, -vector.y);
        }

        private void BeginAnimation(Quaternion rotation)
        {
            start = transform.localRotation;
            target = rotation;
            elapsed = 0;
            animating = true;
        }

        private void Update()
        {
            if (locked || !animating) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / StepDuration);
            transform.localRotation = Quaternion.Slerp(start, target, t * t * (3 - 2 * t));
            if (t < 1) return;
            transform.localRotation = target;
            animating = false;
            BeginNextStep();
        }
    }
}
