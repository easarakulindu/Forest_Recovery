using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ForestRecovery.Tests
{
    public sealed class MissionOneOutlineTests
    {
        private const string ScenePath = "Assets/ForestRecovery/Scenes/Mission01_RainyWorksite.unity";
        private const string FortifiedScenePath = "Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksite.unity";
        private WorksiteMission mission;
        private WorksiteOperation operation;
        private Keyboard keyboard;
        private float oldFrameTime;
        private bool oldRunInBackground;
        private InputSettings.BackgroundBehavior oldBackgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode oldEditorBehavior;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            oldFrameTime = Time.captureDeltaTime;
            oldRunInBackground = Application.runInBackground;
            oldBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            Time.captureDeltaTime = 1f / 60f;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            oldEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return SceneManager.LoadSceneAsync(ScenePath);
            mission = Object.FindAnyObjectByType<WorksiteMission>();
            operation = mission.operation;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Frames(5);
        }

        [TearDown]
        public void TearDown()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            Time.captureDeltaTime = oldFrameTime;
            Application.runInBackground = oldRunInBackground;
            InputSystem.settings.backgroundBehavior = oldBackgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorBehavior;
#endif
        }

        [UnityTest]
        public IEnumerator ThreePhaseEvidenceAndEquipmentFlowCanFinish()
        {
            Assert.That(mission.workers.Length, Is.EqualTo(40));
            Assert.That(Object.FindObjectsByType<LoggingWorker>(FindObjectsSortMode.None).Length, Is.EqualTo(40));
            int finished = 0;
            mission.onMissionCompleted.AddListener(() => finished++);
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            mission.followCamera.enabled = false;

            Vector3 perch = mission.climber.trees[0].perch.position;
            for (int i = 0; i < 3; i++)
            {
                Place(perch);
                Vector3 eye = perch + new Vector3(0, 1.23f, -.20f);
                mission.missionCamera.transform.SetPositionAndRotation(eye,
                    Quaternion.LookRotation(operation.Current.target.position - eye));
                Assert.That(mission.CanFrameEvidence(operation.Current.target), Is.True, operation.Current.label);
                yield return Press(Key.F);
            }
            Assert.That(operation.PhotoCount, Is.EqualTo(3));

            var loader = operation.Current.responder;
            yield return Interact();
            yield return Frames(82);
            Assert.That(loader.LastHeardSignal, Is.EqualTo(WorkerSignal.Equipment));
            yield return Interact();
            Assert.That(operation.HasCheckpoint, Is.True);
            Assert.That(operation.Current.phase, Is.EqualTo(2));

            Place(Below(operation.generatorSwitch.position) + Vector3.forward * -.85f);
            yield return Press(Key.E);
            Assert.That(operation.GeneratorOff, Is.True);
            yield return Interact();
            yield return Interact();
            Assert.That(operation.ConveyorOff, Is.True);
            yield return Interact();
            Assert.That(operation.Current.phase, Is.EqualTo(3));

            yield return Interact();
            Assert.That(operation.Current.action, Is.EqualTo(WorksiteOperation.ActionKind.Record));
            Place(Below(operation.Current.target.position) + Vector3.forward * -.85f);
            Keys(Key.E);
            yield return Frames(Mathf.CeilToInt(operation.RecordingDuration * 60f) + 8);
            Keys();
            yield return Frames(2);
            Assert.That(operation.Current.action, Is.EqualTo(WorksiteOperation.ActionKind.Extract));
            yield return Interact();
            Assert.That(operation.Finished, Is.True);
            Assert.That(finished, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RangerCanWalkToTheLookoutClimbAndTakeThreePhotos()
        {
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            yield return Walk(Key.W, 5.4f, true);
            yield return Walk(Key.A, -5.8f, false);
            yield return Walk(Key.W, 6f, true);
            yield return Press(Key.C);
            Assert.That(mission.ranger.IsClimbing, Is.True);
            Keys(Key.W);
            for (int i = 0; i < 130 && mission.ranger.IsClimbing; i++) yield return null;
            Keys();
            yield return Frames(8);
            Assert.That(mission.climber.IsOnPerch(mission.climber.trees[0]), Is.True);

            for (int i = 0; i < 3; i++)
            {
                var subject = operation.Current.target;
                Vector3 heading = subject.position - mission.ranger.transform.position;
                mission.followCamera.SnapTo(Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg);
                yield return Frames(9);
                Assert.That(mission.CanFrameEvidence(subject), Is.True, operation.Current.label);
                yield return Press(Key.F);
                Assert.That(operation.PhotoCount, Is.EqualTo(i + 1));
            }
        }

        private IEnumerator Walk(Key input, float target, bool forward)
        {
            mission.ranger.SetCrouched(true);
            Keys(input);
            for (int i = 0; i < 520; i++)
            {
                Vector3 p = mission.ranger.transform.position;
                if (forward ? p.z >= target : p.x <= target) break;
                yield return null;
            }
            Keys();
            yield return Frames(3);
            Vector3 position = mission.ranger.transform.position;
            Assert.That(forward ? position.z : position.x, Is.EqualTo(target).Within(.21f));
        }

        [UnityTest]
        public IEnumerator NavigationConnectsEntryYardDispatchAndCreek()
        {
            var route = new[] { mission.startPoint.position, operation.tasks[4].target.position,
                operation.tasks[7].target.position, operation.tasks[10].target.position };
            for (int i = 0; i < route.Length - 1; i++)
            {
                Assert.That(NavMesh.SamplePosition(route[i], out var start, 3f, NavMesh.AllAreas), Is.True);
                Assert.That(NavMesh.SamplePosition(route[i+1], out var end, 3f, NavMesh.AllAreas), Is.True);
                var path = new NavMeshPath();
                Assert.That(NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), $"Leg {i + 1}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RangerCanWalkAcrossTheCreekBridgeToTheRadioBank()
        {
            mission.followCamera.enabled = false;
            mission.missionCamera.transform.rotation = Quaternion.identity;
            Place(new Vector3(-22.2f, .09f, 67.3f));
            yield return Frames(8);
            float bankHeight = mission.ranger.transform.position.y;

            yield return Walk(Key.A, -25.9f, false);
            Assert.That(mission.ranger.transform.position.y, Is.GreaterThan(bankHeight + .075f),
                "The ranger should step onto the footbridge deck.");
            yield return Walk(Key.A, -29.7f, false);
            yield return Frames(8);
            Assert.That(mission.ranger.transform.position.y, Is.EqualTo(bankHeight).Within(.02f),
                "The ranger should step off onto the radio bank.");
        }

        [UnityTest]
        public IEnumerator FortifiedWorksiteStartsInCoverAndWallsBlockEarlyAccess()
        {
            yield return LoadFortified();
            Assert.That(mission.ranger.IsCrouching && operation.Concealed, Is.True);
            Assert.That(mission.workers.Length, Is.EqualTo(110));
            Assert.That(operation.gates.Length, Is.EqualTo(6));
            foreach (var gate in operation.gates) Assert.That(gate.barrier.activeSelf, Is.True);
            mission.missionCamera.transform.rotation = Quaternion.identity;
            Place(new Vector3(-4, .09f, 20.9f));
            Keys(Key.W, Key.E);
            yield return Frames(50);
            Keys();
            Assert.That(mission.ranger.transform.position.z, Is.LessThan(23f));
            Assert.That(operation.CompletedTasks, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FortifiedPhasesUnlockBothEntrancesAndTheCrewChasesToExtraction()
        {
            yield return LoadFortified();
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            int finished = 0;
            mission.onMissionCompleted.AddListener(() => finished++);
            Vector3 perch = mission.climber.trees[0].perch.position;
            for (int i = 0; i < 3; i++)
            {
                Place(perch);
                Vector3 eye = perch + new Vector3(0, 1.23f, -.20f);
                mission.missionCamera.transform.SetPositionAndRotation(eye,
                    Quaternion.LookRotation(operation.Current.target.position - eye));
                Assert.That(mission.CanFrameEvidence(operation.Current.target), Is.True, operation.Current.label);
                yield return Press(Key.F);
            }

            var yardCheckpoint = operation.Current.alternateCheckpoint.position;
            Place(Below(operation.Current.alternateTarget.position) + Vector3.back * .85f);
            yield return Press(Key.E);
            Assert.That(operation.Current.phase, Is.EqualTo(2));
            foreach (var gate in operation.gates)
                Assert.That(gate.barrier.activeSelf, Is.EqualTo(gate.opensAfter > 4));
            yield return Press(Key.R);
            Assert.That(Vector3.Distance(mission.ranger.transform.position, yardCheckpoint), Is.LessThan(.15f));

            mission.missionCamera.transform.rotation = Quaternion.identity;
            yield return MoveFortified(Key.S, 21.8f, false, true, Key.LeftCtrl);
            yield return MoveFortified(Key.W, 25.6f, false, false, Key.LeftCtrl);
            yield return Interact();
            yield return Interact();
            Assert.That(operation.ConveyorOff, Is.True);
            var packer = operation.Current.equipmentIndicator;
            yield return Interact();
            Assert.That(packer.activeSelf, Is.False);
            yield return Interact();
            Assert.That(operation.Current.phase, Is.EqualTo(3));
            foreach (var gate in operation.gates)
                Assert.That(gate.barrier.activeSelf, Is.EqualTo(gate.opensAfter > 8));

            yield return Interact();
            yield return Interact();
            Assert.That(operation.Current.action, Is.EqualTo(WorksiteOperation.ActionKind.Read));
            yield return Interact();
            Place(Below(operation.Current.target.position) + Vector3.back * .85f);
            var recordPosition = mission.ranger.transform.position;
            Keys(Key.E);
            yield return Frames(Mathf.CeilToInt(operation.RecordingDuration * 60f) + 6);
            Keys();
            yield return Frames(2);
            Assert.That(operation.ChaseActive, Is.True);
            Assert.That(mission.ranger.allowSprint, Is.True);
            Assert.That(mission.Alert, Is.EqualTo(1));
            Assert.That(operation.alarmLights[0].enabled, Is.True);
            foreach (var worker in mission.workers) Assert.That(worker.State, Is.EqualTo(WorkerState.Alerted));
            foreach (var gate in operation.gates) Assert.That(gate.barrier.activeSelf, Is.False);
            yield return Press(Key.R);
            Assert.That(operation.ChaseActive, Is.True);
            Assert.That(Vector3.Distance(recordPosition, mission.ranger.transform.position), Is.LessThan(.26f));

            yield return MoveFortified(Key.S, 54f, false, true, Key.LeftShift);
            yield return MoveFortified(Key.D, 36.55f, true, false, Key.LeftShift);
            yield return MoveFortified(Key.S, 49.05f, false, true, Key.LeftShift);
            Assert.That(operation.Current.action, Is.EqualTo(WorksiteOperation.ActionKind.Extract));
            yield return MoveFortified(Key.D, 39.7f, true, false, Key.LeftShift);
            yield return MoveFortified(Key.S, 46.22f, false, true, Key.LeftShift);
            yield return Press(Key.E);
            Assert.That(operation.Finished, Is.True);
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(operation.alarmLights[0].enabled, Is.False);
        }

        private IEnumerator LoadFortified()
        {
            yield return SceneManager.LoadSceneAsync(FortifiedScenePath);
            mission = Object.FindAnyObjectByType<WorksiteMission>();
            operation = mission.operation;
            mission.followCamera.enabled = false;
            yield return Frames(8);
        }

        private IEnumerator MoveFortified(Key direction, float target, bool xAxis, bool decrease, Key modifier)
        {
            if (modifier == Key.LeftCtrl) mission.ranger.SetCrouched(true);
            Keys(direction, modifier == Key.LeftCtrl ? direction : modifier);
            float axis = 0;
            for (int i = 0; i < 460; i++)
            {
                var point = mission.ranger.transform.position;
                axis = xAxis ? point.x : point.z;
                if (decrease ? axis <= target : axis >= target) break;
                Assert.That(mission.Detected, Is.False, $"Caught on the way to {target:F1} at {point}.");
                yield return null;
            }
            Keys();
            yield return Frames(2);
            Assert.That(axis, Is.EqualTo(target).Within(.21f), $"Could not reach {target:F1} using {direction}.");
        }

        private IEnumerator Interact()
        {
            int before = operation.CompletedTasks;
            string label = operation.Current.label;
            Place(Below(operation.Current.target.position) + Vector3.forward * -.85f);
            yield return Press(Key.E);
            Assert.That(operation.CompletedTasks, Is.EqualTo(before + 1), label);
        }

        private void Place(Vector3 position)
        {
            mission.ranger.ResetAt(position, Quaternion.identity);
            Physics.SyncTransforms();
        }
        private static Vector3 Below(Vector3 position) => new Vector3(position.x, .09f, position.z);

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private IEnumerator Press(Key key)
        {
            Keys(key);
            yield return Frames(3);
            Keys();
            yield return Frames(3);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
