using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestRecovery
{
    public sealed class WorksiteOperation : MonoBehaviour
    {
        public enum ActionKind { Photo, Take, ShutDown, Cross, Record, Extract, Read, Escape, Carry, Reach }

        [Serializable]
        public sealed class Task
        {
            public int phase;
            public ActionKind action;
            public string label;
            public Transform target;
            public Transform checkpoint;
            public LoggingWorker responder;
            public Transform alternateTarget;
            public Transform alternateCheckpoint;
            public GameObject equipmentIndicator;
        }

        [Serializable]
        public sealed class Gate
        {
            public GameObject barrier;
            public int opensAfter;
        }

        public WorksiteMission mission;
        public Task[] tasks;
        public BoxCollider[] bushes;
        public Transform generatorSwitch;
        public Light yardLamp;
        public LoggingWorker generatorResponder;
        public Transform rain;
        public AudioSource meetingAudio;
        public Transform[] conveyorRollers;
        public GameObject[] statusLights;
        public Gate[] gates = Array.Empty<Gate>();
        public bool startConcealed;
        public AudioSource alarm;
        public Light[] alarmLights = Array.Empty<Light>();
        public Transform[] escapeWaypoints = Array.Empty<Transform>();
        public BoxCollider[] squeezes = Array.Empty<BoxCollider>();
        public string title = "RAINY WORKSITE";

        private const string Statement = "Site manager: Use the forged permit. Load the protected-plot timber tonight.";
        private const string Response = "Dispatch lead: I will change the dispatch record.";
        private readonly Texture2D[] photographs = new Texture2D[8];

        public float RecordingDuration => meetingAudio != null && meetingAudio.clip != null
            ? Mathf.Max(4f, meetingAudio.clip.length) : 4f;
        private int next;
        private int saved;
        private float recording;
        private float disturbance;
        private bool generatorOff;
        private bool savedGeneratorOff;
        private bool conveyorOff;
        private bool savedConveyorOff;
        private Transform safePoint;
        private float pursuitTime;
        private int escapeLeg;
        private Transform carried;
        private Transform carriedParent;
        private Vector3 carriedStart;
        private Quaternion carriedStartRotation;
        private int phaseCount;
        private int photoTotal;

        public int CompletedTasks => next;
        public int PhotoCount { get; private set; }
        public Texture2D LatestPhoto => PhotoCount == 0 ? null : photographs[PhotoCount - 1];
        public bool Finished => next == tasks.Length;
        public Task Current => Finished ? null : tasks[next];
        public bool ConveyorOff => conveyorOff;
        public bool GeneratorOff => generatorOff;
        public bool CanShutDownGenerator => generatorSwitch != null && Current != null && Current.phase == 2 && !generatorOff;
        public bool Concealed { get; private set; }
        public bool HasCheckpoint => safePoint != null;
        public bool ChaseActive => Current != null && Current.action == ActionKind.Escape;
        public Transform ObjectiveTarget => ChaseActive && escapeLeg < escapeWaypoints.Length
            ? escapeWaypoints[escapeLeg] : Current?.target;
        public float LocalAlert => Mathf.Clamp01(disturbance / 12f) * .35f;
        public string Objective => Finished ? "MISSION COMPLETE  /  Evidence reported"
            : ChaseActive ? $"CAMP ALERT  /  Reach the next exit ({Mathf.CeilToInt(DistanceTo(ObjectiveTarget))} m)"
            : $"PHASE {Current.phase}/{PhaseCount}   {Current.label}   ({Mathf.CeilToInt(DistanceTo(ObjectiveTarget))} m)";
        public bool Carrying => carried != null && carried.parent == mission.ranger.transform;

        private int PhaseCount
        {
            get
            {
                if (phaseCount == 0) foreach (var task in tasks) phaseCount = Mathf.Max(phaseCount, task.phase);
                return phaseCount;
            }
        }

        private int PhotoTotal
        {
            get
            {
                if (photoTotal == 0) foreach (var task in tasks) if (task.action == ActionKind.Photo) photoTotal++;
                return photoTotal;
            }
        }
        public string Hint => Finished ? (startConcealed ? "Photos, both files, the plan and the recording have been reported."
                : "Three photos, forged permits and meeting recording filed.")
            : ChaseActive ? "Hold Shift to sprint. Follow the escape markers."
            : recording > 0f && Current.action == ActionKind.Record
                ? $"{Mathf.CeilToInt(RecordingDuration - recording)}s  /  {(recording < 3.85f ? Statement : Response)}"
                : Current.action == ActionKind.Record ? "Stay near the meeting window and hold E to record."
                : Carrying ? "Carrying the stone: you move slowly and cannot crouch or jump."
                : Concealed ? "Concealed in foliage. Stay crouched."
                : Current.phase == 1 && next == 0 ? "Climb the lookout trunk with C and W, or circle the screen on the ground."
                : "";

        private float DistanceTo(Transform target)
        {
            float distance = Vector3.Distance(mission.ranger.transform.position, target.position);
            return Current.alternateTarget == null ? distance
                : Mathf.Min(distance, Vector3.Distance(mission.ranger.transform.position, Current.alternateTarget.position));
        }

        public void UpdateCover()
        {
            Concealed = false;
            mission.ranger.SpeedScale = InSqueeze() ? .42f : 1f;
            if (!mission.ranger.IsCrouching) return;
            Vector3 position = mission.ranger.transform.position + Vector3.up * .4f;
            foreach (var bush in bushes)
            {
                if (!bush.bounds.Contains(position)) continue;
                Concealed = true;
                return;
            }
        }

        private bool InSqueeze()
        {
            Vector3 position = mission.ranger.transform.position + Vector3.up * .6f;
            foreach (var squeeze in squeezes)
                if (squeeze != null && squeeze.bounds.Contains(position)) return true;
            return false;
        }

        public void HandleInput(Keyboard keyboard)
        {
            disturbance = Mathf.Max(0f, disturbance - Time.deltaTime);
            if (Finished) return;
            Task task = Current;
            if (ChaseActive)
            {
                if (!Reachable(ObjectiveTarget, 1.55f)) return;
                if (escapeLeg < escapeWaypoints.Length)
                {
                    escapeLeg++;
                    mission.SetFeedback("Keep moving to the next exit.");
                }
                else CompleteTask(task, task.checkpoint);
                return;
            }
            if (task.action == ActionKind.Reach)
            {
                // Section transitions complete on arrival; no key press.
                if (Reachable(task.target, 3f)) CompleteTask(task, task.checkpoint);
                return;
            }
            if (keyboard == null) return;
            if (task.action == ActionKind.Record)
            {
                if (!keyboard.eKey.isPressed || !Reachable(task.target))
                {
                    StopRecording();
                    return;
                }

                if (recording <= 0f && meetingAudio != null) meetingAudio.Play();
                recording += Time.deltaTime;
                if (recording >= RecordingDuration) CompleteTask(task, task.checkpoint);
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame && CanShutDownGenerator && Reachable(generatorSwitch))
            {
                generatorOff = true;
                RefreshEquipment();
                RaiseSearch(generatorResponder, generatorSwitch);
                mission.SetFeedback("Generator switched off. A worker is coming to check.");
                return;
            }

            if (task.action == ActionKind.Photo)
            {
                if (!keyboard.fKey.wasPressedThisFrame) return;
                if (!mission.CanFrameEvidence(task.target))
                {
                    mission.SetFeedback("Center the evidence marker in your camera with a clear view.");
                    return;
                }

                PhotoCount++;
                mission.CaptureOperationPhoto(Mathf.Min(PhotoCount, photographs.Length) - 1);
                CompleteTask(task, task.checkpoint);
                return;
            }

            if (!keyboard.eKey.wasPressedThisFrame) return;
            if (Reachable(task.target)) CompleteTask(task, task.checkpoint);
            else if (Reachable(task.alternateTarget)) CompleteTask(task, task.alternateCheckpoint);
        }

        private bool Reachable(Transform target, float radius = 2.5f) =>
            target != null && (mission.ranger.transform.position - target.position).sqrMagnitude < radius * radius
                && mission.ClearFromRanger(target.position);

        private void CompleteTask(Task task, Transform checkpoint)
        {
            if (task.action == ActionKind.Carry) PickUp(task.target);
            if (task.action == ActionKind.ShutDown)
            {
                if (carried != null) Drop(task.target.position);
                if (task.equipmentIndicator == null) conveyorOff = true;
                RefreshEquipment();
            }

            next++;
            if (task.action == ActionKind.Escape)
                foreach (var worker in mission.workers)
                    if (worker != null) worker.EndPursuit();
            if (task.responder != null) RaiseSearch(task.responder, task.target);
            StopRecording();
            RefreshProgress();
            if (checkpoint != null)
            {
                saved = next;
                safePoint = checkpoint;
                savedConveyorOff = conveyorOff;
                savedGeneratorOff = generatorOff;
                mission.SetFeedback("Checkpoint saved. Follow the next objective marker.");
            }
            else if (task.action == ActionKind.Photo)
                mission.SetFeedback($"Photo secured ({PhotoCount}/{PhotoTotal}).");
            else if (task.action == ActionKind.Carry)
                mission.SetFeedback("Stone lifted. Carry it to the conveyor.");
            else
                mission.SetFeedback(task.responder != null
                    ? "Objective secured. Someone is coming to investigate."
                    : "Objective secured. Follow the next marker.");

            if (ChaseActive) mission.SetFeedback("The camp has spotted you! Take the marked escape route.");
            if (Finished) mission.EndOperation();
        }

        private void RaiseSearch(LoggingWorker responder, Transform location)
        {
            if (responder != null) StartCoroutine(Investigate(responder, location.position));
            disturbance = 12f;
        }

        private static IEnumerator Investigate(LoggingWorker worker, Vector3 position)
        {
            yield return new WaitForSeconds(1.2f);
            position.y = 0f;
            worker.Hear(position, float.PositiveInfinity, WorkerSignal.Equipment);
        }

        public Transform Restore(bool restart)
        {
            StopAllCoroutines();
            StopRecording();
            if (restart)
            {
                saved = 0;
                safePoint = null;
                savedGeneratorOff = false;
                savedConveyorOff = false;
            }

            next = saved;
            PhotoCount = 0;
            for (int index = 0; index < next; index++)
                if (tasks[index].action == ActionKind.Photo) PhotoCount++;
            for (int index = Mathf.Min(PhotoCount, photographs.Length); index < photographs.Length; index++) StorePhoto(index, null);
            RestoreCarry();
            pursuitTime = 0f;
            escapeLeg = 0;
            conveyorOff = savedConveyorOff;
            generatorOff = savedGeneratorOff;
            disturbance = 0f;
            Concealed = false;
            RefreshEquipment();
            RefreshProgress();
            return safePoint != null ? safePoint : mission.startPoint;
        }

        private void RefreshProgress()
        {
            for (int index = 0; index < tasks.Length; index++)
            {
                var task = tasks[index];
                if (task.action == ActionKind.Take) task.target.gameObject.SetActive(index >= next);
                if (task.equipmentIndicator != null) task.equipmentIndicator.SetActive(index >= next);
            }
            foreach (var gate in gates) gate.barrier.SetActive(next < gate.opensAfter);
            foreach (var light in alarmLights) light.enabled = ChaseActive;
            mission.ranger.allowSprint = ChaseActive;
            if (alarm == null || ChaseActive == alarm.isPlaying) return;
            if (ChaseActive) alarm.Play();
            else alarm.Stop();
        }

        private void PickUp(Transform item)
        {
            if (carried == null)
            {
                carriedParent = item.parent;
                carriedStart = item.position;
                carriedStartRotation = item.rotation;
            }
            carried = item;
            item.SetParent(mission.ranger.transform, true);
            item.localPosition = new Vector3(0f, 2.25f, .1f);
            mission.ranger.IsCarrying = true;
        }

        private void Drop(Vector3 position)
        {
            carried.SetParent(carriedParent, true);
            carried.position = position;
            mission.ranger.IsCarrying = false;
        }

        // Puts a carried object where the restored task index expects it.
        private void RestoreCarry()
        {
            int carryIndex = Array.FindIndex(tasks, task => task.action == ActionKind.Carry);
            if (carryIndex < 0) return;
            Transform item = tasks[carryIndex].target;
            if (carried == null)
            {
                carried = item;
                carriedParent = item.parent;
                carriedStart = item.position;
                carriedStartRotation = item.rotation;
            }
            mission.ranger.IsCarrying = false;
            item.SetParent(carriedParent, true);
            int dropIndex = Array.FindIndex(tasks, carryIndex + 1, task => task.action == ActionKind.ShutDown);
            if (next <= carryIndex) item.SetPositionAndRotation(carriedStart, carriedStartRotation);
            else if (dropIndex >= 0 && next > dropIndex) item.position = tasks[dropIndex].target.position;
            else PickUp(item);
        }

        internal bool UpdatePursuit(float seconds)
        {
            pursuitTime += seconds;
            bool caught = false;
            var player = mission.ranger.transform.position;
            for (int i = 0; i < mission.workers.Length; i++)
            {
                var worker = mission.workers[i];
                if (worker == null) continue;
                caught |= worker.Pursue(player, mission.ranger.EyePosition, seconds, i,
                    pursuitTime > 1.35f + (i % 19) * .14f);
            }
            return caught;
        }

        internal void StorePhoto(int index, Texture2D image)
        {
            if (photographs[index] != null) Destroy(photographs[index]);
            photographs[index] = image;
        }

        private void OnDestroy()
        {
            foreach (var photo in photographs)
                if (photo != null) Destroy(photo);
        }

        private void StopRecording()
        {
            recording = 0f;
            if (meetingAudio != null && meetingAudio.isPlaying) meetingAudio.Stop();
        }

        private void RefreshEquipment()
        {
            if (yardLamp != null) yardLamp.enabled = !generatorOff;
            foreach (var lamp in statusLights) lamp.SetActive(!conveyorOff);
        }

        private void LateUpdate()
        {
            if (rain != null) rain.position = mission.ranger.transform.position + Vector3.up * 13f;
            if (conveyorOff) return;
            foreach (Transform roller in conveyorRollers) roller.Rotate(0f, 105f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
