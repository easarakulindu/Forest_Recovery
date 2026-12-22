using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    public sealed class RangerCamera : MonoBehaviour
    {
        public Transform target;
        public RangerMotor ranger;
        public float distance = 7;
        public float yaw;
        public float pitch = 32;

        private const float MinPitch = -55f;
        private const float MaxPitch = 65f;
        private const float MouseSensitivity = 0.15f;
        private const float KeyboardOrbitSpeed = 100f;

        // First person for aiming: the camera sits at the ranger's eyes and the body is hidden.
        public bool firstPerson;
        private bool wasFirstPerson;
        private float thirdPersonPitch;
        private Renderer[] bodyRenderers;
        private UnityEngine.Rendering.ShadowCastingMode[] bodyShadows;

        private Vector3 smoothedFocus;
        private bool initialized;
        private bool lookSuppressed;

        private void LateUpdate()
        {
            if (target == null) return;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            bool released = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            if (released) lookSuppressed = true;
            if (mouse == null || !mouse.rightButton.isPressed) lookSuppressed = false;
            bool looking = !lookSuppressed && Application.isFocused && mouse != null && mouse.rightButton.isPressed;
            Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !looking;
            if (looking)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * MouseSensitivity;
                pitch -= delta.y * MouseSensitivity;
            }
            if (keyboard != null)
            {
                float orbitStep = KeyboardOrbitSpeed * Time.deltaTime;
                yaw += ((keyboard.rightArrowKey.isPressed ? 1 : 0) -
                    (keyboard.leftArrowKey.isPressed ? 1 : 0)) * orbitStep;
                pitch += ((keyboard.downArrowKey.isPressed ? 1 : 0) -
                    (keyboard.upArrowKey.isPressed ? 1 : 0)) * orbitStep;
            }

            if (firstPerson != wasFirstPerson) SwitchView();
            pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);
            if (firstPerson && ranger != null)
            {
                transform.SetPositionAndRotation(ranger.EyePosition + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * .15f,
                    Quaternion.Euler(pitch, yaw, 0f));
                smoothedFocus = target.position + Vector3.up * 1.25f;
                return;
            }
            float focusHeight = ranger != null && ranger.IsCrouching ? 0.8f : 1.25f;
            Vector3 focus = target.position + Vector3.up * focusHeight;
            smoothedFocus = initialized ? Vector3.Lerp(smoothedFocus, focus, 1 - Mathf.Exp(-14 * Time.deltaTime)) : focus;
            initialized = true;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 backward = rotation * Vector3.back;
            // Ranger uses Ignore Raycast; collectibles and foliage have no colliders.
            float length = distance;
            if (Physics.SphereCast(smoothedFocus, 0.2f, backward, out RaycastHit hit,
                distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                length = Mathf.Max(0.35f, hit.distance - 0.12f);
            transform.SetPositionAndRotation(smoothedFocus + backward * length, rotation);
        }

        private void SwitchView()
        {
            wasFirstPerson = firstPerson;
            if (bodyRenderers == null && ranger != null)
            {
                bodyRenderers = ranger.GetComponentsInChildren<Renderer>();
                bodyShadows = System.Array.ConvertAll(bodyRenderers, r => r.shadowCastingMode);
            }
            if (firstPerson)
            {
                thirdPersonPitch = pitch;
                pitch = 4f;
            }
            else pitch = thirdPersonPitch;
            if (bodyRenderers == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
                if (bodyRenderers[i] != null)
                    bodyRenderers[i].shadowCastingMode = firstPerson ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : bodyShadows[i];
        }

        public void SnapTo(float heading)
        {
            yaw = heading;
            pitch = 32f;
            thirdPersonPitch = 32f;
            initialized = false;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
