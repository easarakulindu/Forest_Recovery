using System;
using UnityEngine;

namespace ForestRecovery
{
    public sealed class AnimalDistraction : MonoBehaviour
    {
        public Transform bird;
        public Transform roost;
        public Transform[] lures;
        [Min(0.1f)] public float flightSpeed = 13f;
        [Min(0.1f)] public float cooldownSeconds = 8f;

        public event Action<Vector3> CalledAtLure;
        public float Cooldown { get; private set; }
        public bool Busy => destination != null;
        private Transform destination;

        private void Update()
        {
            Cooldown = Mathf.Max(0f, Cooldown - Time.deltaTime);
            if (!Busy) return;
            Vector3 offset = destination.position - bird.position;
            Vector3 facing = Vector3.ProjectOnPlane(offset, Vector3.up);
            if (facing.sqrMagnitude > 0.01f) bird.rotation = Quaternion.LookRotation(facing);
            bird.position = Vector3.MoveTowards(bird.position, destination.position, flightSpeed * Time.deltaTime);
            if ((bird.position - destination.position).sqrMagnitude > 0.001f) return;
            if (destination != roost)
            {
                Transform lure = destination;
                destination = roost;
                CalledAtLure?.Invoke(lure.position);
            }
            else destination = null;
        }

        public bool Send(Transform lure, Vector3 rangerPosition)
        {
            if (lure == null || Busy || Cooldown > 0f || Array.IndexOf(lures, lure) < 0) return false;
            bird.position = rangerPosition + Vector3.up * 3f;
            destination = lure;
            Cooldown = cooldownSeconds;
            return true;
        }

        public void Recall()
        {
            destination = null;
            Cooldown = 0f;
            bird.position = roost.position;
        }

        public Transform AimAt(Camera camera, Vector3 rangerPosition, float range)
        {
            Transform chosen = null;
            float best = 0.34f * 0.34f;
            foreach (Transform lure in lures)
            {
                if (lure == null || (lure.position - rangerPosition).sqrMagnitude > range * range) continue;
                Vector3 frame = camera.WorldToViewportPoint(lure.position);
                if (frame.z <= 0f || frame.x < 0.05f || frame.x > 0.95f || frame.y < 0.05f || frame.y > 0.95f) continue;
                float distance = new Vector2(frame.x - 0.5f, (frame.y - 0.5f) * 0.6f).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                chosen = lure;
            }
            return chosen;
        }
    }
}
