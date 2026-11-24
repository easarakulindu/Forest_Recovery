using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace ForestRecovery
{
    public enum WorksiteObjective { TakeKey, PhotographDamage, ReachExtraction, Complete }

    public sealed class WorksiteMission : MonoBehaviour
    {
        public RangerMotor ranger;
        public RangerCamera followCamera;
        public Camera missionCamera;
        public LoggingWorker[] workers;
        public Transform startPoint;
        public Transform checkpoint;
        public GameObject keyPickup;
        public Transform evidenceSubject;
        public Transform extraction;
        public UnityEvent onMissionCompleted = new UnityEvent();

        public WorksiteObjective Objective { get; private set; }
        public bool Detected { get; private set; }
        public bool CheckpointSaved { get; private set; }
        public float Alert { get; private set; }
        public bool RangerVisible { get; private set; }
        public Texture2D EvidencePhoto => photo;

        private const float InteractionRange = 2.0f;
        private const float PhotoRange = 13f;
        private WorksiteObjective savedObjective;
        private string feedback = "Follow the path. Hold Ctrl to duck under the low timber.";
        private Texture2D photo;
        private bool capturing;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle markerStyle;

        private void Start() => RestartMission();

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tKey.wasPressedThisFrame)
            {
                RestartMission();
                return;
            }
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                RetryCheckpoint();
                return;
            }
            if (Detected || Objective == WorksiteObjective.Complete) return;

            UpdateWorkers();
            if (Detected) return;

            if (Objective != WorksiteObjective.TakeKey && !CheckpointSaved && Near(checkpoint))
            {
                CheckpointSaved = true;
                savedObjective = Objective;
                feedback = "Checkpoint saved. R retries from here.";
            }
            if (keyboard == null) return;
            if (keyboard.eKey.wasPressedThisFrame) Interact();
            if (keyboard.fKey.wasPressedThisFrame) TakeEvidencePhoto();
        }

        private void UpdateWorkers()
        {
            Alert = 0f;
            RangerVisible = false;
            foreach (LoggingWorker worker in workers)
            {
                if (worker == null) continue;
                Detected |= worker.Tick(ranger, Time.deltaTime);
                Alert = Mathf.Max(Alert, worker.Suspicion);
                RangerVisible |= worker.HasLineOfSight;
            }
            if (Detected)
            {
                ranger.enabled = false;
                feedback = "A worker spotted you. R: retry from the last checkpoint.";
            }
        }

        private bool Near(Transform point) => (ranger.transform.position - point.position).sqrMagnitude
            <= InteractionRange * InteractionRange;

        private void Interact()
        {
            if (Objective == WorksiteObjective.TakeKey && Near(keyPickup.transform) && ClearFromRanger(keyPickup.transform.position))
            {
                Objective = WorksiteObjective.PhotographDamage;
                keyPickup.SetActive(false);
                feedback = "Key taken. The backup work station is unavailable. Photograph the damage.";
                return;
            }
            if (Near(extraction))
            {
                if (Objective == WorksiteObjective.ReachExtraction)
                {
                    Objective = WorksiteObjective.Complete;
                    ranger.enabled = false;
                    feedback = "Safe extraction. Key and evidence secured for reporting.";
                    onMissionCompleted.Invoke();
                }
                else
                {
                    feedback = "Extraction unlocks after you secure the key and evidence.";
                }
                return;
            }
            feedback = "Move to the marked key station or extraction point to interact.";
        }

        private void TakeEvidencePhoto()
        {
            if (Objective != WorksiteObjective.PhotographDamage)
            {
                feedback = Objective == WorksiteObjective.TakeKey
                    ? "Take the key before photographing the damage."
                    : "Evidence already recorded. Return to extraction.";
                return;
            }
            if (!CanFrameEvidence())
            {
                feedback = "Move closer and frame the EVIDENCE marker with a clear view.";
                return;
            }

            Objective = WorksiteObjective.ReachExtraction;
            feedback = "Evidence recorded. Return to extraction and press E.";
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !Application.isBatchMode)
                StartCoroutine(CapturePhoto());
        }

        private bool ClearFromRanger(Vector3 point) => !Physics.Linecast(ranger.EyePosition, point,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        public bool CanFrameEvidence()
        {
            Vector3 point = evidenceSubject.position;
            if ((ranger.EyePosition - point).sqrMagnitude > PhotoRange * PhotoRange || !ClearFromRanger(point))
                return false;
            Vector3 viewport = missionCamera.WorldToViewportPoint(point);
            return viewport.z > 0f && viewport.x > 0.23f && viewport.x < 0.77f
                && viewport.y > 0.2f && viewport.y < 0.84f
                && !Physics.Linecast(missionCamera.transform.position, point, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);
        }

        private IEnumerator CapturePhoto()
        {
            // Hide the HUD for the captured frame. The evidence is kept only in this mission.
            capturing = true;
            yield return new WaitForEndOfFrame();
            ReleasePhoto();
            photo = ScreenCapture.CaptureScreenshotAsTexture();
            capturing = false;
        }

        public void RestartMission()
        {
            CheckpointSaved = false;
            savedObjective = WorksiteObjective.TakeKey;
            RetryCheckpoint();
            feedback = "Follow the path. Hold Ctrl to duck under the low timber.";
        }

        public void RetryCheckpoint()
        {
            StopAllCoroutines();
            capturing = false;
            Objective = savedObjective;
            Detected = false;
            Alert = 0f;
            RangerVisible = false;
            if (Objective != WorksiteObjective.ReachExtraction) ReleasePhoto();
            keyPickup.SetActive(Objective == WorksiteObjective.TakeKey);
            Transform spawn = CheckpointSaved ? checkpoint : startPoint;
            ranger.ResetAt(spawn.position, spawn.rotation);
            ranger.enabled = true;
            followCamera.SnapTo(spawn.eulerAngles.y);
            foreach (LoggingWorker worker in workers)
                if (worker != null) worker.ResetPatrol();
            feedback = CheckpointSaved ? "Restored to the lookout checkpoint." : "Back at the start. Hold Ctrl to duck under the low timber.";
        }

        private void OnDestroy() => ReleasePhoto();

        private void ReleasePhoto()
        {
            if (photo == null) return;
            Destroy(photo);
            photo = null;
        }

        private string ObjectiveText()
        {
            switch (Objective)
            {
                case WorksiteObjective.TakeKey: return "1/3  Take the logging key  [E]";
                case WorksiteObjective.PhotographDamage: return "2/3  Frame and photograph the damage  [F]";
                case WorksiteObjective.ReachExtraction: return "3/3  Return to extraction  [E]";
                default: return "MISSION COMPLETE  /  Worksite recon";
            }
        }

        private void OnGUI()
        {
            if (capturing) return;
            EnsureGuiStyles();
            Matrix4x4 previous = GUI.matrix;
            Color previousColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 560f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            DrawRect(new Rect(16, 16, 408, 112), new Color(0.045f, 0.09f, 0.10f, 0.92f));
            GUI.Label(new Rect(30, 25, 380, 25), "WORKSITE RECON", titleStyle);
            GUI.Label(new Rect(30, 58, 380, 23), ObjectiveText(), bodyStyle);
            string status = RangerVisible ? "IN SIGHT" : ranger.IsCrouching ? "CROUCHED" : "UPRIGHT";
            GUI.Label(new Rect(30, 90, 140, 22), Detected ? "DETECTED" : status, bodyStyle);
            DrawRect(new Rect(167, 94, 237, 12), new Color(0.2f, 0.27f, 0.28f));
            DrawRect(new Rect(167, 94, 237 * Alert, 12), Color.Lerp(new Color(1f, 0.7f, 0.21f), new Color(1f, 0.21f, 0.13f), Alert));

            DrawRect(new Rect(w - 302, 16, 286, 90), new Color(0.045f, 0.09f, 0.10f, 0.92f));
            GUI.Label(new Rect(w - 288, 25, 266, 22), "WASD move  /  CTRL crouch", bodyStyle);
            GUI.Label(new Rect(w - 288, 49, 266, 22), "RMB or arrows look  /  E interact  /  F photo", bodyStyle);
            GUI.Label(new Rect(w - 288, 73, 266, 22), "R retry  /  T restart mission", bodyStyle);

            if (photo != null)
            {
                DrawRect(new Rect(w - 202, 118, 186, 125), new Color(0.045f, 0.09f, 0.10f, 0.92f));
                GUI.DrawTexture(new Rect(w - 195, 125, 172, 88), photo, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(w - 195, 215, 172, 20), "EVIDENCE SECURED", markerStyle);
            }

            if (!Detected && Objective != WorksiteObjective.Complete)
            {
                if (Objective == WorksiteObjective.TakeKey)
                    Marker(keyPickup.transform.position, "KEY  [E]", scale, w, h);
                else if (Objective == WorksiteObjective.PhotographDamage)
                    Marker(evidenceSubject.position, CanFrameEvidence() ? "EVIDENCE READY  [F]" : "EVIDENCE", scale, w, h);
                if (Objective != WorksiteObjective.TakeKey && !CheckpointSaved)
                    Marker(checkpoint.position + Vector3.up * 0.7f, "LOOKOUT CHECKPOINT", scale, w, h);
                if (Objective == WorksiteObjective.ReachExtraction)
                    Marker(extraction.position + Vector3.up * 0.7f, "EXTRACTION  [E]", scale, w, h);
            }

            DrawRect(new Rect(16, h - 70, w - 32, 54), new Color(0.045f, 0.09f, 0.10f, 0.92f));
            GUI.Label(new Rect(30, h - 54, w - 60, 27), feedback, bodyStyle);
            GUI.color = previousColor;
            GUI.matrix = previous;
        }

        private void Marker(Vector3 position, string label, float scale, float width, float height)
        {
            Vector3 screen = missionCamera.WorldToScreenPoint(position);
            if (screen.z <= 0f) return;
            float x = screen.x / scale;
            float y = height - screen.y / scale;
            if (x < 0f || x > width || y < 128f || y > height - 70f) return;
            x = Mathf.Clamp(x, 100f, width - 100f);
            DrawRect(new Rect(x - 96f, y - 22f, 192f, 22f), new Color(0.045f, 0.09f, 0.10f, 0.85f));
            GUI.Label(new Rect(x - 96f, y - 22f, 192f, 22f), label, markerStyle);
        }

        private void EnsureGuiStyles()
        {
            if (titleStyle != null) return;
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
            titleStyle = new GUIStyle(bodyStyle) { fontSize = 21, fontStyle = FontStyle.Bold };
            markerStyle = new GUIStyle(bodyStyle) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        private static void DrawRect(Rect position, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(position, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
