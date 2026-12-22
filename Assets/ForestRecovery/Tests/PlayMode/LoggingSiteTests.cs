using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Action = ForestRecovery.WorksiteOperation.ActionKind;

namespace ForestRecovery.Tests
{
    public sealed class LoggingSiteTests
    {
        private const string ScenePath = "Assets/ForestRecovery/Scenes/Mission01_LoggingSite.unity";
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
        public IEnumerator StartsHiddenWithFourPhasesAndClosedEscape()
        {
            Assert.That(mission.workers.Length, Is.EqualTo(51));
            Assert.That(operation.tasks.Length, Is.EqualTo(13));
            Assert.That(mission.ranger.IsCrouching && operation.Concealed, Is.True);
            Assert.That(operation.gates.Length, Is.EqualTo(1));
            Assert.That(operation.gates[0].barrier.activeSelf, Is.True);
            foreach (var worker in mission.workers)
                if (worker.waypoints != null && worker.waypoints.Length > 1)
                    Assert.That(Vector3.Distance(worker.waypoints[0].position, worker.waypoints[1].position),
                        Is.GreaterThan(3f), $"{worker.name} only paces on the spot.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WholeMissionCanBeCompletedInOrder()
        {
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            mission.followCamera.enabled = false;
            int finished = 0;
            mission.onMissionCompleted.AddListener(() => finished++);

            yield return Photo(new Vector3(0, 0, -4.1f));
            yield return Photo(new Vector3(-1.8f, 0, -3.8f));
            yield return Photo(new Vector3(-3f, 0, -4f));
            Assert.That(operation.PhotoCount, Is.EqualTo(3));

            Place(Below(operation.Current.target.position));
            yield return Frames(3);
            Assert.That(operation.Current.action, Is.EqualTo(Action.Carry), "Reaching the east rim completes the crossing.");

            yield return Interact();
            Assert.That(mission.ranger.IsCarrying, Is.True);
            Transform stone = operation.tasks[4].target;
            yield return Interact();
            Assert.That(operation.ConveyorOff, Is.True);
            Assert.That(mission.ranger.IsCarrying, Is.False);
            Assert.That(Vector3.Distance(stone.position, operation.tasks[5].target.position), Is.LessThan(.01f));

            yield return Interact();
            Place(Below(operation.Current.target.position));
            yield return Frames(3);
            Assert.That(operation.Current.phase, Is.EqualTo(3));

            yield return Photo(new Vector3(0, 0, -1.9f));
            yield return Photo(new Vector3(0, 0, -1.9f));
            Place(Below(operation.Current.target.position) + Vector3.back * .85f);
            Keys(Key.E);
            yield return Frames(Mathf.CeilToInt(operation.RecordingDuration * 60f) + 8);
            Keys();
            yield return Frames(2);
            Assert.That(operation.ChaseActive, Is.True);
            Assert.That(operation.gates[0].barrier.activeSelf, Is.False);

            foreach (var marker in operation.escapeWaypoints)
            {
                Place(Below(marker.position));
                yield return Frames(2);
            }
            Place(Below(operation.Current.target.position));
            yield return Frames(2);
            Assert.That(operation.Current.action, Is.EqualTo(Action.Extract));
            Place(Below(operation.Current.target.position));
            yield return Press(Key.E);
            Assert.That(operation.Riding, Is.True, "E beside the elephant starts the ride.");
            for (int i = 0; i < 1500 && !operation.Finished; i++) yield return null;
            Assert.That(operation.Finished, Is.True);
            Assert.That(mission.ranger.transform.position.z, Is.LessThan(-70f), "The elephant carried the ranger out.");
            Assert.That(finished, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RangerClimbsAndJumpsAcrossTheTreetops()
        {
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            mission.followCamera.enabled = false;
            mission.missionCamera.transform.rotation = Quaternion.identity;
            var west = mission.climber.trees[1];
            Place(west.foot.position + Vector3.back * .3f);
            yield return Frames(3);
            yield return Press(Key.C);
            Assert.That(mission.ranger.IsClimbing, Is.True);
            Keys(Key.W);
            for (int i = 0; i < 200 && mission.ranger.IsClimbing; i++) yield return null;
            Keys();
            yield return Frames(6);
            Assert.That(mission.climber.IsOnPerch(west), Is.True);

            // Hold D (east): jump off the first platform, catch the vine, pump, let go, land.
            Keys(Key.D);
            bool jumped = false, swung = false;
            for (int i = 0; i < 600 && mission.ranger.transform.position.x < 47.6f; i++)
            {
                var p = mission.ranger.transform.position;
                Assert.That(p.y, Is.GreaterThan(1.5f), $"Fell into the gorge at {p}.");
                if (!jumped && mission.ranger.Grounded && p.x > 37.0f)
                {
                    Keys(Key.D, Key.Space);
                    yield return null;
                    Keys(Key.D);
                    jumped = true;
                }
                else if (mission.swing.IsSwinging)
                {
                    swung = true;
                    if (mission.swing.Hands.x > 41.2f && mission.swing.Current.AngularSpeed > 0f)
                    {
                        Keys(Key.D, Key.Space);
                        yield return null;
                        Keys(Key.D);
                    }
                }
                yield return null;
            }
            Keys();
            Assert.That(swung, Is.True, "The ranger should catch the vine.");
            Assert.That(mission.ranger.transform.position.x, Is.GreaterThan(47.6f));
            Assert.That(mission.ranger.transform.position.y, Is.GreaterThan(2.5f));
        }

        [UnityTest]
        public IEnumerator RangerShimmiesAcrossTheGorgeLedgeAndClimbsOut()
        {
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            mission.followCamera.enabled = false;
            mission.missionCamera.transform.rotation = Quaternion.identity;
            Place(new Vector3(33.4f, .2f, 5.6f));
            yield return Frames(3);

            // Hold D (east): walk off the west rim, catch the ledge, shimmy, climb out on the east rim.
            Keys(Key.D);
            bool hung = false;
            for (int i = 0; i < 900 && mission.ranger.transform.position.x < 47.4f; i++)
            {
                hung |= mission.shimmy.IsHanging;
                Assert.That(mission.ranger.transform.position.y, Is.GreaterThan(-2.6f), "Missed the ledge.");
                yield return null;
            }
            Keys();
            yield return Frames(10);
            Assert.That(hung, Is.True, "The ranger should catch the ledge.");
            Assert.That(mission.shimmy.IsHanging || mission.ranger.IsClimbing, Is.False);
            Assert.That(mission.ranger.transform.position.x, Is.GreaterThan(47.4f));
            Assert.That(mission.ranger.transform.position.y, Is.GreaterThan(-.5f));
        }

        [UnityTest]
        public IEnumerator FallingIntoTheGorgeReturnsToTheCheckpoint()
        {
            Place(new Vector3(40f, 1f, 3f));
            for (int i = 0; i < 120 && mission.ranger.transform.position.y > -1f && mission.ranger.transform.position.x > 30f; i++)
                yield return null;
            yield return Frames(30);
            Assert.That(Vector3.Distance(mission.ranger.transform.position, mission.startPoint.position), Is.LessThan(1f));
        }

        [UnityTest]
        public IEnumerator SqueezeGapSlowsTheRanger()
        {
            Place(operation.squeezes[2].bounds.center - Vector3.up);
            yield return Frames(2);
            Assert.That(mission.ranger.SpeedScale, Is.LessThan(.5f));
        }

        [UnityTest]
        public IEnumerator PursuersCatchAStandingRangerAndRetryReturnsToTheChaseCheckpoint()
        {
            yield return SkipToEscape();
            for (int i = 0; i < 900 && !mission.Detected; i++) yield return null;
            Assert.That(mission.Detected, Is.True, "Standing still gets the ranger caught.");
            yield return Press(Key.R);
            Assert.That(mission.Detected, Is.False);
            Assert.That(operation.ChaseActive, Is.True);

            // Reach the first two markers, get retried, and come back at the second one.
            for (int i = 0; i < 2; i++)
            {
                Place(Below(operation.escapeWaypoints[i].position));
                yield return Frames(2);
            }
            yield return Press(Key.R);
            Assert.That(Vector3.Distance(mission.ranger.transform.position, operation.escapeCheckpoints[1].position),
                Is.LessThan(1f));
            Assert.That(operation.ObjectiveTarget, Is.EqualTo(operation.escapeWaypoints[2]));
            yield return Frames(30);
            Assert.That(mission.Detected, Is.False, "Retrying gives a head start.");
        }

        // A sprinting ranger who jumps the logs and rounds the crates gets away.
        [UnityTest]
        public IEnumerator SprintingThroughTheObstaclesEscapesTheCrew()
        {
            yield return SkipToEscape();
            mission.followCamera.enabled = false;
            var route = new[]
            {
                new Vector2(-50f, 49f), new Vector2(-51f, 40f), new Vector2(-50.8f, 36f), new Vector2(-55f, 24f),
                new Vector2(-57.1f, 17f), new Vector2(-61.8f, 9f), new Vector2(-62.4f, 7f), new Vector2(-62.1f, 0f),
                new Vector2(-65f, -10f), new Vector2(-65.5f, -19f), new Vector2(-66f, -22f), new Vector2(-69.1f, -27f),
                new Vector2(-71f, -34f),
            };
            int leg = 0;
            float jumpAgain = 0f;
            for (int i = 0; i < 2400 && operation.ChaseActive && !mission.Detected; i++)
            {
                Vector3 p = mission.ranger.transform.position;
                Vector2 to = route[leg] - new Vector2(p.x, p.z);
                if (to.magnitude < .7f && leg < route.Length - 1) leg++;
                mission.missionCamera.transform.rotation =
                    Quaternion.Euler(0f, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 0f);
                jumpAgain -= Time.deltaTime;
                Vector3 ahead = new Vector3(to.x, 0f, to.y).normalized;
                if (jumpAgain <= 0f && Physics.Raycast(p + Vector3.up * .3f, ahead, 1.2f))
                {
                    jumpAgain = .6f;
                    Keys(Key.W, Key.LeftShift, Key.Space);
                }
                else Keys(Key.W, Key.LeftShift);
                yield return null;
            }
            Keys();
            Assert.That(mission.Detected, Is.False, $"Caught at {mission.ranger.transform.position}.");
            Assert.That(operation.Escaped, Is.True, $"Stuck at {mission.ranger.transform.position}.");
        }

        // However the ranger gets across (ledge, vine tree or walking on), the yard objectives must open.
        [UnityTest]
        public IEnumerator AnyWayAcrossTheGorgeOpensTheYardObjectives()
        {
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            var next = typeof(WorksiteOperation).GetField("next",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (var arrival in new[] { mission.shimmy.ledges[0].endExit.position,
                         mission.climber.trees[2].foot.position, new Vector3(54f, .1f, 0f) })
            {
                next.SetValue(operation, 3);
                Place(arrival);
                yield return Frames(3);
                Assert.That(operation.Current.action, Is.EqualTo(Action.Carry), $"Arriving at {arrival}");
            }
        }

        // Watches the camp guards patrol, then searches for a crouched route through the camp that no one
        // ever sees: in from the squeeze, both documents, the meeting, and long enough there to record it.
        [UnityTest]
        public IEnumerator LeadersCampCanBeSneakedWithoutBeingSeen()
        {
            mission.enabled = false;
            var ranger = mission.ranger;
            ranger.enabled = false;
            ranger.ResetAt(new Vector3(-10f, .09f, 70f), Quaternion.identity, true);
            ranger.GetComponent<CharacterController>().enabled = false;
            var camp = System.Array.FindAll(mission.workers, w => w.transform.position.x < -10f && w.transform.position.z > 40f);
            var canSee = typeof(LoggingWorker).GetMethod("CanSee",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            const float cell = 1f, minX = -80f, minZ = 49f;
            const int width = 62, depth = 44;
            Vector3 At(int i) => new(minX + i % width * cell, .09f, minZ + i / width * cell);
            int Index(float x, float z) => Mathf.RoundToInt((x - minX) / cell) + Mathf.RoundToInt((z - minZ) / cell) * width;
            var open = new bool[width * depth];
            var bush = new bool[width * depth];
            for (int i = 0; i < open.Length; i++)
            {
                open[i] = !Physics.CheckCapsule(At(i) + Vector3.up * .45f, At(i) + Vector3.up * .7f, .25f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                foreach (var cover in operation.bushes) bush[i] |= cover.bounds.Contains(At(i) + Vector3.up * .4f);
            }

            // Goals in order, with how long the ranger must stay unseen at each.
            var goals = new[] { (Index(-44f, 67f), 1), (Index(-29f, 67f), 1), (Index(-44f, 52f), 9) };
            var reach = new System.Collections.Generic.HashSet<int> { Index(-10f, 70f) };
            int goal = 0, held = 0;
            var holding = new bool[width * depth];
            // Each step is half a second: one metre at crouching pace.
            for (int step = 0; step < 600 && goal < goals.Length; step++)
            {
                for (int f = 0; f < 30; f++)
                {
                    ranger.transform.position = new Vector3(100f, 0f, 100f);
                    foreach (var worker in camp) worker.Tick(ranger, 1f / 60f, true);
                    yield return null;
                }
                var next = new System.Collections.Generic.HashSet<int>();
                foreach (int from in reach)
                    foreach (int move in new[] { 0, 1, -1, width, -width })
                    {
                        int to = from + move;
                        if (to < 0 || to >= open.Length || !open[to] || Mathf.Abs(to % width - from % width) > 1) continue;
                        next.Add(to);
                    }
                next.RemoveWhere(i =>
                {
                    ranger.transform.position = At(i);
                    foreach (var worker in camp)
                    {
                        if (Vector3.Distance(worker.transform.position, At(i)) < 1f) return true;
                        if (!bush[i] && (bool)canSee.Invoke(worker, new object[] { ranger })) return true;
                    }
                    return false;
                });
                reach = next;
                Assert.That(reach, Is.Not.Empty, $"Every route was seen on the way to goal {goal + 1}.");
                var (target, need) = goals[goal];
                held = reach.Contains(target) ? held + 1 : 0;
                if (held < need) continue;
                Debug.Log($"Camp goal {goal + 1} reachable unseen after {step * .5f:0.0}s.");
                goal++;
                held = 0;
                reach = new System.Collections.Generic.HashSet<int> { target };
            }
            Assert.That(goal, Is.EqualTo(goals.Length), "No unseen route to goal " + (goal + 1));
        }

        [UnityTest]
        public IEnumerator NoWorkerStartsInsideAnObject()
        {
            Physics.SyncTransforms();
            var hits = new Collider[16];
            foreach (var worker in mission.workers)
            {
                Vector3 p = worker.transform.position;
                int count = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .5f, p + Vector3.up * 1.5f, .3f, hits,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (hits[i].GetComponentInParent<LoggingWorker>() == null && hits[i] is not TerrainCollider)
                        Assert.Fail($"{worker.name} starts inside {hits[i].name} at {p}.");
                Assert.That(p.y, Is.LessThan(.35f), $"{worker.name} is standing on something at {p}.");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BirdDropsInFromTheSkyHoversCallsThenLeavesAndRests()
        {
            var bird = mission.animal;
            Assert.That(bird.freeAim, Is.True);
            Vector3 spot = mission.ranger.transform.position + new Vector3(8f, 1.6f, 6f);
            int calls = 0;
            bird.CalledAtLure += _ => calls++;
            Assert.That(bird.SendTo(spot, mission.ranger.transform.position), Is.True);
            Assert.That(bird.bird.position.y, Is.GreaterThan(spot.y + 20f), "It starts high in the sky.");
            Assert.That(bird.SendTo(spot, mission.ranger.transform.position), Is.False, "Only one bird out at a time.");
            for (int i = 0; i < 600 && !bird.Calling; i++) yield return null;
            Assert.That(bird.Calling, Is.True);
            Assert.That(Vector3.Distance(bird.bird.position, spot), Is.LessThan(.3f), "It hovers over the spot.");
            for (int i = 0; i < 900 && bird.Busy; i++) yield return null;
            Assert.That(bird.Busy, Is.False);
            Assert.That(calls, Is.InRange(4, 6), "It calls several times while it is there.");
            Assert.That(bird.Cooldown, Is.GreaterThan(10f));
            Assert.That(bird.SendTo(spot, mission.ranger.transform.position), Is.False, "It has to rest first.");
            for (int i = 0; i < 1000 && bird.Cooldown > 0f; i++) yield return null;
            Assert.That(bird.SendTo(spot, mission.ranger.transform.position), Is.True, "Ready again after the cooldown.");
        }

        [UnityTest]
        public IEnumerator AimingAtTheGroundGivesASpotAheadAndTooFarGivesNothing()
        {
            mission.followCamera.enabled = false;
            Place(new Vector3(2f, .09f, -52f));
            yield return Frames(3);
            var camera = mission.missionCamera.transform;
            camera.SetPositionAndRotation(mission.ranger.EyePosition, Quaternion.Euler(20f, 0f, 0f));
            Assert.That(mission.animal.TryAim(mission.missionCamera, mission.ranger.transform, out Vector3 spot), Is.True);
            float ahead = Vector3.ProjectOnPlane(spot - mission.ranger.transform.position, Vector3.up).magnitude;
            Assert.That(ahead, Is.InRange(2f, 15f));
            Assert.That(spot.y, Is.GreaterThan(2f), "The bird hovers above the spot.");
            camera.rotation = Quaternion.Euler(-30f, 0f, 0f);
            Assert.That(mission.animal.TryAim(mission.missionCamera, mission.ranger.transform, out _), Is.False, "Aimed at the sky.");
        }

        private IEnumerator SkipToEscape()
        {
            foreach (var worker in mission.workers) worker.viewDistance = .05f;
            int record = System.Array.FindIndex(operation.tasks, t => t.action == Action.Record);
            var next = typeof(WorksiteOperation).GetField("next",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            next.SetValue(operation, record);
            Place(Below(operation.tasks[record].target.position) + Vector3.back * .85f);
            Keys(Key.E);
            yield return Frames(Mathf.CeilToInt(operation.RecordingDuration * 60f) + 8);
            Keys();
            yield return Frames(2);
            Assert.That(operation.ChaseActive, Is.True);
        }

        private IEnumerator Photo(Vector3 standOffset)
        {
            var target = operation.Current.target;
            Assert.That(operation.Current.action, Is.EqualTo(Action.Photo), operation.Current.label);
            int before = operation.CompletedTasks;
            Place(Below(target.position + standOffset));
            yield return Frames(2);
            Vector3 eye = mission.ranger.EyePosition;
            mission.missionCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target.position - eye));
            Assert.That(mission.CanFrameEvidence(target), Is.True, operation.Current.label);
            yield return Press(Key.F);
            Assert.That(operation.CompletedTasks, Is.EqualTo(before + 1));
        }

        private IEnumerator Interact()
        {
            int before = operation.CompletedTasks;
            string label = operation.Current.label;
            Place(Below(operation.Current.target.position) + Vector3.back * .85f);
            yield return Press(Key.E);
            Assert.That(operation.CompletedTasks, Is.EqualTo(before + 1), label);
        }

        [UnityTest]
        public IEnumerator WorkerCannotWalkThroughAHiddenRangerAndFindsThem()
        {
            mission.enabled = false;
            LoggingWorker worker = null;
            foreach (var candidate in mission.workers)
                if (candidate.waypoints != null && candidate.waypoints.Length > 0 &&
                    Vector3.Distance(candidate.transform.position, candidate.waypoints[0].position) > 4f)
                { worker = candidate; break; }
            Assert.That(worker, Is.Not.Null, "a worker with a patrol leg");
            Vector3 start = worker.transform.position;
            Vector3 dir = Vector3.ProjectOnPlane(worker.waypoints[0].position - start, Vector3.up).normalized;
            Place(start + dir * 2f);
            Assert.That(worker.GetComponent<CapsuleCollider>(), Is.Not.Null);

            for (int i = 0; i < 300 && worker.State != WorkerState.Alerted; i++)
            {
                worker.Tick(mission.ranger, Time.deltaTime, true);
                yield return null;
            }
            Vector3 gap = Vector3.ProjectOnPlane(mission.ranger.transform.position - worker.transform.position, Vector3.up);
            Assert.That(worker.State, Is.EqualTo(WorkerState.Alerted), "bumping into the ranger discovers them");
            Assert.That(gap.magnitude, Is.GreaterThan(.5f), "the worker stopped instead of passing through");
            Assert.That(Vector3.Dot(gap, dir), Is.GreaterThan(0f), "the ranger is still ahead of the worker");
        }

        private void Place(Vector3 position)
        {
            mission.ranger.ResetAt(position, Quaternion.identity);
            Physics.SyncTransforms();
        }

        private static Vector3 Below(Vector3 position) => new(position.x, .09f, position.z);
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
