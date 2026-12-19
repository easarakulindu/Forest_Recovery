using UnityEngine;
using UnityEngine.AI;

namespace ForestRecovery
{
    public enum WorkerState { Patrol, Suspicious, Investigate, Search, Return, Alerted }
    public enum WorkerSignal { Footstep, Animal, Radio, Equipment }

    public sealed class LoggingWorker : MonoBehaviour
    {
        public Transform[] waypoints;
        [Min(0.1f)] public float walkSpeed = 2.25f;
        [Min(0.1f)] public float viewDistance = 10f;
        [Range(1f, 180f)] public float viewAngle = 95f;
        [Min(0f)] public float pauseSeconds = .55f;
        [Min(0.1f)] public float detectionSeconds = 1.25f;
        [SerializeField] private Renderer statusLamp;

        public WorkerState State { get; private set; }
        public float Suspicion { get; private set; }
        public bool HasLineOfSight { get; private set; }
        public Vector3 LastSeen { get; private set; }
        public bool HasRadioReport { get; private set; }
        public WorkerSignal LastHeardSignal { get; private set; }
        public bool HasPlannedPath => corners.Length > 0;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 investigatePoint;
        private Vector3 pathTarget;
        private Vector3[] corners = System.Array.Empty<Vector3>();
        private NavMeshPath path;
        private int cornerIndex;
        private int nextWaypoint;
        private float stateTime;
        private float searchHeading;
        private float waiting;
        private float radioCooldown;
        private MaterialPropertyBlock lampColor;
        private Color lastLampColor;
        private RangerMotor ranger;
        private bool bumped;
        private const float BodyRadius = .3f;

        private void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
            path = new NavMeshPath();
            lampColor = new MaterialPropertyBlock();
            // A solid body so the ranger cannot walk through workers. It stays on the actor's
            // Ignore Raycast layer, so sight lines, the camera and other workers ignore it.
            if (GetComponent<Collider>() == null)
            {
                var body = gameObject.AddComponent<CapsuleCollider>();
                body.radius = BodyRadius;
                body.height = 1.8f;
                body.center = Vector3.up * .9f;
                var rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            ResetPatrol();
        }

        public void SetStatusLamp(Renderer lamp) => statusLamp = lamp;

        public void ResetPatrol()
        {
            bumped = false;
            transform.SetPositionAndRotation(startPosition, startRotation);
            nextWaypoint = 0;
            Suspicion = 0f;
            HasLineOfSight = false;
            HasRadioReport = false;
            radioCooldown = 0f;
            waiting = 0f;
            ChangeState(WorkerState.Patrol);
            RefreshLamp();
        }

        public void Hear(Vector3 source, float radius, WorkerSignal signal)
        {
            if (HasLineOfSight || State == WorkerState.Alerted || State == WorkerState.Suspicious) return;
            if ((source - transform.position).sqrMagnitude > radius * radius) return;
            if (State == WorkerState.Investigate && signal <= LastHeardSignal) return;
            LastHeardSignal = signal;
            investigatePoint = source;
            ChangeState(WorkerState.Investigate);
        }

        public bool Tick(RangerMotor ranger, float seconds, bool concealed = false)
        {
            HasRadioReport = false;
            this.ranger = ranger;
            radioCooldown = Mathf.Max(0f, radioCooldown - seconds);
            HasLineOfSight = !concealed && CanSee(ranger);
            if (bumped)
            {
                // Walking into the ranger gives them away, even inside a bush.
                bumped = false;
                LastSeen = ranger.transform.position;
                Face(LastSeen, 360f);
                Suspicion = 1f;
                HasRadioReport = true;
                radioCooldown = 5f;
                ChangeState(WorkerState.Alerted);
                RefreshLamp();
                return true;
            }
            if (HasLineOfSight)
            {
                LastSeen = ranger.transform.position;
                Face(LastSeen, 220f * seconds);
                float rate = ranger.IsCrouching ? 0.64f : 1f;
                Suspicion = Mathf.Clamp01(Suspicion + seconds * rate / detectionSeconds);
                if (Suspicion >= 0.55f && radioCooldown <= 0f)
                {
                    HasRadioReport = true;
                    radioCooldown = 5f;
                }
                if (State != WorkerState.Suspicious) ChangeState(WorkerState.Suspicious);
                if (Suspicion >= 1f) ChangeState(WorkerState.Alerted);
            }
            else
            {
                Suspicion = Mathf.MoveTowards(Suspicion, 0f, seconds * 0.42f);
                if (State == WorkerState.Suspicious)
                {
                    investigatePoint = LastSeen;
                    LastHeardSignal = WorkerSignal.Radio;
                    ChangeState(WorkerState.Investigate);
                }
                FollowRoute(seconds);
            }

            RefreshLamp();
            return State == WorkerState.Alerted;
        }

        // Chase movement: run straight at the goal chosen by the operation, which keeps goals on the
        // escape path, and hop over whatever obstacle top it reports as the height.
        internal void Chase(Vector3 goal, float speed, float height, float seconds)
        {
            if (State != WorkerState.Alerted)
            {
                ChangeState(WorkerState.Alerted);
                Suspicion = 1f;
                RefreshLamp();
            }
            Vector3 position = transform.position;
            Vector3 flat = Vector3.MoveTowards(new Vector3(position.x, 0f, position.z), new Vector3(goal.x, 0f, goal.z),
                speed * seconds);
            flat.y = Mathf.MoveTowards(position.y, height, 6f * seconds);
            Face(goal, 540f * seconds);
            transform.position = flat;
        }

