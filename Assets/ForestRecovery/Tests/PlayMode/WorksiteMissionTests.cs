using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ForestRecovery.Tests
{
    public sealed class WorksiteMissionTests
    {
        private const string ScenePath = "Assets/ForestRecovery/Scenes/WorksiteRecon.unity";
        private WorksiteMission mission;
        private Keyboard keyboard;
        private float originalFrameTime;
        private bool originalRunInBackground;
        private InputSettings.BackgroundBehavior originalBackgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode originalEditorBehavior;
        private UnityEditor.EditorWindow evidenceView;
        private bool originalAsyncCompilation;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            originalFrameTime = Time.captureDeltaTime;
            originalRunInBackground = Application.runInBackground;
            originalBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            Time.captureDeltaTime = 1f / 60f;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            originalEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            originalAsyncCompilation = UnityEditor.ShaderUtil.allowAsyncCompilation;
            if (!Application.isBatchMode)
            {
                evidenceView = (UnityEditor.EditorWindow)ScriptableObject.CreateInstance(
                    System.Type.GetType("UnityEditor.GameView,UnityEditor"));
                evidenceView.position = new Rect(36, 36, 1100, 670);
                evidenceView.Show();
                evidenceView.Focus();
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            }
#endif
            yield return SceneManager.LoadSceneAsync(ScenePath);
            mission = Object.FindFirstObjectByType<WorksiteMission>();
            Assert.That(mission, Is.Not.Null);
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Frames(12);
        }

        [TearDown]
        public void TearDown()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = originalBackgroundBehavior;
            Time.captureDeltaTime = originalFrameTime;
            Application.runInBackground = originalRunInBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorBehavior;
            UnityEditor.ShaderUtil.allowAsyncCompilation = originalAsyncCompilation;
            if (evidenceView != null) evidenceView.Close();
#endif
        }

        [UnityTest]
        public IEnumerator KeyboardCanCompleteTheSavedMissionWithoutTeleporting()
        {
            int completionCount = 0;
            mission.onMissionCompleted.AddListener(() => completionCount++);
            Vector3 workerStart = mission.workers[0].transform.position;

            yield return Press(Key.E);
            yield return Press(Key.F);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.TakeKey), "Extraction and photos start gated.");

            yield return Press(Key.Space);
            yield return Frames(14);
            Assert.That(mission.ranger.transform.position.y, Is.GreaterThan(0.65f), "Space gives the grounded ranger upward velocity.");
            yield return Frames(28);
            Assert.That(mission.ranger.Grounded, Is.True);

            yield return WalkToZ(-6.45f, Key.W);
            Keys(Key.W);
            yield return Frames(30);
            Assert.That(mission.ranger.transform.position.z, Is.LessThan(-5.8f), "Standing ranger stops at the crossbeam.");
            yield return WalkToZ(-5.6f, Key.W, true);
            yield return Frames(3);
            Assert.That(mission.ranger.IsCrouching, Is.True, "Releasing Ctrl under the beam must not force the ranger upright.");
            yield return WalkToZ(0.55f, Key.W, true);

            mission.followCamera.SnapTo(90f);
            yield return Frames(10);
            yield return Press(Key.Q);
            Assert.That(mission.DistractionsUsed, Is.EqualTo(1), "Ranger can target the south lure.");
            yield return Press(Key.Q);
            Assert.That(mission.DistractionsUsed, Is.EqualTo(1), "Repeated calls respect the active flight and cooldown.");
            yield return Frames(94);
            Assert.That(System.Array.Exists(mission.workers, w => w.State == WorkerState.Investigate &&
                w.LastHeardSignal == WorkerSignal.Animal && w.HasPlannedPath), Is.True, "A worker should navigate toward the animal call.");

            mission.followCamera.SnapTo(0f);
            yield return Frames(4);
            yield return WalkToX(1.55f, Key.D, true);
            yield return WalkToZ(2.95f, Key.W, true);
            yield return Press(Key.E);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.PhotographDamage));
            Assert.That(mission.keyPickup.activeSelf, Is.False);
            yield return WalkToZ(1.25f, Key.S, true);
            yield return WalkToX(-5.0f, Key.A, true);
            yield return WalkToZ(4.5f, Key.W, true);
            Assert.That(mission.CheckpointSaved, Is.True);
            Assert.That(mission.CanFrameEvidence(), Is.False, "The evidence screen blocks the safe ground route.");

            yield return WalkToX(-5.8f, Key.A, true);
            yield return WalkToZ(6.02f, Key.W, true);
            yield return Press(Key.C);
            yield return Frames(16);
            Assert.That(mission.ranger.IsClimbing, Is.True, "C grabs the bark.");
            float grabHeight = mission.ranger.transform.position.y;
            Keys(Key.W);
            yield return Frames(23);
            Keys();
            yield return Frames(5);
            float holdHeight = mission.ranger.transform.position.y;
            Assert.That(holdHeight, Is.GreaterThan(grabHeight + .6f));
            yield return Frames(12);
            Assert.That(mission.ranger.transform.position.y, Is.EqualTo(holdHeight).Within(.04f),
                "Releasing W holds position on the trunk.");
            Keys(Key.W);
            for (int i = 0; i < 105 && mission.ranger.IsClimbing; i++) yield return null;
            Keys();
            yield return Frames(4);
            Assert.That(mission.climber.IsOnPerch(mission.climber.trees[0]), Is.True,
                $"Player should reach the perch. Position: {mission.ranger.transform.position}");
            mission.followCamera.SnapTo(28f);
            yield return Frames(10);
            Assert.That(mission.CanFrameEvidence(), Is.True, "The perch can see and frame evidence above the screen.");
            yield return Press(Key.F);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.ReachExtraction));
            if (!Application.isBatchMode)
            {
                yield return Frames(15);
                Texture2D photo = mission.EvidencePhoto;
                Assert.That(photo, Is.Not.Null);
                Assert.That(photo.width, Is.GreaterThan(100));
                Assert.That(photo.GetPixel(photo.width / 2, photo.height / 2).maxColorComponent, Is.GreaterThan(0.03f));
                string folder = System.Environment.GetEnvironmentVariable("FOREST_WORKSITE_TEST_MEDIA");
                if (!string.IsNullOrEmpty(folder))
                {
                    System.IO.Directory.CreateDirectory(folder);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, "worksite-evidence.png"), photo.EncodeToPNG());
                }
            }

            yield return Press(Key.C);
            Keys(Key.S);
            for (int i = 0; i < 115 && mission.ranger.IsClimbing; i++) yield return null;
            Keys();
            yield return Frames(4);
            Assert.That(mission.ranger.transform.position.y, Is.LessThan(0.3f), "The ranger descends with S.");
            mission.followCamera.SnapTo(0f);
            yield return Frames(6);
            yield return WalkToX(-5f, Key.D);
            yield return WalkToZ(-4.7f, Key.S);
            yield return WalkToZ(-6.45f, Key.S, true);
            yield return WalkToZ(-9.5f, Key.S);
            yield return Press(Key.E);
            yield return Press(Key.E);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.Complete));
            Assert.That(completionCount, Is.EqualTo(1), "The progression hook fires once per attempt.");
            Assert.That(Vector3.Distance(workerStart, mission.workers[0].transform.position), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator CameraCanLookAboveTheHorizonWithoutMovingThroughTheGround()
        {
            Keys(Key.UpArrow);
            yield return Frames(65);
            Keys();
            yield return Frames(2);
            Assert.That(mission.missionCamera.transform.forward.y, Is.GreaterThan(.65f));
            Assert.That(mission.missionCamera.transform.position.y, Is.GreaterThan(.1f));

            Keys(Key.DownArrow);
            yield return Frames(80);
            Keys();
            yield return Frames(2);
            Assert.That(mission.missionCamera.transform.forward.y, Is.LessThan(-.5f));
        }

        [UnityTest]
        public IEnumerator TimberCoverConcealsCrouchingRangerAndAlertsCanTriggerRetry()
        {
            LoggingWorker worker = mission.workers[0];
            worker.waypoints = System.Array.Empty<Transform>();
            worker.transform.SetPositionAndRotation(new Vector3(2.1f, 0, 4), Quaternion.Euler(0, -90, 0));
            mission.ranger.ResetAt(new Vector3(-1.55f, 0.02f, 4), Quaternion.identity);
            Physics.SyncTransforms();
            yield return Frames(12);
            Assert.That(worker.HasLineOfSight, Is.True);
            Assert.That(mission.Alert, Is.GreaterThan(0.05f));

            Keys(Key.LeftCtrl);
            yield return Frames(30);
            Assert.That(mission.ranger.IsCrouching, Is.True);
            Assert.That(mission.ranger.GetComponent<CharacterController>().height, Is.LessThan(1.2f));
            Assert.That(worker.HasLineOfSight, Is.False);
            Assert.That(mission.Detected, Is.False);
            Assert.That(mission.Alert, Is.LessThan(0.05f));
            Assert.That(worker.LastSeen.x, Is.EqualTo(-1.55f).Within(0.2f));
            Assert.That(worker.State, Is.EqualTo(WorkerState.Investigate));

            worker.transform.SetPositionAndRotation(new Vector3(2.1f, 0, 4), Quaternion.Euler(0, -90, 0));
            Keys();
            mission.ranger.SetCrouched(false);
            yield return Frames(105);
            Assert.That(mission.Detected, Is.True);
            Assert.That(mission.ranger.enabled, Is.False);
            yield return Press(Key.R);
            Assert.That(mission.Detected, Is.False);
            Assert.That(mission.ranger.enabled, Is.True);
            Assert.That(Vector3.Distance(mission.startPoint.position, mission.ranger.transform.position), Is.LessThan(0.25f));
        }

        [UnityTest]
        public IEnumerator RetryPreservesTheKeyAndClearsUnbankedEvidence()
        {
            SendRanger(new Vector3(1.52f, 0.03f, 3.3f));
            yield return Press(Key.E);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.PhotographDamage));
            SendRanger(mission.checkpoint.position);
            yield return Frames(5);
            Assert.That(mission.CheckpointSaved, Is.True);
            yield return Press(Key.R);
            SendRanger(mission.climber.trees[0].perch.position);
            mission.followCamera.SnapTo(28f);
            yield return Frames(8);
            Assert.That(mission.CanFrameEvidence(), Is.True);
            yield return Press(Key.F);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.ReachExtraction));

            yield return Press(Key.R);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.PhotographDamage));
            Assert.That(mission.keyPickup.activeSelf, Is.False);
            Assert.That(mission.EvidencePhoto, Is.Null);
            Assert.That(Vector3.Distance(mission.checkpoint.position, mission.ranger.transform.position), Is.LessThan(0.25f));

            yield return Press(Key.T);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.TakeKey));
            Assert.That(mission.CheckpointSaved, Is.False);
            Assert.That(mission.keyPickup.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator WorkerRadiosASecondWorkerUsingItsLastSightPosition()
        {
            LoggingWorker spotter = mission.workers[0];
            LoggingWorker responder = mission.workers[1];
            spotter.waypoints = responder.waypoints = System.Array.Empty<Transform>();
            spotter.transform.SetPositionAndRotation(new Vector3(-1, 0, -8), Quaternion.Euler(0, -90, 0));
            responder.transform.SetPositionAndRotation(new Vector3(3, 0, -8), Quaternion.Euler(0, 90, 0));
            SendRanger(new Vector3(-5, 0.04f, -8));
            yield return Frames(49);
            Assert.That(spotter.HasLineOfSight, Is.True);
            Assert.That(mission.Detected, Is.False);
            Assert.That(responder.State, Is.EqualTo(WorkerState.Investigate));
            Assert.That(responder.LastHeardSignal, Is.EqualTo(WorkerSignal.Radio));
            Assert.That(responder.HasPlannedPath, Is.True);
            Assert.That(responder.HasLineOfSight, Is.False);
        }

        private void SendRanger(Vector3 position)
        {
            mission.ranger.ResetAt(position, Quaternion.identity);
            Physics.SyncTransforms();
        }

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private IEnumerator Press(Key key)
        {
            Keys(key);
            yield return Frames(2);
            Keys();
            yield return Frames(2);
        }

        private IEnumerator WalkToZ(float target, Key key, bool crouching = false) =>
            WalkTo(target, key, crouching, useX: false);

        private IEnumerator WalkToX(float target, Key key, bool crouching = false) =>
            WalkTo(target, key, crouching, useX: true);

        private IEnumerator WalkTo(float target, Key key, bool crouching, bool useX)
        {
            mission.ranger.SetCrouched(crouching);
            Keys(key);
            bool positive = key == Key.W || key == Key.D;
            for (int i = 0; i < 430; i++)
            {
                Assert.That(mission.Detected, Is.False,
                    $"Detected en route to {key} {target}. At {mission.ranger.transform.position}, objective {mission.Objective}. " +
                    $"Workers: {mission.workers[0].State} at {mission.workers[0].transform.position}, " +
                    $"{mission.workers[1].State} at {mission.workers[1].transform.position}.");
                Vector3 position = mission.ranger.transform.position;
                float value = useX ? position.x : position.z;
                if (positive ? value >= target : value <= target) break;
                yield return null;
            }
            Keys();
            yield return Frames(2);
            Vector3 final = mission.ranger.transform.position;
            Assert.That(useX ? final.x : final.z, Is.EqualTo(target).Within(0.4f), $"Expected to reach {key} {target}. At {final}.");
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
