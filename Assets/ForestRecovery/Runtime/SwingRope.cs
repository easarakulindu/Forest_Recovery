using UnityEngine;

namespace ForestRecovery
{
    // A hanging vine or rope. It swings in the vertical plane along the pivot's forward axis.
    public sealed class SwingRope : MonoBehaviour
    {
        public Transform pivot;
        public Transform ropeVisual;
        [Min(1f)] public float length = 6f;

        // Swing angle in radians: 0 hangs straight down, positive leans toward pivot.forward.
        public float Angle { get; set; }
        public float AngularSpeed { get; set; }
        public bool Held { get; set; }

        public Vector3 SwingAxis
        {
            get
            {
                Vector3 axis = Vector3.ProjectOnPlane(pivot.forward, Vector3.up);
                return axis.sqrMagnitude > .001f ? axis.normalized : Vector3.forward;
            }
        }

        public Vector3 EndAt(float angle) =>
            pivot.position + (SwingAxis * Mathf.Sin(angle) + Vector3.down * Mathf.Cos(angle)) * length;

        public Vector3 End => EndAt(Angle);

        private void Update()
        {
            if (Held) return;
            // A free rope settles back to hanging straight down.
            const float gravity = 22f;
            AngularSpeed += (-(gravity / length) * Mathf.Sin(Angle) - .8f * AngularSpeed) * Time.deltaTime;
            Angle += AngularSpeed * Time.deltaTime;
        }

        private void LateUpdate()
        {
            if (ropeVisual == null || pivot == null) return;
            Vector3 end = End;
            ropeVisual.position = (pivot.position + end) * .5f;
            ropeVisual.rotation = Quaternion.FromToRotation(Vector3.up, pivot.position - end);
            ropeVisual.localScale = new Vector3(.09f, length * .5f, .09f);
        }
    }
}