        internal bool Catches(Vector3 player, Vector3 playerEye) =>
            FlatDistance(player) <= .77f && Mathf.Abs(player.y - transform.position.y) < 1.25f &&
            !Physics.Linecast(transform.position + Vector3.up * 1.22f, playerEye,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        internal void EndPursuit()
        {
            if (State != WorkerState.Alerted) return;
            Suspicion = 0f;
            ChangeState(WorkerState.Return);
            RefreshLamp();
        }

        private bool CanSee(RangerMotor ranger)
        {
            Vector3 eye = transform.position + Vector3.up * 1.55f;
            Vector3 offset = ranger.EyePosition - eye;
            float range = viewDistance * (ranger.IsCrouching ? 0.73f : 1f);
            if (offset.sqrMagnitude > range * range) return false;
            Vector3 flat = Vector3.ProjectOnPlane(offset, Vector3.up);
            if (Mathf.Abs(offset.y) > Mathf.Max(0.65f, flat.magnitude * 0.55f)) return false;
            if (flat.sqrMagnitude > 0.09f && Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f)
                return false;
            return !Physics.Linecast(eye, ranger.EyePosition, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void ChangeState(WorkerState next)
        {
            State = next;
            stateTime = 0f;
            corners = System.Array.Empty<Vector3>();
            cornerIndex = 0;
            pathTarget = new Vector3(float.PositiveInfinity, 0f, 0f);
        }

        private void FollowRoute(float seconds)
        {
            stateTime += seconds;
            switch (State)
            {
                case WorkerState.Investigate:
                    if (MoveTo(investigatePoint, walkSpeed * 1.45f, seconds) || stateTime >= 5f)
                    {
                        searchHeading = transform.eulerAngles.y;
                        ChangeState(WorkerState.Search);
                    }
                    break;
                case WorkerState.Search:
                    transform.rotation = Quaternion.Euler(0f, searchHeading + Mathf.Sin(stateTime * 3.4f) * 82f, 0f);
                    float searchTime = LastHeardSignal == WorkerSignal.Animal ? 4.8f : 2.3f;
                    if (stateTime >= searchTime) ChangeState(WorkerState.Return);
                    break;
                case WorkerState.Return:
                case WorkerState.Patrol:
                    Patrol(seconds);
                    break;
            }
        }

        private void Patrol(float seconds)
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                if (State == WorkerState.Return) ChangeState(WorkerState.Patrol);
                return;
            }
            if (waiting > 0f)
            {
                waiting -= seconds;
                // Keep looking ahead for most of the pause, then turn: the window to slip past behind.
                if (waiting < 1.5f) Face(waypoints[nextWaypoint].position, 120f * seconds);
                return;
            }
            Transform destination = waypoints[nextWaypoint];
            if (!MoveTo(destination.position, walkSpeed, seconds) && stateTime < 12f) return;
            nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
            ChangeState(WorkerState.Patrol);
            waiting = pauseSeconds;
        }

        private bool MoveTo(Vector3 destination, float speed, float seconds)
        {
            if ((destination - pathTarget).sqrMagnitude > 0.25f)
            {
                pathTarget = destination;
                corners = System.Array.Empty<Vector3>();
                cornerIndex = 0;
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit start, 1.4f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(destination, out NavMeshHit end, 3f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path))
                    corners = path.corners;
            }

            while (cornerIndex < corners.Length && FlatDistance(corners[cornerIndex]) <= 0.26f)
                cornerIndex++;
            if (corners.Length > 0 && cornerIndex == corners.Length) return true;
            Vector3 next = corners.Length > 0 ? corners[cornerIndex] : destination;
            Vector3 delta = Vector3.ProjectOnPlane(next - transform.position, Vector3.up);
            if (delta.sqrMagnitude <= 0.07f) return true;
            Face(next, 300f * seconds);
            if (Vector3.Angle(transform.forward, delta) > 45f) return false;
            float step = Mathf.Min(delta.magnitude, speed * seconds);
            if (BlockedByRanger(delta.normalized * step)) return false;
            if (!Physics.SphereCast(transform.position + Vector3.up * 0.63f, 0.20f, delta.normalized,
                out _, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                transform.position += delta.normalized * step;
            return false;
        }

        // Patrolling workers stop instead of passing through the ranger, and notice them.
        private bool BlockedByRanger(Vector3 move)
        {
            if (ranger == null || State == WorkerState.Alerted) return false;
            Vector3 toRanger = Vector3.ProjectOnPlane(ranger.transform.position - transform.position, Vector3.up);
            if (Mathf.Abs(ranger.transform.position.y - transform.position.y) > 1.6f) return false;
            float reach = BodyRadius + .45f;
            if (toRanger.magnitude > reach + move.magnitude || Vector3.Dot(toRanger, move) <= 0f) return false;
            bumped = true;
            return true;
        }

        private float FlatDistance(Vector3 point) => Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude;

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
                : State == WorkerState.Investigate && LastHeardSignal == WorkerSignal.Animal ? new Color(0.26f, 0.9f, 1f)
                : Color.Lerp(new Color(1f, 0.74f, 0.14f), new Color(1f, 0.14f, 0.1f), Suspicion);
            if (color == lastLampColor) return;
            lastLampColor = color;
            lampColor.SetColor("_BaseColor", color);
            statusLamp.SetPropertyBlock(lampColor);
        }
    }
}
