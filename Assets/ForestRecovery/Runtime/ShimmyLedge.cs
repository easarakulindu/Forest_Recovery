using UnityEngine;

namespace ForestRecovery
{
    // A handhold edge along a rock face, from start to end. The face points along the
    // ledge's forward axis (away from the rock). Optional exits are where the ranger
    // climbs off when shimmying past that end.
    public sealed class ShimmyLedge : MonoBehaviour
    {
        public Transform start;
        public Transform end;
        public Transform startExit;
        public Transform endExit;

        public Vector3 Outward
        {
            get
            {
                Vector3 outward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                return outward.sqrMagnitude > .001f ? outward.normalized : Vector3.back;
            }
        }

        public float Length => Vector3.Distance(start.position, end.position);
        public Vector3 PointAt(float t) => Vector3.Lerp(start.position, end.position, t);

        // Position along the ledge (0 to 1) closest to a point.
        public float Closest(Vector3 point)
        {
            Vector3 line = end.position - start.position;
            return Mathf.Clamp01(Vector3.Dot(point - start.position, line) / line.sqrMagnitude);
        }
    }
}
