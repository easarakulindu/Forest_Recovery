using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static ForestRecovery.Editor.ForestPrototypeBuilder;

namespace ForestRecovery.Editor
{
    public static class WorksiteMissionBuilder
    {
        public const string WorksitePath = "Assets/ForestRecovery/Scenes/WorksiteRecon.unity";

        [MenuItem("Forest Recovery/Open Worksite Recon")]
        public static void OpenMission()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(WorksitePath)) EditorSceneManager.OpenScene(WorksitePath);
            else CreateScene();
        }

        // Keeps an already-authored scene safe when a teammate starts editing the level.
        public static void CreateScene()
        {
            if (File.Exists(WorksitePath)) throw new InvalidOperationException("Worksite Recon already exists.");
            CreateStructure(out Camera camera);
            var mission = new GameObject("Worksite Recon / mission + HUD").AddComponent<WorksiteMission>();
            mission.missionCamera = camera;
            mission.ranger = AddRanger(camera);
            mission.ranger.allowCrouch = true;
            mission.ranger.allowJump = true;
            AddCameraFollow(camera, mission.ranger);
            mission.followCamera = camera.GetComponent<RangerCamera>();
            mission.followCamera.ranger = mission.ranger;
            mission.followCamera.distance = 6.2f;

            var environment = new GameObject("Worksite greybox").transform;
            var moss = Material("Healthy moss", new Color(0.25f, 0.43f, 0.28f));
            var earth = Material("Damaged earth", new Color(0.48f, 0.36f, 0.24f));
            var bark = Material("Bark", new Color(0.28f, 0.20f, 0.13f));
            var canopy = Material("Canopy", new Color(0.15f, 0.36f, 0.23f));
            var stone = Material("Stone", new Color(0.43f, 0.49f, 0.46f));
            var gold = Material("Seed gold", new Color(1f, 0.76f, 0.19f));
            var teal = Material("Worksite teal", new Color(0.14f, 0.68f, 0.67f));
            var trail = Material("Worksite trail", new Color(0.41f, 0.43f, 0.31f));
            var workerClothes = Material("Worker jacket", new Color(0.35f, 0.42f, 0.68f));
            var dark = Material("Ranger boots", new Color(0.13f, 0.20f, 0.19f));

            Shape("Forest floor", PrimitiveType.Cube, new Vector3(-8.5f, -0.3f, 3), new Vector3(17, 0.6f, 36), moss, environment);
            Shape("Worksite floor", PrimitiveType.Cube, new Vector3(8.5f, -0.3f, 3), new Vector3(17, 0.6f, 36), earth, environment);
            Shape("Lookout footpath", PrimitiveType.Cube, new Vector3(-5, 0.005f, -2), new Vector3(2.4f, 0.015f, 19), trail, environment, false);
            Shape("North ridge", PrimitiveType.Cube, new Vector3(0, 0.8f, 20.5f), new Vector3(34, 1.6f, 1), stone, environment);
            Shape("South ridge", PrimitiveType.Cube, new Vector3(0, 0.8f, -14.5f), new Vector3(34, 1.6f, 1), stone, environment);
            Shape("West ridge", PrimitiveType.Cube, new Vector3(-16.5f, 0.8f, 3), new Vector3(1, 1.6f, 36), stone, environment);
            Shape("East ridge", PrimitiveType.Cube, new Vector3(16.5f, 0.8f, 3), new Vector3(1, 1.6f, 36), stone, environment);

            Vector3[] trees = { new Vector3(-8, 0, -10), new Vector3(-11, 0, -8), new Vector3(-12, 0, -1),
                new Vector3(-10, 0, 7), new Vector3(-14, 0, 10), new Vector3(-8, 0, 15),
                new Vector3(-2, 0, 17), new Vector3(2, 0, 16), new Vector3(15, 0, -7) };
            foreach (var point in trees) Tree("Forest pine", point, 1f, bark, canopy, environment);
            Shape("Low cover / timber barrier", PrimitiveType.Cube, new Vector3(0, 0.58f, 4), new Vector3(0.72f, 1.16f, 3.6f), bark, environment);
            var crossbeam = Shape("Low timber crossing / hold Ctrl", PrimitiveType.Cylinder,
                new Vector3(-5f, 1.47f, -5.6f), new Vector3(0.5f, 1.75f, 0.5f), bark, environment);
            crossbeam.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Shape("Crossing support west", PrimitiveType.Cube, new Vector3(-6.65f, 0.62f, -5.6f),
                new Vector3(0.42f, 1.24f, 0.7f), stone, environment);
            Shape("Crossing support east", PrimitiveType.Cube, new Vector3(-3.35f, 0.62f, -5.6f),
                new Vector3(0.42f, 1.24f, 0.7f), stone, environment);
            Shape("Lookout wall", PrimitiveType.Cube, new Vector3(-2, 1f, -3), new Vector3(0.8f, 2, 4), stone, environment);
            Shape("Guarded key station", PrimitiveType.Cube, new Vector3(3.35f, 0.48f, 3.3f), new Vector3(1.2f, 0.96f, 1.6f), dark, environment);
            Shape("Cabin", PrimitiveType.Cube, new Vector3(6.4f, 1.25f, 6), new Vector3(3.4f, 2.5f, 3.4f), bark, environment);
            Shape("Cabin roof", PrimitiveType.Cube, new Vector3(6.4f, 2.55f, 6), new Vector3(4f, 0.3f, 4f), dark, environment);
            Shape("Vehicle placeholder", PrimitiveType.Cube, new Vector3(13.6f, 0.75f, 5.2f), new Vector3(2, 1.5f, 4), dark, environment);
            Shape("Scrap pile cover", PrimitiveType.Cube, new Vector3(13.4f, 0.55f, -3), new Vector3(2.8f, 1.1f, 2.6f), stone, environment);

            mission.startPoint = Point("Mission start", new Vector3(-5, 0.08f, -10), 0f);
            mission.ranger.transform.SetPositionAndRotation(mission.startPoint.position, mission.startPoint.rotation);
            mission.checkpoint = Point("Lookout checkpoint", new Vector3(-5, 0.08f, 4.45f), 0f);
            mission.extraction = Point("Extraction", new Vector3(-6, 0.08f, -10.4f), 0f);
            Shape("Lookout ring", PrimitiveType.Cylinder, new Vector3(-5, 0.025f, 4.45f), new Vector3(1.9f, 0.025f, 1.9f), teal, environment, false);
            Shape("Extraction ring", PrimitiveType.Cylinder, new Vector3(-6, 0.025f, -10.4f), new Vector3(2.3f, 0.025f, 2.3f), teal, environment, false);
            mission.keyPickup = Shape("Logging key", PrimitiveType.Cube, new Vector3(2.7f, 1.12f, 3.3f),
                new Vector3(0.36f, 0.18f, 0.6f), gold, environment, false);

            Shape("Evidence screen / climb or go around", PrimitiveType.Cube, new Vector3(-3.8f, 1.13f, 8.6f), new Vector3(6.0f, 2.26f, 0.7f), bark, environment);
            var lookout = AddLookout(environment, bark, canopy, teal);
            mission.climber = mission.ranger.gameObject.AddComponent<RangerTreeClimber>();
            mission.climber.ranger = mission.ranger;
            mission.climber.trees = new[] { lookout };
            mission.animal = AddBird(environment, dark, gold, teal);

            mission.evidenceSubject = Point("Evidence / photographed clearing", new Vector3(-3.65f, 1.10f, 11.4f), 0f);
            foreach (var point in new[] { new Vector3(-3.65f, 0.22f, 11.4f), new Vector3(-4.8f, 0.22f, 12.5f), new Vector3(-2.3f, 0.22f, 12.2f) })
                Shape("Fresh logging stump", PrimitiveType.Cylinder, point, new Vector3(0.95f, 0.22f, 0.95f), bark, environment);
            var log = Shape("Felled timber", PrimitiveType.Cylinder, new Vector3(-3.7f, 0.38f, 13.4f), new Vector3(0.72f, 2.1f, 0.72f), bark, environment);
            log.transform.rotation = Quaternion.Euler(0, 0, 90);

            mission.workers = new[]
            {
                Worker("Camp worker", workerClothes, gold, new Vector3(4.6f, 0, 4.1f), -90f,
                    new Vector3(3.1f, 0, 5.4f), new Vector3(4.35f, 0, 2.0f), new Vector3(9.8f, 0, 1.4f), new Vector3(10.8f, 0, 10.5f), new Vector3(3.0f, 0, 10.5f)),
                Worker("Loading worker", workerClothes, gold, new Vector3(7.8f, 0, 11.4f), -90f,
                    new Vector3(2.7f, 0, 11.4f), new Vector3(2.7f, 0, 6.6f), new Vector3(5.6f, 0, 8.8f), new Vector3(12.2f, 0, 10.2f)),
            };
            BakeNavigation(environment);
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), WorksitePath))
                throw new IOException("Unable to save Worksite Recon.");
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != WorksitePath).ToList();
            scenes.Add(new EditorBuildSettingsScene(WorksitePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static ClimbableTree AddLookout(Transform environment, Material bark, Material canopy, Material teal)
        {
            Vector3 origin = new Vector3(-6.5f, 0f, 7.85f);
            var root = new GameObject("Climbable lookout tree").AddComponent<ClimbableTree>();
            root.transform.SetParent(environment);
            Tree("Lookout tree", origin + Vector3.forward * 0.40f, 1.7f, bark, canopy, root.transform);
            Shape("Lookout platform", PrimitiveType.Cube, new Vector3(-5.8f, 3.02f, 7.39f), new Vector3(1.65f, 0.22f, 1.22f), bark, root.transform);
            for (int i = 0; i < 7; i++)
                Shape("Climbing hold", PrimitiveType.Cube, new Vector3(-5.8f, 0.4f + 0.42f * i, 6.92f), new Vector3(0.83f, 0.09f, 0.24f), teal, root.transform, false);
            root.foot = Point("Climb start", new Vector3(-5.8f, 0.05f, 6.28f), 0f);
            root.railTop = Point("Upper rail", new Vector3(-5.8f, 3.28f, 6.28f), 0f);
            root.perch = Point("Perch", new Vector3(-5.8f, 3.28f, 7.35f), 0f);
            root.foot.SetParent(root.transform);
            root.railTop.SetParent(root.transform);
            root.perch.SetParent(root.transform);
            return root;
        }

        private static AnimalDistraction AddBird(Transform environment, Material feathers, Material gold, Material teal)
        {
            var animal = new GameObject("Bird companion / distraction").AddComponent<AnimalDistraction>();
            animal.roost = Point("Bird roost", new Vector3(-7.25f, 2.8f, -8f), 0f);
            animal.bird = Point("Bird", animal.roost.position, 0f);
            Shape("Bird body", PrimitiveType.Sphere, animal.bird.position, new Vector3(0.37f, 0.28f, 0.62f), feathers, animal.bird, false);
            Shape("Bird wings", PrimitiveType.Cube, animal.bird.position, new Vector3(1.04f, 0.07f, 0.31f), feathers, animal.bird, false);
            Shape("Bird bill", PrimitiveType.Sphere, animal.bird.position + new Vector3(0f, 0.06f, 0.33f), new Vector3(0.16f, 0.12f, 0.25f), gold, animal.bird, false);
            animal.lures = new[] { Point("South bird lure", new Vector3(12.4f, 1.8f, 0.8f), 0f),
                Point("North bird lure", new Vector3(9.9f, 1.8f, 13.7f), 0f) };
            foreach (Transform lure in animal.lures)
            {
                Shape("Lure post", PrimitiveType.Cylinder, lure.position + Vector3.down * 0.9f, new Vector3(0.14f, 0.9f, 0.14f), feathers, environment, false);
                Shape("Lure marker", PrimitiveType.Sphere, lure.position, Vector3.one * 0.38f, teal, environment, false);
            }
            return animal;
        }

        private static void BakeNavigation(Transform environment)
        {
            const string path = "Assets/ForestRecovery/Scenes/WorksiteReconNavMesh.asset";
            var surface = environment.gameObject.AddComponent<NavMeshSurface>();
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << 0;
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("Worksite NavMesh bake produced no data.");
            var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (existing != null)
            {
                surface.RemoveData();
                EditorUtility.CopySerialized(surface.navMeshData, existing);
                surface.navMeshData = existing;
                surface.AddData();
            }
            else AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        private static Transform Point(string name, Vector3 position, float yaw)
        {
            var point = new GameObject(name).transform;
            point.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return point;
        }

        private static LoggingWorker Worker(string name, Material clothes, Material helmet, Vector3 start, float yaw, params Vector3[] route)
        {
            var actor = Point(name, start, 0f);
            // Both actor roots use Ignore Raycast. Primitive actor models have no physical colliders.
            actor.gameObject.layer = 2;
            Shape("Worker uniform", PrimitiveType.Capsule, start + Vector3.up * 0.8f, new Vector3(0.68f, 0.64f, 0.61f), clothes, actor, false);
            Shape("Helmet", PrimitiveType.Sphere, start + Vector3.up * 1.53f, new Vector3(0.55f, 0.45f, 0.61f), helmet, actor, false);
            Shape("Look direction / visor", PrimitiveType.Cube, start + new Vector3(0, 1.52f, 0.29f), new Vector3(0.43f, 0.09f, 0.22f), clothes, actor, false);
            var lamp = Shape("Suspicion lamp", PrimitiveType.Sphere, start + Vector3.up * 2.03f, Vector3.one * 0.22f, helmet, actor, false);
            actor.rotation = Quaternion.Euler(0, yaw, 0);
            var worker = actor.gameObject.AddComponent<LoggingWorker>();
            var routeRoot = new GameObject(name + " / patrol route").transform;
            worker.waypoints = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                var point = Point("Waypoint " + (i + 1), route[i], 0f);
                point.SetParent(routeRoot);
                worker.waypoints[i] = point;
            }
            worker.SetStatusLamp(lamp.GetComponent<Renderer>());
            return worker;
        }
    }
}
