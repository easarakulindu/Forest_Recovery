using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ForestRecovery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static ForestRecovery.Editor.ForestPrototypeBuilder;
using static ForestRecovery.Editor.WorksiteMissionBuilder;
using Object = UnityEngine.Object;

namespace ForestRecovery.Editor
{
    public static class MissionOneBuilder
    {
        public const string ScenePath = "Assets/ForestRecovery/Scenes/Mission01_RainyWorksite.unity";

        [MenuItem("Forest Recovery/Open Mission 1 (Rainy Worksite)")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(FortifiedWorksiteBuilder.ScenePath)) EditorSceneManager.OpenScene(FortifiedWorksiteBuilder.ScenePath);
            else FortifiedWorksiteBuilder.Build();
        }

        public static void Build()
        {
            if (File.Exists(ScenePath)) throw new InvalidOperationException("Mission 1 already has a saved layout.");
            var scene = EditorSceneManager.OpenScene(WorksitePath);
            var mission = Object.FindAnyObjectByType<WorksiteMission>();
            Transform layout = GameObject.Find("Worksite greybox").transform;
            var expansion = new GameObject("Mission 1 zone layouts").transform;
            expansion.SetParent(layout, false);

            Object.DestroyImmediate(layout.Find("North ridge").gameObject);
            mission.keyPickup.SetActive(false);
            var oldExtraction = layout.Find("Extraction ring");
            if (oldExtraction != null) oldExtraction.gameObject.SetActive(false);

            var operation = mission.gameObject.AddComponent<WorksiteOperation>();
            mission.operation = operation;
            operation.mission = mission;

            var mud = Material("Rainy site mud", new Color(.19f, .15f, .125f));
            var forest = Material("Rainy forest floor", new Color(.105f, .18f, .135f));
            var road = Material("Wet gravel", new Color(.25f, .235f, .21f));
            var water = Material("Creek and puddles", new Color(.16f, .24f, .27f));
            var timber = Material("Wet lumber", new Color(.30f, .20f, .125f));
            var roof = Material("Wet camp roofing", new Color(.095f, .12f, .13f));
            var safety = Material("Loader and vehicle paint", new Color(.78f, .45f, .09f));
            var marker = Material("Evidence and trail paint", new Color(.22f, .75f, .70f));
            var warm = Material("Active work lights", new Color(.98f, .59f, .18f));
            var leaf = Material("Rainy bush cover", new Color(.095f, .27f, .17f));
            mud.SetFloat("_Smoothness", .32f);
            road.SetFloat("_Smoothness", .38f);
            water.SetFloat("_Smoothness", .82f);
            var originalForest = layout.Find("Forest floor").GetComponent<Renderer>();
            originalForest.sharedMaterial = forest;
            layout.Find("Worksite floor").GetComponent<Renderer>().sharedMaterial = mud;

            GameObject Box(string name, Vector3 position, Vector3 scale, Material mat, bool collision = true) =>
                Shape(name, PrimitiveType.Cube, position, scale, mat, expansion, collision);
            Transform Target(string name, Vector3 point, Material mat) =>
                Box(name, point, Vector3.one * .30f, mat, false).transform;
            Transform Checkpoint(string name, Vector3 point)
            {
                Transform spawn = Node(name, point + Vector3.up * .09f, expansion);
                Shape(name + " marker", PrimitiveType.Cylinder, point + Vector3.up * .018f,
                    new Vector3(2.7f, .017f, 2.7f), marker, expansion, false);
                return spawn;
            }

            // The added floor sits just below the old cutline floor, keeping the original climb.
            Box("Woodland expansion ground", new Vector3(0, -.36f, 30), new Vector3(84, .70f, 92), forest);
            Box("Transport yard mud", new Vector3(10, -.20f, 36), new Vector3(47, .38f, 30), mud);
            Box("Dispatch yard mud", new Vector3(5, -.20f, 61), new Vector3(33, .38f, 20), mud);
            Box("East forest bank", new Vector3(41.5f, 1.15f, 30), new Vector3(1, 2.35f, 92), roof);
            Box("West forest bank", new Vector3(-41.5f, 1.15f, 30), new Vector3(1, 2.35f, 92), roof);
            Box("North forest bank", new Vector3(0, 1.15f, 75.5f), new Vector3(84, 2.35f, 1), roof);
            Box("South forest bank", new Vector3(0, 1.15f, -15.5f), new Vector3(84, 2.35f, 1), roof);

            Box("Yard service road", new Vector3(-.5f, .002f, 36), new Vector3(5.5f, .015f, 31), road, false);
            Box("Return creek", new Vector3(-26, .012f, 55), new Vector3(4.1f, .02f, 39), water, false);
            Box("Return trail", new Vector3(-21.7f, .005f, 60), new Vector3(3.1f, .02f, 28), road, false);
            foreach (Vector3 center in new[] { new Vector3(4, .012f, 29), new Vector3(12, .012f, 41),
                new Vector3(-6, .012f, 33), new Vector3(4, .012f, 56), new Vector3(-13, .012f, 54) })
                Shape("Shallow puddle", PrimitiveType.Cylinder, center, new Vector3(3.9f, .009f, 2.1f),
                    water, expansion, false);

            Transform first = mission.evidenceSubject;
            Box("Protected boundary sign", new Vector3(-2.1f, .85f, 13.7f), new Vector3(.78f, .24f, .12f), marker, false);
            var second = Target("Survey photo - protected boundary", new Vector3(-1.9f, 1.25f, 13.6f), marker);
            var third = Target("Survey photo - tagged timber", new Vector3(.05f, 1.22f, 14.7f), warm);
            var machineKey = Target("Parked loader key", new Vector3(-8.2f, .82f, 17.15f), safety);
            Vehicle("Parked loader", new Vector3(-6.3f, 0f, 17.7f), safety, roof, expansion);
            var camp = Checkpoint("Transport yard checkpoint", new Vector3(-10.8f, 0f, 24.3f));
            Box("Maintenance shelter wall", new Vector3(-11, 1.1f, 28.7f), new Vector3(4.2f, 2.2f, .45f), timber);
            Box("Maintenance shelter roof", new Vector3(-11, 2.47f, 26.4f), new Vector3(4.7f, .26f, 4.8f), roof);
            Box("Crawl gap beam", new Vector3(-6, 1.40f, 26.3f), new Vector3(2.5f, .29f, .60f), timber);
            Box("Crawl gap west post", new Vector3(-7.2f, .65f, 26.3f), new Vector3(.26f, 1.30f, .48f), timber);
            Box("Crawl gap east post", new Vector3(-4.8f, .65f, 26.3f), new Vector3(.26f, 1.30f, .48f), timber);

            foreach (var spot in new[] { new Vector3(-4.5f, 0, 16.5f), new Vector3(-2.5f, 0, 27.5f),
                new Vector3(4.4f, 0, 32.6f), new Vector3(4.1f, 0, 37f), new Vector3(9.5f, 0, 45.3f),
                new Vector3(-6.1f, 0, 48), new Vector3(-13, 0, 55) })
                LogStack(spot, timber, expansion);

            Vehicle("Transport hauler A", new Vector3(13.6f, 0, 35.2f), safety, roof, expansion);
            Vehicle("Transport hauler B", new Vector3(20.9f, 0, 37.8f), safety, roof, expansion);
            Vehicle("Transport hauler C", new Vector3(20.9f, 0, 43.6f), safety, roof, expansion);
            var vehicleKey = Target("Parked transport keys", new Vector3(10.8f, .91f, 34.2f), safety);
            Box("Generator housing", new Vector3(-6.2f, .65f, 37.4f), new Vector3(1.6f, 1.28f, 2.3f), safety);
            operation.generatorSwitch = Target("Generator stop switch", new Vector3(-5.15f, 1.02f, 37.1f), marker);
            var yardLamp = new GameObject("Generator work lamp").AddComponent<Light>();
            yardLamp.transform.SetParent(expansion, false);
            yardLamp.transform.position = new Vector3(-5, 4.7f, 37.8f);
            yardLamp.type = LightType.Point;
            yardLamp.color = new Color(1f, .65f, .35f);
            yardLamp.range = 17f;
            yardLamp.intensity = 4f;
            operation.yardLamp = yardLamp;

            Box("Conveyor support", new Vector3(14f, .73f, 43.8f), new Vector3(10.8f, 1.18f, 1.4f), roof);
            var rollers = new List<Transform>();
            for (int i = 0; i < 16; i++)
            {
                var roller = Shape("Conveyor roller", PrimitiveType.Cylinder,
                    new Vector3(9.1f + i * .65f, 1.37f, 43.8f), new Vector3(.29f, .76f, .29f), road, expansion, false);
                roller.transform.rotation = Quaternion.Euler(90f, 0, 0);
                Shape("Roller stripe", PrimitiveType.Cube, roller.transform.position + Vector3.up * .148f,
                    new Vector3(.12f, .04f, 1.35f), warm, roller.transform, false);
                rollers.Add(roller.transform);
            }
            operation.conveyorRollers = rollers.ToArray();
            operation.statusLights = new[] { Box("Conveyor running lamp", new Vector3(14.2f, 1.69f, 42.95f),
                Vector3.one * .18f, warm, false) };
            var conveyor = Target("Conveyor stop switch", new Vector3(14.2f, 1.13f, 42.78f), marker);

            var compound = Checkpoint("Dispatch checkpoint", new Vector3(5.6f, 0f, 50.4f));
            Box("Dispatch north wall", new Vector3(5.25f, 1.64f, 66.6f), new Vector3(9.5f, 3.3f, .27f), timber);
            Box("Dispatch west wall", new Vector3(.65f, 1.64f, 62.2f), new Vector3(.27f, 3.3f, 9f), timber);
            Box("Dispatch east wall", new Vector3(9.85f, 1.64f, 62.2f), new Vector3(.27f, 3.3f, 9f), timber);
            Box("Dispatch entrance left", new Vector3(2.1f, 1.64f, 57.8f), new Vector3(3f, 3.3f, .27f), timber);
            Box("Dispatch entrance right", new Vector3(8.55f, 1.64f, 57.8f), new Vector3(2.8f, 3.3f, .27f), timber);
            Box("Dispatch roof", new Vector3(5.25f, 3.41f, 62.2f), new Vector3(10.2f, .22f, 9.8f), roof);
            Box("Permit desk", new Vector3(3.2f, .48f, 61.8f), new Vector3(2.6f, .96f, 1.04f), timber);
            var papers = Target("Forged permit packet", new Vector3(3.2f, 1.06f, 61.7f), marker);
            Box("Manager meeting desk", new Vector3(7.1f, .48f, 64.75f), new Vector3(2.7f, .96f, 1.1f), timber);
            var record = Target("Record the managers here", new Vector3(7.1f, 1.12f, 62.9f), marker);
            var voice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ForestRecovery/Audio/DispatchMeeting.wav");
            if (voice != null)
            {
                operation.meetingAudio = record.gameObject.AddComponent<AudioSource>();
                operation.meetingAudio.clip = voice;
                operation.meetingAudio.playOnAwake = false;
                operation.meetingAudio.volume = .66f;
            }
            Box("Drainage route boulder", new Vector3(-14, .58f, 60.1f), new Vector3(4.1f, 1.26f, 2.2f), roof);
            Box("Radio table", new Vector3(-28.6f, .45f, 70.1f), new Vector3(1.1f, .9f, .7f), timber);
            var exit = Target("Creek ranger radio", new Vector3(-28.6f, 1f, 70.1f), marker);
            Checkpoint("Creek extraction marker", new Vector3(-28.6f, 0f, 69.15f));

            operation.bushes = new[] { new Vector3(-7.2f, 0, 10.4f), new Vector3(-11.2f, 0, 16.8f),
                new Vector3(-8.6f, 0, 30f), new Vector3(7.7f, 0, 34.5f), new Vector3(-3.7f, 0, 41.7f),
                new Vector3(9f, 0, 50f), new Vector3(-11.5f, 0, 57.7f),
                new Vector3(-18, 0, 61.8f), new Vector3(-22.8f, 0, 69.3f) }
                .Select(p => Bush(p, leaf, expansion)).ToArray();

            AddForestEdges(expansion);
            AddRain(operation, mission, expansion);
            foreach (var previous in mission.workers)
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
            mission.workers = PopulateWorkers(out var loader, out var driver, out var belt, out var mechanic);
            operation.generatorResponder = mechanic;

            var lures = mission.animal.lures.ToList();
            foreach (var point in new[] { new Vector3(-13, 1.6f, 19.1f), new Vector3(15, 1.6f, 30.6f),
                new Vector3(18.5f, 1.6f, 47.3f), new Vector3(13.2f, 1.6f, 56.5f) })
                lures.Add(Target("Bird lure", point, marker));
            mission.animal.lures = lures.ToArray();

            operation.tasks = new[]
            {
                Task(1, WorksiteOperation.ActionKind.Photo, "Photo 1/3 from lookout [F]", first),
                Task(1, WorksiteOperation.ActionKind.Photo, "Photo 2/3 protected line [F]", second),
                Task(1, WorksiteOperation.ActionKind.Photo, "Photo 3/3 tagged logs [F]", third),
                Task(1, WorksiteOperation.ActionKind.Take, "Take parked loader key [E]", machineKey, response: loader),
                Task(1, WorksiteOperation.ActionKind.Cross, "Reach the yard checkpoint [E]", camp, camp),
                Task(2, WorksiteOperation.ActionKind.Take, "Take parked hauler keys [E]", vehicleKey, response: driver),
                Task(2, WorksiteOperation.ActionKind.ShutDown, "Stop the conveyor [E]", conveyor, response: belt),
                Task(2, WorksiteOperation.ActionKind.Cross, "Reach dispatch checkpoint [E]", compound, compound),
                Task(3, WorksiteOperation.ActionKind.Take, "Collect forged permits [E]", papers),
                Task(3, WorksiteOperation.ActionKind.Record, "Record the meeting [hold E]", record),
                Task(3, WorksiteOperation.ActionKind.Extract, "Report from creek radio [E]", exit)
            };

            MissionOneModels.Apply(mission, expansion);
            MissionOneMap.Apply(mission, layout, expansion);
            MissionOneMap.BakeNavigation(layout);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Mission 1 scene could not save.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(item => item.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"Mission 1 saved with {mission.workers.Length} NPCs and {operation.tasks.Length} mission steps.");
        }

