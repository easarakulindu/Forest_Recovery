using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    public sealed class RangerTreeClimber : MonoBehaviour
    {
        public RangerMotor ranger;
        public ClimbableTree[] trees;
        [Min(0.1f)] public float climbSpeed = 3.2f;

        private ClimbableTree tree;
        private int segment;
        private bool goingUp;
        private bool travelling;
        private float travelSeconds;

        public ClimbableTree InteractiveTree
        {
            get
            {
                if (travelling || !ranger.Grounded) return null;
                ClimbableTree nearest = null;
                float bestDistance = 1.55f * 1.55f;
                foreach (ClimbableTree candidate in trees)
                {
                    if (candidate == null) continue;
                    Transform marker = IsOnPerch(candidate) ? candidate.perch : candidate.foot;
                    float distance = (ranger.transform.position - marker.position).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        nearest = candidate;
                    }
                }
                return nearest;
            }
        }

        public bool IsOnPerch(ClimbableTree candidate) => candidate != null
            && (ranger.transform.position - candidate.perch.position).sqrMagnitude < 0.65f * 0.65f;

        private void Update()
        {
            if (!ranger.isActiveAndEnabled) return;
            if (travelling)
            {
                travelSeconds += Time.deltaTime;
                Transform next = segment == 0 ? (goingUp ? tree.foot : tree.perch)
                    : segment == 1 ? tree.railTop : (goingUp ? tree.perch : tree.foot);
                if (ranger.ClimbTowards(next.position, climbSpeed) && ++segment == 3) CancelClimb();
                else if (travelSeconds >= 5f) CancelClimb();
                return;
            }

            if (Keyboard.current == null || !Keyboard.current.cKey.wasPressedThisFrame) return;
            tree = InteractiveTree;
            if (tree == null) return;
            goingUp = !IsOnPerch(tree);
            segment = 0;
            travelSeconds = 0f;
            travelling = true;
            ranger.SetClimbing(true);
        }

        public void CancelClimb()
        {
            travelling = false;
            ranger.SetClimbing(false);
        }
    }
}
