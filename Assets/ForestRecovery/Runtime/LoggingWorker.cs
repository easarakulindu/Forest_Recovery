using UnityEngine;

namespace ForestRecovery
{
    public enum WorkerState { Patrol, Investigate, Search, Return }

    public sealed class LoggingWorker : MonoBehaviour
    {
        public Transform[] waypoints;
        [Min(0.1f)] public float walkSpeed = 2.25f;
        [Min(0.1f)] public float viewDistance = 9f;
        [Range(1f, 180f)] public float viewAngle = 85f;
        [Min(0.1f)] public float detectionSeconds = 1.25f;
        [SerializeField] private Renderer statusLamp;

        public WorkerState State { get; private set; }
        public float Suspicion { get; private set; }
        public bool HasLineOfSight { get; private set; }

        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 lastSeen;
        private int nextWaypoint;
        private float stateTime;
        private float searchHeading;
        private MaterialPropertyBlock lampColor;

        private void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
            lampColor = new MaterialPropertyBlock();
            ResetPatrol();
        }

        public void SetStatusLamp(Renderer lamp) => statusLamp = lamp;

        public void ResetPatrol()
        {
            transform.SetPositionAndRotation(startPosition, startRotation);
            nextWaypoint = 0;
            State = WorkerState.Patrol;
            Suspicion = 0f;
            HasLineOfSight = false;
            stateTime = 0f;
            RefreshLamp();
        }

        // The mission ticks all workers together. Retry and completion can stop them in one place.
        public bool Tick(RangerMotor ranger, float seconds)
        {
            HasLineOfSight = CanSee(ranger);
            if (HasLineOfSight)
            {
                lastSeen = ranger.transform.position;
                Face(lastSeen, 210f * seconds);
                float rate = ranger.IsCrouching ? 0.65f : 1f;
                Suspicion = Mathf.Clamp01(Suspicion + seconds * rate / detectionSeconds);
                State = WorkerState.Investigate;
                stateTime = 0f;
            }
            else
            {
                Suspicion = Mathf.MoveTowards(Suspicion, 0f, seconds * 0.55f);
                FollowRoute(seconds);
            }

            RefreshLamp();
            return Suspicion >= 1f;
        }

        private bool CanSee(RangerMotor ranger)
        {
            Vector3 eye = transform.position + Vector3.up * 1.55f;
            Vector3 offset = ranger.EyePosition - eye;
            float range = viewDistance * (ranger.IsCrouching ? 0.68f : 1f);
            if (offset.sqrMagnitude > range * range) return false;

            Vector3 flat = Vector3.ProjectOnPlane(offset, Vector3.up);
            if (flat.sqrMagnitude > 0.09f && Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f)
                return false;

            return !Physics.Linecast(eye, ranger.EyePosition, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        private void FollowRoute(float seconds)
        {
            stateTime += seconds;
            if (State == WorkerState.Investigate)
            {
                // Investigate from the authored path so a sighting never strands a worker behind cover.
                Face(lastSeen, 210f * seconds);
                if (stateTime >= 1.4f)
                {
                    searchHeading = transform.eulerAngles.y;
                    State = WorkerState.Search;
                    stateTime = 0f;
                }
                return;
            }

            if (State == WorkerState.Search)
            {
                transform.rotation = Quaternion.Euler(0f, searchHeading + Mathf.Sin(stateTime * 5f) * 55f, 0f);
                if (stateTime >= 1.8f) State = WorkerState.Return;
                return;
            }

            if (waypoints == null || waypoints.Length == 0) return;
            Transform point = waypoints[nextWaypoint];
            if (point == null || MoveTowards(point.position, seconds))
            {
                if (State == WorkerState.Return)
                {
                    State = WorkerState.Patrol;
                    stateTime = 0f;
                }
                nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
            }
        }

        private bool MoveTowards(Vector3 destination, float seconds)
        {
            destination.y = transform.position.y;
            Vector3 delta = destination - transform.position;
            if (delta.sqrMagnitude <= 0.06f) return true;

            Face(destination, 320f * seconds);
            if (Vector3.Angle(transform.forward, delta) > 35f) return false;

            float step = Mathf.Min(delta.magnitude, walkSpeed * seconds);
            if (!Physics.SphereCast(transform.position + Vector3.up * 0.65f, 0.23f, delta.normalized,
                out _, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                transform.position += delta.normalized * step;
            }
            return false;
        }

        private void Face(Vector3 point, float degrees)
        {
            Vector3 delta = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (delta.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), degrees);
        }

        private void RefreshLamp()
        {
            if (statusLamp == null) return;
            Color color = State == WorkerState.Patrol ? new Color(0.52f, 1f, 0.65f)
                : Color.Lerp(new Color(1f, 0.74f, 0.14f), new Color(1f, 0.14f, 0.1f), Suspicion);
            lampColor.SetColor("_BaseColor", color);
            statusLamp.SetPropertyBlock(lampColor);
        }
    }
}
