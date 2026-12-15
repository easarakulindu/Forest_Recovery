using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    // Drop or jump past a ledge to catch it. A / D shimmy along it (camera relative);
    // pushing past an end that has an exit climbs off there. SPACE or S lets go.
    public sealed class RangerLedgeShimmy : MonoBehaviour
    {
        public RangerMotor ranger;
        public ShimmyLedge[] ledges;
        [Min(.1f)] public float grabReach = 1f;
        [Min(.1f)] public float shimmySpeed = 1.3f;
        [Min(.1f)] public float wallGap = .6f;

        private const float HandHeight = 2f;
        private ShimmyLedge ledge;
        private float along;
        private float regrabDelay;
        private Vector3[] climbPath;
        private int climbStep;

        public bool IsHanging => ledge != null;
        public ShimmyLedge Current => ledge;
        public Vector3 Hands => ranger.transform.position + Vector3.up * HandHeight;

        private void Update()
        {
            if (ranger == null || !ranger.isActiveAndEnabled) return;
            regrabDelay = Mathf.Max(0f, regrabDelay - Time.deltaTime);
            if (ledge == null)
            {
                if (!ranger.Grounded && !ranger.IsClimbing && regrabDelay <= 0f && ranger.Velocity.y <= 0f) TryGrab();
                return;
            }
            if (climbPath != null) ClimbOff();
            else Hang(Keyboard.current);
        }

        private void TryGrab()
        {
            if (ledges == null) return;
            Vector3 hands = Hands;
            foreach (var candidate in ledges)
            {
                if (candidate == null || candidate.start == null || candidate.end == null) continue;
                float t = candidate.Closest(hands);
                Vector3 edge = candidate.PointAt(t);
                // Catch only while the hands are level with or just below the edge.
                if (hands.y > edge.y + .25f || hands.y < edge.y - .6f) continue;
                if (Vector3.ProjectOnPlane(hands - edge, Vector3.up).sqrMagnitude > grabReach * grabReach) continue;
                ledge = candidate;
                along = t;
                ranger.SetClimbing(true);
                return;
            }
        }

        private void Hang(Keyboard keyboard)
        {
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame))
            {
                LetGo();
                return;
            }
            Vector3 line = ledge.end.position - ledge.start.position;
            float input = 0f;
            if (keyboard != null)
            {
                Vector3 move = new((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), 0,
                    (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                if (ranger.cameraTransform != null) move = Quaternion.Euler(0, ranger.cameraTransform.eulerAngles.y, 0) * move;
                input = Vector3.Dot(move, line.normalized);
                if (Mathf.Abs(input) < .3f) input = 0f;
            }
            along = Mathf.Clamp01(along + Mathf.Sign(input) * (input != 0f ? shimmySpeed : 0f) * Time.deltaTime / line.magnitude);
            Transform exit = along >= 1f && input > 0f ? ledge.endExit : along <= 0f && input < 0f ? ledge.startExit : null;
            if (exit != null)
            {
                // Pull up over the edge, then step onto the exit.
                Vector3 top = ledge.PointAt(along) + Vector3.up * .15f;
                climbPath = new[] { top - ledge.Outward * .1f, exit.position };
                climbStep = 0;
                return;
            }
            ranger.HangAt(ledge.PointAt(along) + ledge.Outward * wallGap + Vector3.down * HandHeight);
            ranger.FaceClimbSurface(-ledge.Outward);
        }

        private void ClimbOff()
        {
            if (ranger.GlideTowards(climbPath[climbStep], 3.2f) && ++climbStep == climbPath.Length)
            {
                climbPath = null;
                ledge = null;
                ranger.SetClimbing(false);
            }
        }

        private void LetGo()
        {
            ledge = null;
            regrabDelay = .5f;
            ranger.SetClimbing(false);
        }

        public void CancelHang()
        {
            if (ledge == null) return;
            ledge = null;
            climbPath = null;
            if (ranger != null) ranger.SetClimbing(false);
        }

        private void OnDisable() => CancelHang();
    }
}
