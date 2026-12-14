using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    // Jump at a rope to grab it automatically. Hold the direction of travel to build swing,
    // then press Space to let go with a forward and upward boost.
    public sealed class RangerRopeSwing : MonoBehaviour
    {
        public RangerMotor ranger;
        public SwingRope[] ropes;
        [Min(.1f)] public float grabReach = .9f;
        [Min(0f)] public float pump = 1.6f;
        [Min(0f)] public float releaseUpBoost = 4.5f;
        [Min(0f)] public float releaseForwardBoost = .5f;

        private const float Gravity = 22f;
        private const float HandHeight = 2f;
        private SwingRope rope;
        private float regrabDelay;

        public bool IsSwinging => rope != null;
        public SwingRope Current => rope;
        public Vector3 Hands => ranger.transform.position + Vector3.up * HandHeight;

        private void Update()
        {
            if (ranger == null || !ranger.isActiveAndEnabled) return;
            regrabDelay = Mathf.Max(0f, regrabDelay - Time.deltaTime);
            if (rope == null)
            {
                if (!ranger.Grounded && !ranger.IsClimbing && regrabDelay <= 0f) TryGrab();
                return;
            }
            Swing(Keyboard.current);
        }

        private void TryGrab()
        {
            if (ropes == null) return;
            Vector3 hands = Hands;
            foreach (var candidate in ropes)
            {
                if (candidate == null || candidate.pivot == null) continue;
                Vector3 top = candidate.pivot.position, end = candidate.End;
                if (hands.y > top.y - .5f || hands.y < end.y - .3f) continue;
                Vector3 line = end - top;
                float t = Mathf.Clamp01(Vector3.Dot(hands - top, line) / line.sqrMagnitude);
                if ((top + line * t - hands).sqrMagnitude > grabReach * grabReach) continue;

                rope = candidate;
                rope.Held = true;
                Vector3 axis = rope.SwingAxis;
                float offset = Mathf.Clamp(Vector3.Dot(hands - top, axis) / rope.length, -.95f, .95f);
                rope.Angle = Mathf.Asin(offset);
                // Carry the jump's momentum into the swing.
                Vector3 tangent = axis * Mathf.Cos(rope.Angle) + Vector3.up * Mathf.Sin(rope.Angle);
                rope.AngularSpeed = Vector3.Dot(ranger.Velocity, tangent) / rope.length;
                ranger.SetClimbing(true);
                return;
            }
        }

        private void Swing(Keyboard keyboard)
        {
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                Release(true);
                return;
            }

            float input = 0f;
            if (keyboard != null)
            {
                Vector3 move = new((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), 0,
                    (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                if (ranger.cameraTransform != null) move = Quaternion.Euler(0, ranger.cameraTransform.eulerAngles.y, 0) * move;
                input = Mathf.Clamp(Vector3.Dot(move, rope.SwingAxis), -1f, 1f);
            }

            float acceleration = -(Gravity / rope.length) * Mathf.Sin(rope.Angle) - .15f * rope.AngularSpeed;
            // Pumping only adds energy while already moving that way, like leaning into a real swing.
            if (Mathf.Abs(input) > .3f && rope.AngularSpeed * input > 0f && Mathf.Abs(rope.Angle) < .9f)
                acceleration += pump * Mathf.Sign(input);
            rope.AngularSpeed += acceleration * Time.deltaTime;
            rope.Angle = Mathf.Clamp(rope.Angle + rope.AngularSpeed * Time.deltaTime, -1.2f, 1.2f);

            ranger.HangAt(rope.End + Vector3.down * HandHeight);
            ranger.FaceClimbSurface(rope.SwingAxis * (Mathf.Abs(input) > .3f ? Mathf.Sign(input) : 1f));
        }

        private void Release(bool boost)
        {
            Vector3 axis = rope.SwingAxis;
            Vector3 tangent = axis * Mathf.Cos(rope.Angle) + Vector3.up * Mathf.Sin(rope.Angle);
            Vector3 velocity = tangent * (rope.AngularSpeed * rope.length);
            if (boost)
                velocity += Vector3.up * releaseUpBoost + axis * (Mathf.Sign(rope.AngularSpeed) * releaseForwardBoost);
            rope.Held = false;
            rope = null;
            regrabDelay = .45f;
            ranger.SetClimbing(false);
            ranger.Launch(velocity);
        }

        public void CancelSwing()
        {
            if (rope == null) return;
            rope.Held = false;
            rope = null;
            if (ranger != null) ranger.SetClimbing(false);
        }

        private void OnDisable() => CancelSwing();
    }
}
