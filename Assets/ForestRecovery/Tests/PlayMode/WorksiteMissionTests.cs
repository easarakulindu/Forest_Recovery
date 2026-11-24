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

            yield return WalkToZ(-6.45f, Key.W);
            Keys(Key.W);
            yield return Frames(30);
            Assert.That(mission.ranger.transform.position.z, Is.LessThan(-5.8f), "Standing ranger stops at the crossbeam.");
            yield return WalkToZ(-5.6f, Key.W, true);
            yield return Frames(3);
            Assert.That(mission.ranger.IsCrouching, Is.True, "Releasing Ctrl under the beam must not force the ranger upright.");
            yield return WalkToZ(-2.3f, Key.W);
            yield return Press(Key.E);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.PhotographDamage));
            Assert.That(mission.keyPickup.activeSelf, Is.False);
            Keys(Key.RightArrow);
            yield return Frames(62);
            yield return Press(Key.F);
            Assert.That(mission.Objective, Is.EqualTo(WorksiteObjective.PhotographDamage), "The subject is outside the camera frame.");
            Keys(Key.LeftArrow);
            yield return Frames(62);
            Keys();
            yield return Frames(6);

            yield return WalkToZ(2.35f, Key.W);
            Assert.That(mission.CheckpointSaved, Is.True);
            Keys(Key.RightArrow);
            yield return Frames(15);
            Keys();
            yield return Frames(6);
            Assert.That(mission.CanFrameEvidence(), Is.True, "The lookout can see and frame the subject.");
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

            Keys(Key.LeftArrow);
            yield return Frames(15);
            Keys();
            yield return Frames(6);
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

            Keys();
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
            yield return WalkToZ(-6.45f, Key.W);
            yield return WalkToZ(-4.7f, Key.W, true);
            yield return WalkToZ(-2.3f, Key.W);
            yield return Press(Key.E);
            yield return WalkToZ(2.35f, Key.W);
            Assert.That(mission.CheckpointSaved, Is.True);
            yield return Press(Key.R);
            yield return Frames(5);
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

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private IEnumerator Press(Key key)
        {
            Keys(key);
            yield return Frames(2);
            Keys();
            yield return Frames(2);
        }

        private IEnumerator WalkToZ(float target, Key key, bool crouching = false)
        {
            if (crouching) Keys(key, Key.LeftCtrl);
            else Keys(key);
            for (int i = 0; i < 250; i++)
            {
                Assert.That(mission.Detected, Is.False, "Ranger was detected on the authored lookout route.");
                float z = mission.ranger.transform.position.z;
                if (key == Key.W ? z >= target : z <= target) break;
                yield return null;
            }
            Keys();
            yield return Frames(2);
            Assert.That(mission.ranger.transform.position.z, Is.EqualTo(target).Within(0.35f));
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
