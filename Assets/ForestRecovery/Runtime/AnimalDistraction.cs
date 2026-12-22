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

        [Header("Free aim (aim anywhere, the bird drops in from the sky)")]
        public bool freeAim;
        [Min(1f)] public float aimRange = 40f;
        [Min(1f)] public float callSeconds = 6f;
        [Min(.2f)] public float callInterval = 1.3f;
        [Min(0f)] public float hoverHeight = 1.6f;
        public Transform[] wings;

        public event Action<Vector3> CalledAtLure;
        public float Cooldown { get; private set; }
        public bool Busy => freeAim ? phase != Phase.Idle : destination != null;
        public bool Calling => phase == Phase.Calling;
        private Transform destination;

        private enum Phase { Idle, Arriving, Calling, Leaving }
        private Phase phase;
        private Vector3 spot, skyStart, skyExit;
        private float phaseTime, nextCall;
        private AudioSource voice;

        private void Awake()
        {
            if (!freeAim || bird == null) return;
            voice = bird.gameObject.AddComponent<AudioSource>();
            voice.clip = MakeChirp();
            voice.spatialBlend = 1f;
            voice.maxDistance = 45f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.volume = .55f;
            voice.playOnAwake = false;
        }

        // Three rising whistles, made in code so the bird needs no audio file.
        private static AudioClip MakeChirp()
        {
            const int rate = 22050;
            var samples = new float[(int)(rate * .75f)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate;
                float local = time % .25f;
                if (time > .72f || local > .17f) continue;
                float frequency = 2300f + local * 6500f;
                float envelope = Mathf.Sin(local / .17f * Mathf.PI);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * local) * envelope * .6f;
            }
            var clip = AudioClip.Create("Bird call", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Update()
        {
            if (freeAim)
            {
                UpdateFreeAim();
                return;
            }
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

        private void UpdateFreeAim()
        {
            float dt = Time.deltaTime;
            if (phase == Phase.Idle)
            {
                Cooldown = Mathf.Max(0f, Cooldown - dt);
                return;
            }
            phaseTime += dt;
            if (wings != null)
            {
                float flap = Mathf.Sin(Time.time * (phase == Phase.Calling ? 9f : 16f)) * 38f;
                for (int i = 0; i < wings.Length; i++)
                    if (wings[i] != null) wings[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * flap);
            }
            switch (phase)
            {
                case Phase.Arriving:
                    Fly(spot, flightSpeed);
                    if ((bird.position - spot).sqrMagnitude < .01f)
                    {
                        phase = Phase.Calling;
                        phaseTime = 0f;
                        nextCall = 0f;
                    }
                    break;
                case Phase.Calling:
                    bird.position = spot + Vector3.up * Mathf.Sin(phaseTime * 3.2f) * .14f;
                    if (phaseTime >= nextCall)
                    {
                        nextCall += callInterval;
                        if (voice != null) voice.Play();
                        CalledAtLure?.Invoke(spot);
                    }
                    if (phaseTime >= callSeconds)
                    {
                        phase = Phase.Leaving;
                        phaseTime = 0f;
                    }
                    break;
                case Phase.Leaving:
                    Fly(skyExit, flightSpeed * 1.1f);
                    if ((bird.position - skyExit).sqrMagnitude < .25f) Finish();
                    break;
            }
        }

        private void Fly(Vector3 to, float speed)
        {
            Vector3 facing = Vector3.ProjectOnPlane(to - bird.position, Vector3.up);
            if (facing.sqrMagnitude > .01f)
                bird.rotation = Quaternion.Slerp(bird.rotation, Quaternion.LookRotation(facing), 8f * Time.deltaTime);
            bird.position = Vector3.MoveTowards(bird.position, to, speed * Time.deltaTime);
        }

        private void Finish()
        {
            phase = Phase.Idle;
            Cooldown = cooldownSeconds;
            bird.position = roost.position;
        }

        public bool TryAim(Camera camera, Transform ranger, out Vector3 point) => TryAim(camera, ranger, out point, out _, out _);

        // The spot under the middle of the screen, if the bird can reach it. Also gives the ground point
        // and surface normal, where the aim marker goes.
        public bool TryAim(Camera camera, Transform ranger, out Vector3 point, out Vector3 ground, out Vector3 normal)
        {
            point = ground = default;
            normal = Vector3.up;
            var hits = Physics.RaycastAll(camera.ViewportPointToRay(new Vector3(.5f, .5f, 0f)), 150f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(ranger)) continue;
                Vector3 flat = Vector3.ProjectOnPlane(hit.point - ranger.position, Vector3.up);
                if (flat.sqrMagnitude > aimRange * aimRange) return false;
                point = hit.point + hit.normal * 1f + Vector3.up * hoverHeight;
                ground = hit.point;
                normal = hit.normal;
                return true;
            }
            return false;
        }

        private Transform aimMarker;
        private Material aimMaterial;

        // A pulsing ring on the surface where the bird would hover. Pass null to hide it.
        public void ShowAim(Vector3? ground, Vector3 normal, bool valid)
        {
            if (!ground.HasValue)
            {
                if (aimMarker != null) aimMarker.gameObject.SetActive(false);
                return;
            }
            if (aimMarker == null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Bird aim marker";
                Destroy(quad.GetComponent<Collider>());
                aimMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = MakeRing() };
                quad.GetComponent<Renderer>().sharedMaterial = aimMaterial;
                aimMarker = quad.transform;
            }
            aimMarker.gameObject.SetActive(true);
            aimMarker.position = ground.Value + normal * .04f;
            aimMarker.rotation = Quaternion.LookRotation(-normal);
            aimMarker.localScale = Vector3.one * (2.2f + Mathf.Sin(Time.time * 6f) * .15f);
            aimMaterial.color = valid ? new Color(.35f, 1f, .85f, .95f) : new Color(1f, .35f, .25f, .8f);
        }

        private static Texture2D MakeRing()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - .86f) / .09f);
                float fill = d < .8f ? .22f : 0f;
                float dot = d < .08f ? 1f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(ring, fill, dot)));
            }
            texture.Apply();
            return texture;
        }

        // Send the bird to hover at a spot: it drops in from the sky, calls for a while, then climbs away.
        public bool SendTo(Vector3 point, Vector3 rangerPosition)
        {
            if (!freeAim || Busy || Cooldown > 0f) return false;
            spot = point;
            Vector3 back = Vector3.ProjectOnPlane(rangerPosition - point, Vector3.up);
            if (back.sqrMagnitude < 1f) back = Vector3.back;
            back.Normalize();
            skyStart = point + back * 20f + Vector3.up * 26f;
            skyExit = point - back * 24f + Vector3.up * 30f;
            bird.position = skyStart;
            phase = Phase.Arriving;
            phaseTime = 0f;
            return true;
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
            phase = Phase.Idle;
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
