using System.Collections;
using UnityEngine;

namespace ForestRecovery
{
    // The elephant companion: the ranger climbs on and rides out along a fixed path.
    // Legs, trunk, ears and tail are swung in code around their joints.
    public sealed class ElephantRide : MonoBehaviour
    {
        public Vector3 seat = new(0f, 2.35f, .2f);
        public Transform[] path;
        public float speed = 4f;
        public Transform[] legs;   // front left, front right, back left, back right
        public Transform[] ears;
        public Transform trunk;
        public Transform tail;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private Transform[] joints;
        private Quaternion[] rest;
        private float stride;

        private void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
            joints = new[] { legs[0], legs[1], legs[2], legs[3], ears[0], ears[1], trunk, tail };
            rest = System.Array.ConvertAll(joints, joint => joint.localRotation);
        }

        public void ResetRide()
        {
            stride = 0f;
            transform.SetPositionAndRotation(startPosition, startRotation);
        }

        public IEnumerator Ride(RangerMotor ranger)
        {
            var controller = ranger.GetComponent<CharacterController>();
            ranger.enabled = false;
            controller.enabled = false;

            // Climb up in an arc onto the saddle cloth.
            Vector3 from = ranger.transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                ranger.transform.position = Vector3.Lerp(from, transform.TransformPoint(seat), t)
                    + Vector3.up * Mathf.Sin(t * Mathf.PI) * .8f;
                yield return null;
            }

            foreach (Transform point in path)
            {
                Vector3 goal = point.position;
                goal.y = startPosition.y;
                while ((goal - transform.position).sqrMagnitude > .04f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(goal - transform.position), 70f * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
                    stride += Time.deltaTime * speed * 1.5f;
                    float bob = Mathf.Abs(Mathf.Sin(stride)) * .07f;
                    ranger.transform.position = transform.TransformPoint(seat) + Vector3.up * bob;
                    if (ranger.body != null) ranger.body.rotation = transform.rotation;
                    yield return null;
                }
            }
        }

        private void LateUpdate()
        {
            float walk = stride > 0f ? 17f : 0f;
            // Diagonal legs move together.
            for (int i = 0; i < 4; i++)
                Swing(i, transform.right, Mathf.Sin(stride + (i == 0 || i == 3 ? 0f : Mathf.PI)) * walk);
            float flap = Mathf.Sin(Time.time * 2.1f) * 9f;
            Swing(4, transform.up, flap);
            Swing(5, transform.up, -flap);
            Swing(6, transform.right, Mathf.Sin(Time.time * 1.3f) * 6f);
            Swing(7, transform.forward, Mathf.Sin(Time.time * 2.6f) * 12f);
        }

        // Rotates a joint about a world axis, whatever axes the imported model uses.
        private void Swing(int index, Vector3 worldAxis, float degrees)
        {
            Transform joint = joints[index];
            Vector3 axis = joint.parent.InverseTransformDirection(worldAxis);
            joint.localRotation = Quaternion.AngleAxis(degrees, axis) * rest[index];
        }
    }
}
