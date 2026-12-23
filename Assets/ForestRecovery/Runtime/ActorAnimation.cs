using UnityEngine;

namespace ForestRecovery
{
    // Drives a character's Animator from how fast its root actually moves, so walking, running and crouching
    // always match the movement code (the ranger and every worker use the same controller).
    [RequireComponent(typeof(Animator))]
    public sealed class ActorAnimation : MonoBehaviour
    {
        private const float WalkSpeed = 1.5f;
        private const float RunSpeed = 4.5f;
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int CrouchParameter = Animator.StringToHash("Crouch");

        private Animator animator;
        private Transform actor;
        private RangerMotor ranger;
        private WorksiteOperation operation;
        private Vector3 last;
        private float speed;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ranger = GetComponentInParent<RangerMotor>();
            actor = ranger != null ? ranger.transform : transform.parent;
            // The animation crouches the body, so the old squash of the whole body is switched off.
            if (ranger != null) ranger.bodyAnimated = true;
        }

        private void Start()
        {
            operation = FindAnyObjectByType<WorksiteOperation>();
            last = actor.position;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 moved = actor.position - last;
            last = actor.position;
            moved.y = 0f;
            float target = moved.magnitude / dt;
            // A teleport (retry, checkpoint) is not running.
            if (target > 25f || (ranger != null && !ranger.enabled && !Riding)) target = 0f;
            if (Riding) target = 0f;
            speed = Mathf.Lerp(speed, target, 1f - Mathf.Exp(-12f * dt));
            animator.SetFloat(SpeedParameter, speed);
            animator.SetBool(CrouchParameter, ranger != null && (ranger.IsCrouching || Riding));
            // Faster than the run cycle: play it faster rather than slide the feet.
            animator.speed = speed > RunSpeed ? Mathf.Min(speed / RunSpeed, 1.6f) : 1f;
        }

        private bool Riding => ranger != null && operation != null && operation.Riding;
    }
}