        private static WorksiteOperation.Task Task(int phase, WorksiteOperation.ActionKind kind, string label, Transform target,
            Transform checkpoint = null, LoggingWorker response = null) =>
            new WorksiteOperation.Task
            {
                phase = phase, action = kind, label = label, target = target,
                checkpoint = checkpoint, responder = response
            };

        private static Transform Node(string name, Vector3 position, Transform parent)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.position = position;
            return point;
        }

        internal static BoxCollider Bush(Vector3 point, Material leaves, Transform parent)
        {
            var root = Node("Crouch in bushes for concealment", point, parent);
            var volume = root.gameObject.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.center = Vector3.up * .63f;
            volume.size = new Vector3(2.55f, 1.25f, 1.9f);
            foreach (var offset in new[] { new Vector3(-.68f, .45f, .08f), new Vector3(0, .68f, -.1f),
                new Vector3(.64f, .40f, .14f) })
                Shape("Cover foliage", PrimitiveType.Sphere, point + offset, new Vector3(1.6f, 1.1f, 1.95f), leaves, root, false);
            return volume;
        }

        internal static void LogStack(Vector3 point, Material fallback, Transform root)
        {
            const string art = "Assets/ForestRecovery/Art/CutTimber/";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(art + "Log.asset");
            var bark = AssetDatabase.LoadAssetAtPath<Material>(art + "LogBark.mat");
            var grain = AssetDatabase.LoadAssetAtPath<Material>(art + "CutGrain.mat");
            for (int i = 0; i < 4; i++)
            {
                var log = Shape("Stacked timber", PrimitiveType.Cylinder,
                    point + new Vector3(0, i < 3 ? .31f : .85f, i < 3 ? (i-1) * .57f : 0),
                    new Vector3(.67f, 1.65f, .67f), fallback, root);
                log.transform.rotation = Quaternion.Euler(0, 0, 90);
                if (mesh == null || bark == null || grain == null) continue;
                log.GetComponent<MeshFilter>().sharedMesh = mesh;
                log.GetComponent<MeshRenderer>().sharedMaterials = new[] { bark, grain };
            }
        }

        internal static void Vehicle(string name, Vector3 p, Material paint, Material rubber, Transform root)
        {
            Shape(name, PrimitiveType.Cube, p + Vector3.up * .82f, new Vector3(2.4f, 1.05f, 4.7f), paint, root);
            Shape("Cab", PrimitiveType.Cube, p + new Vector3(0, 1.75f, .88f), new Vector3(1.9f, 1.05f, 1.7f), rubber, root);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var wheel = Shape("Tyre", PrimitiveType.Cylinder, p + new Vector3(x*1.17f, .48f, z*1.40f),
                    new Vector3(.94f, .23f, .94f), rubber, root, false);
                wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
        }

        private static void AddForestEdges(Transform root)
        {
            string[] names = { "TallAlder", "SilverBirch", "SpreadingOak", "FieldMaple" };
            for (int i = 0; i < 24; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ForestRecovery/Art/ForestTrees/{names[i % 4]}.prefab");
                if (prefab == null) continue;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                float x = i < 12 ? -35f + i % 3 * 2.1f : 33f - i % 3 * 2.1f;
                tree.transform.SetPositionAndRotation(new Vector3(x, 0, 3f + i % 12 * 6.12f),
                    Quaternion.Euler(0, i * 54f, 0));
                tree.transform.localScale *= .55f + i % 3 * .07f;
            }
        }

        internal static void AddRain(WorksiteOperation operation, WorksiteMission mission, Transform root)
        {
            var sky = new Color(.29f, .37f, .40f);
            mission.missionCamera.backgroundColor = sky;
            mission.missionCamera.farClipPlane = 120f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.40f, .49f, .53f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = sky;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 91f;
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.intensity = .76f;
                RenderSettings.sun.color = new Color(.73f, .83f, 1f);
            }

            var emitter = Node("Rain follows ranger", mission.startPoint.position + Vector3.up * 13f, root);
            emitter.rotation = Quaternion.Euler(88f, 0f, -8f);
            var particles = emitter.gameObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.startLifetime = 1.32f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(13f, 19f);
            main.startSize = new ParticleSystem.MinMaxCurve(.017f, .033f);
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 510f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 27f, .35f);
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 4f;
            renderer.velocityScale = .05f;
            renderer.sharedMaterial = Material("Rain streaks", new Color(.51f, .65f, .76f));
            operation.rain = emitter;

            var rainClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ForestRecovery/Audio/WorksiteRain.wav");
            if (rainClip != null)
            {
                var source = emitter.gameObject.AddComponent<AudioSource>();
                source.clip = rainClip;
                source.playOnAwake = true;
                source.loop = true;
                source.volume = .23f;
            }
        }

        private static LoggingWorker[] PopulateWorkers(out LoggingWorker loader, out LoggingWorker driver,
            out LoggingWorker belt, out LoggingWorker mechanic)
        {
            var worker = Material("Felling worker rainwear", new Color(.64f, .34f, .08f));
            var guard = Material("Unarmed guards rainwear", new Color(.13f, .22f, .26f));
            var hardhat = Material("Work crew helmet", new Color(.91f, .62f, .18f));
            var guardHat = Material("Guard cap", new Color(.32f, .40f, .42f));
            var officers = Material("Dispatch managers", new Color(.41f, .25f, .45f));
            var actors = new List<LoggingWorker>(40);

            LoggingWorker Add(string name, Vector3 p, bool security, bool patrol = true, bool management = false)
            {
                float yaw = security ? 0f : 90f;
                Vector3[] path = patrol ? new[] { p + new Vector3(security ? 1.4f : 1.9f, 0, 1.7f), p } : Array.Empty<Vector3>();
                var npc = Worker(name, management ? officers : (security ? guard : worker),
                    security ? guardHat : hardhat, p, yaw, path);
                npc.viewDistance = security ? 9.6f : 6.4f;
                npc.viewAngle = security ? 81f : 66f;
                npc.detectionSeconds = security ? 1.85f : 2.25f;
                npc.walkSpeed = security ? 1.9f : 1.38f;
                actors.Add(npc);
                return npc;
            }

            loader = Add("Cutline loader operator", new Vector3(-13, 0, 19.0f), false);
            for (int i = 0; i < 13; i++)
                Add("Cutline crew " + (i + 2), new Vector3(5f + i % 5 * 2.12f, 0, 1.6f + i / 5 * 5.2f), false, i % 3 != 1);
            for (int i = 0; i < 4; i++)
                Add("Cutline guard " + (i + 1), new Vector3(5.5f + i % 2 * 8.5f, 0, 12.5f + i / 2 * 4f), true);
            driver = Add("Hauler driver", new Vector3(16.6f, 0, 34.2f), false);
            belt = Add("Conveyor operator", new Vector3(18.9f, 0, 46.5f), false);
            mechanic = Add("Yard electrician", new Vector3(-10.6f, 0, 40.4f), false);
            for (int i = 0; i < 3; i++)
                Add("Transport worker " + (i + 4), new Vector3(25f + i * 2.2f, 0, 34.8f + i * 2.9f), false);
            for (int i = 0; i < 8; i++)
                Add("Transport guard " + (i + 1), new Vector3(5.3f + i % 4 * 5.8f, 0, 28.7f + i / 4 * 18.6f), true);
            for (int i = 0; i < 6; i++)
                Add("Restricted guard " + (i + 1), new Vector3(12.5f + i % 3 * 3.8f, 0, 53.5f + i / 3 * 8.0f), true);
            Add("Site manager", new Vector3(6.1f, 0, 65.7f), false, false, true).viewDistance = 2f;
            Add("Dispatch lead", new Vector3(7.8f, 0, 65.7f), false, false, true).viewDistance = 2f;
            return actors.ToArray();
        }
    }
}
