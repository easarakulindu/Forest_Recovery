using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    public sealed class RangerTreeClimber : MonoBehaviour
    {
        public RangerMotor ranger;
        public ClimbableTree[] trees;
        [Min(0.1f)] public float climbSpeed = 3.2f;

        private enum ClimbPhase { Off, ReachTrunk, OnTrunk, Mantle, ReachTrunkFromPerch }

        private const float GrabDistance = 1.35f;
        private const float AirGrabHeight = 1.2f;
        private const float TransitionLimit = 2f;
        private ClimbableTree tree;
        private ClimbPhase phase;
        private Vector3 grabPoint;
        private float transitionTime;

        public ClimbableTree InteractiveTree
        {
            get
            {
                if (phase != ClimbPhase.Off || ranger == null || !ranger.isActiveAndEnabled || trees == null)
                    return null;

                ClimbableTree nearest = null;
                float bestDistance = GrabDistance * GrabDistance;
                Vector3 position = ranger.transform.position;
                foreach (ClimbableTree candidate in trees)
                {
                    if (candidate == null || !candidate.HasClimbRoute) continue;
                    if (ranger.Grounded && IsOnPerch(candidate)) return candidate;

                    Vector3 contact = GetGrabPoint(candidate, position, ranger.Grounded);
                    float distance = (position - contact).sqrMagnitude;
                    if (distance >= bestDistance || Mathf.Abs(position.y - contact.y) > 0.55f) continue;
                    bestDistance = distance;
                    nearest = candidate;
                }
                return nearest;
            }
        }

        public bool IsOnPerch(ClimbableTree candidate) => candidate != null && candidate.perch != null
            && (ranger.transform.position - candidate.perch.position).sqrMagnitude < 0.65f * 0.65f;

        private void Update()
        {
            if (ranger == null || !ranger.isActiveAndEnabled) return;
            Keyboard keyboard = Keyboard.current;
            if (phase == ClimbPhase.Off)
            {
                if (keyboard != null && keyboard.cKey.wasPressedThisFrame) TryGrab();
                return;
            }

            if (tree == null || !tree.HasClimbRoute || keyboard == null || keyboard.spaceKey.wasPressedThisFrame)
            {
                CancelClimb();
                return;
            }

            ranger.FaceClimbSurface(tree.foot.forward);
            switch (phase)
            {
                case ClimbPhase.ReachTrunk:
                    if (StepTransition(grabPoint)) SetPhase(ClimbPhase.OnTrunk);
                    break;
                case ClimbPhase.ReachTrunkFromPerch:
                    if (StepTransition(tree.trunkTop.position)) SetPhase(ClimbPhase.OnTrunk);
                    break;
                case ClimbPhase.OnTrunk:
                    MoveOnTrunk(keyboard);
                    break;
                case ClimbPhase.Mantle:
                    if (StepTransition(tree.perch.position)) CancelClimb();
                    break;
            }
        }

        private void TryGrab()
        {
            tree = InteractiveTree;
            if (tree == null) return;

            if (ranger.Grounded && IsOnPerch(tree))
                SetPhase(ClimbPhase.ReachTrunkFromPerch);
            else
            {
                grabPoint = GetGrabPoint(tree, ranger.transform.position, ranger.Grounded);
                SetPhase(ClimbPhase.ReachTrunk);
            }
            ranger.SetClimbing(true);
        }

        private void MoveOnTrunk(Keyboard keyboard)
        {
            bool up = keyboard.wKey.isPressed;
            bool down = keyboard.sKey.isPressed;
            if (up == down) return;

            if (up && ranger.ClimbTowards(tree.trunkTop.position, climbSpeed))
                SetPhase(ClimbPhase.Mantle);
            else if (down && ranger.ClimbTowards(tree.foot.position, climbSpeed))
                CancelClimb();
        }

        private bool StepTransition(Vector3 target)
        {
            if (ranger.ClimbTowards(target, climbSpeed)) return true;
            transitionTime += Time.deltaTime;
            if (transitionTime > TransitionLimit) CancelClimb();
            return false;
        }

        private static Vector3 GetGrabPoint(ClimbableTree candidate, Vector3 position, bool grounded)
        {
            Vector3 foot = candidate.foot.position;
            Vector3 top = candidate.trunkTop.position;
            if (grounded) return foot;
            float height = Mathf.Min(position.y, foot.y + AirGrabHeight);
            return Vector3.Lerp(foot, top, Mathf.InverseLerp(foot.y, top.y, height));
        }

        private void SetPhase(ClimbPhase next)
        {
            phase = next;
            transitionTime = 0f;
        }

        public void CancelClimb()
        {
            SetPhase(ClimbPhase.Off);
            tree = null;
            if (ranger != null) ranger.SetClimbing(false);
        }

        private void OnDisable()
        {
            if (phase != ClimbPhase.Off) CancelClimb();
        }
    }
}
