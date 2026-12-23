using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class RangerMotor : MonoBehaviour
    {
        public Transform cameraTransform;
        public Transform body;
        // True once an animated character is attached: crouching is then drawn by its animation.
        public bool bodyAnimated;
        public float walkSpeed = 4.5f;
        public bool allowCrouch;
        public bool allowJump;
        public bool allowSprint;
        [Min(0.1f)] public float jumpHeight = 1.15f;
        public bool IsCrouching { get; private set; }
        public bool IsClimbing { get; private set; }
        // Carrying a heavy object: slower, upright, no jumping.
        public bool IsCarrying { get; set; }
        // Set by squeeze gaps and similar spaces that force a slow pace.
        public float SpeedScale { get; set; } = 1f;
        public Vector3 Velocity { get; private set; }
        private Vector3 launchVelocity;
        private bool launched;
        public bool Grounded => controller != null && controller.isGrounded;
        public Vector3 EyePosition => transform.position + Vector3.up * (IsCrouching ? 0.82f : 1.55f);
        public event Action<Vector3, float> MadeNoise;
        private CharacterController controller;
        private float fallSpeed;
        private float stepDistance;
        private float standingHeight;
        private Vector3 standingCenter;
        private Vector3 standingBodyScale;
        private bool crouchToggled;
        private readonly Collider[] clearance = new Collider[8];

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            standingHeight = controller.height;
            standingCenter = controller.center;
            standingBodyScale = body != null ? body.localScale : Vector3.one;
        }

        private void Update()
        {
            if (IsClimbing) return;
            Vector2 input = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            }
            // Ctrl toggles crouch: press once to crouch, again to stand.
            if (keyboard != null && (keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame))
                crouchToggled = !crouchToggled;
            if (IsCarrying) crouchToggled = false;
            if (allowCrouch) UpdateCrouch(crouchToggled);
            // Clamp prevents diagonal movement from being faster than straight movement.
            Vector3 direction = Vector3.ClampMagnitude(new Vector3(input.x, 0, input.y), 1);
            if (cameraTransform != null)
                direction = Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0) * direction;
            if (direction.sqrMagnitude > 0.001f && body != null)
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(direction), 14 * Time.deltaTime);

            const float gravity = 22f;
            bool wasGrounded = controller.isGrounded;
            if (wasGrounded && fallSpeed < 0) fallSpeed = -2;
            if (allowJump && !IsCarrying && wasGrounded && !IsCrouching && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                fallSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                MadeNoise?.Invoke(transform.position, 5f);
            }
            fallSpeed = Mathf.Max(fallSpeed - gravity * Time.deltaTime, -30);
            float speed = (IsCrouching ? walkSpeed * 0.48f : walkSpeed) * SpeedScale * (IsCarrying ? 0.6f : 1f);
            if (allowSprint && !IsCrouching && !IsCarrying && keyboard != null &&
                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
                speed *= 1.37f;
            Vector3 before = transform.position;
            // After a rope release the launch momentum carries the ranger, with limited air control.
            Vector3 horizontal = launched ? launchVelocity + direction * speed * .3f : direction * speed;
            CollisionFlags contact = controller.Move((horizontal + Vector3.up * fallSpeed) * Time.deltaTime);
            if (Time.deltaTime > 0f) Velocity = (transform.position - before) / Time.deltaTime;
            if (launched && controller.isGrounded && fallSpeed <= 0f) launched = false;
            if ((contact & CollisionFlags.Above) != 0 && fallSpeed > 0f) fallSpeed = 0f;
            if (allowJump && !wasGrounded && controller.isGrounded && fallSpeed < -5f)
                MadeNoise?.Invoke(transform.position, 7f);
            if (wasGrounded && !IsCrouching)
            {
                stepDistance += Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude;
                if (stepDistance >= 1.45f)
                {
                    stepDistance = 0f;
                    MadeNoise?.Invoke(transform.position, 4.5f);
                }
            }
        }

        // Sets the crouch toggle directly (used by scripted sequences and tests).
        public void SetCrouched(bool crouched) => crouchToggled = crouched;

        public void SetClimbing(bool climbing)
        {
            if (climbing)
            {
                crouchToggled = false;
                UpdateCrouch(false);
            }
            IsClimbing = climbing;
            fallSpeed = 0f;
            stepDistance = 0f;
        }

        public void FaceClimbSurface(Vector3 direction)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (body != null && horizontal.sqrMagnitude > 0.001f)
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(horizontal), 540f * Time.deltaTime);
        }

        public void HangAt(Vector3 point)
        {
            Vector3 before = transform.position;
            controller.Move(point - before);
            if (Time.deltaTime > 0f) Velocity = (transform.position - before) / Time.deltaTime;
        }

        public void Launch(Vector3 velocity)
        {
            launchVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            fallSpeed = velocity.y;
            launched = true;
        }

        public bool ClimbTowards(Vector3 point, float speed)
        {
            Vector3 delta = point - transform.position;
            controller.Move(Vector3.ClampMagnitude(delta, speed * Time.deltaTime));
            return (point - transform.position).sqrMagnitude <= 0.0064f;
        }

        // Moves without collision, for short scripted moves such as pulling up over a ledge.
        public bool GlideTowards(Vector3 point, float speed)
        {
            Vector3 before = transform.position;
            transform.position = Vector3.MoveTowards(before, point, speed * Time.deltaTime);
            Physics.SyncTransforms();
            if (Time.deltaTime > 0f) Velocity = (transform.position - before) / Time.deltaTime;
            return (point - transform.position).sqrMagnitude <= 0.0004f;
        }

        private void UpdateCrouch(bool requested)
        {
            if (requested == IsCrouching || (!requested && !CanStand())) return;

            IsCrouching = requested;
            float height = requested ? standingHeight * 0.58f : standingHeight;
            // Keep the bottom of the controller in the same place as its height changes.
            controller.height = height;
            controller.center = standingCenter + Vector3.up * ((height - standingHeight) * 0.5f);
            if (body != null && !bodyAnimated)
                body.localScale = Vector3.Scale(standingBodyScale, new Vector3(1f, requested ? 0.58f : 1f, 1f));
        }

        private bool CanStand()
        {
            float radius = controller.radius - controller.skinWidth;
            float feet = standingCenter.y - standingHeight * 0.5f;
            Vector3 lower = transform.TransformPoint(new Vector3(standingCenter.x, feet + controller.height - radius, standingCenter.z));
            Vector3 upper = lower + Vector3.up * (standingHeight - controller.height);
            int count = Physics.OverlapCapsuleNonAlloc(lower, upper, radius, clearance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == clearance.Length) return false;
            for (int i = 0; i < count; i++)
            {
                if (clearance[i].transform != transform && !clearance[i].transform.IsChildOf(transform))
                    return false;
            }
            return true;
        }

        public void ResetAt(Vector3 position, Quaternion rotation, bool crouched = false)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (body != null) body.rotation = rotation;
            fallSpeed = 0f;
            stepDistance = 0f;
            IsClimbing = false;
            SpeedScale = 1f;
            launched = false;
            Velocity = Vector3.zero;
            controller.enabled = true;
            crouchToggled = crouched;
            if (allowCrouch) UpdateCrouch(crouched);
        }
    }
}
