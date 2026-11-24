using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class RangerMotor : MonoBehaviour
    {
        public Transform cameraTransform;
        public Transform body;
        public float walkSpeed = 4.5f;
        public bool allowCrouch;
        public bool IsCrouching { get; private set; }
        public bool Grounded => controller != null && controller.isGrounded;
        public Vector3 EyePosition => transform.position + Vector3.up * (IsCrouching ? 0.82f : 1.55f);
        private CharacterController controller;
        private float fallSpeed;
        private float standingHeight;
        private Vector3 standingCenter;
        private Vector3 standingBodyScale;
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
            Vector2 input = Vector2.zero;
            var keyboard = Keyboard.current;
            if (allowCrouch)
                UpdateCrouch(keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed));
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            }
            // Clamp prevents diagonal movement from being faster than straight movement.
            Vector3 direction = Vector3.ClampMagnitude(new Vector3(input.x, 0, input.y), 1);
            if (cameraTransform != null)
                direction = Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0) * direction;
            if (direction.sqrMagnitude > 0.001f && body != null)
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(direction), 14 * Time.deltaTime);

            if (controller.isGrounded && fallSpeed < 0) fallSpeed = -2;
            fallSpeed = Mathf.Max(fallSpeed - 22 * Time.deltaTime, -30);
            float speed = IsCrouching ? walkSpeed * 0.48f : walkSpeed;
            controller.Move((direction * speed + Vector3.up * fallSpeed) * Time.deltaTime);
        }

        private void UpdateCrouch(bool requested)
        {
            if (requested == IsCrouching || (!requested && !CanStand())) return;

            IsCrouching = requested;
            float height = requested ? standingHeight * 0.58f : standingHeight;
            // Keep the bottom of the controller in the same place as its height changes.
            controller.height = height;
            controller.center = standingCenter + Vector3.up * ((height - standingHeight) * 0.5f);
            if (body != null)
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

        public void ResetAt(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (body != null) body.rotation = rotation;
            fallSpeed = 0f;
            controller.enabled = true;
        }
    }
}
