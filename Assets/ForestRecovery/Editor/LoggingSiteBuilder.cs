using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ForestRecovery.Editor.ForestPrototypeBuilder;
using Object = UnityEngine.Object;
using Task = ForestRecovery.WorksiteOperation.Task;
using Action = ForestRecovery.WorksiteOperation.ActionKind;
using Gate = ForestRecovery.WorksiteOperation.Gate;

namespace ForestRecovery.Editor
{
    // Builds the linear Mission 1 greybox: one valley route carved into noise-shaped hills,
    // running through the cutline, the loading yard and campsite, and the leaders' camp,
    // with a separate escape valley that opens after the recording.
    internal sealed class LoggingSiteBuilder
    {
        internal const string ScenePath = "Assets/ForestRecovery/Scenes/Mission01_LoggingSite.unity";
        private const string NavMeshPath = "Assets/ForestRecovery/Scenes/Mission01_LoggingSiteNavMesh.asset";
        private const string Generated = "Assets/ForestRecovery/Generated/LoggingSite/";
        private const string Nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";

        // Walkable ground is world y = 0. The terrain sits below it so hills rise and the gorge drops.
        private static readonly Vector3 TerrainOrigin = new(-95f, -12f, -135f);
        private static readonly Vector3 TerrainSize = new(190f, 40f, 270f);
        private const int HeightResolution = 513;
        private const int SplatResolution = 512;
        internal const float RavineX = 40f;
        private const float RavineHalfWidth = 6f;
        internal const float FallLimit = -3f;

        // Route nodes: x, z, half width of the walkable valley.
        private static readonly Vector3[] MainRoute =
        {
            new(-46f, -106f, 4f), new(-34f, -90f, 3.2f), new(-19f, -72f, 3f), new(2f, -52f, 3f),
            new(8f, -31f, 3f), new(10f, -12f, 3.4f), new(11f, 3f, 3.4f), new(19f, 10f, 3.4f),
            new(31f, 3f, 3.2f), new(49f, 3f, 3.2f), new(64f, -6f, 4f), new(73f, 22f, 4f),
            new(75f, 60f, 4f), new(66f, 96f, 4f), new(40f, 108f, 3.5f), new(15f, 92f, 3f),
            new(5f, 82f, 3f), new(-6f, 72f, 3f), new(-19f, 65f, 3.4f), new(-36f, 62f, 3.4f),
        };
        private static readonly Vector3[] EscapeRoute =
        {
            new(-50f, 50f, 3.6f), new(-55f, 24f, 3.6f), new(-65f, -10f, 3.6f), new(-71f, -35f, 3.6f),
            // The elephant carries the ranger out this way.
            new(-74f, -60f, 3.6f), new(-76f, -84f, 3.6f),
        };
        // Clearings: x, z, radius.
        private static readonly Vector3[] Clearings =
        {
            new(-46f, -106f, 13f), new(2f, -52f, 12f), new(19f, 10f, 13f), new(64f, -6f, 15f),
            new(40f, 108f, 15f), new(-71f, -35f, 10f),
        };
        private static readonly Rect Compound = Rect.MinMaxRect(-78f, 49f, -19f, 92f);

        private readonly List<LoggingWorker> personnel = new();
        private readonly List<Gate> gates = new();
        private readonly List<Transform> rollers = new();
        private readonly List<BoxCollider> bushes = new();
        private Material gravel, iron, canvas, shade, timber, marker, amber, paper, foliage, stone, fire;

        [MenuItem("Forest Recovery/Open Mission 1 (Logging Site)", priority = 0)]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else Build();
        }

        [MenuItem("Forest Recovery/Rebuild Mission 1 Logging Site (greybox)", priority = 1)]
        public static void Rebuild()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild the logging site?",
                    "This regenerates Mission01_LoggingSite from code and discards manual edits to that scene.",
                    "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        // Batch entry point: -executeMethod ForestRecovery.Editor.LoggingSiteBuilder.Build
        public static void Build()
        {
            Directory.CreateDirectory(Generated);
            CharacterAnimationSetup.Run();
            AssetDatabase.Refresh();
            CreateStructure(out Camera camera);
            var builder = new LoggingSiteBuilder();
            var mission = builder.Assemble(camera);
            var environment = GameObject.Find("Logging site").transform;
            WorksiteMissionBuilder.BakeNavigation(environment, NavMeshPath);
            var scene = SceneManager.GetActiveScene();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the logging site.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(item => item.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"Logging site saved with {mission.workers.Length} NPCs and {mission.operation.tasks.Length} steps.");
        }

        private WorksiteMission Assemble(Camera camera)
        {
            gravel = Material("Logging site trail", new Color(.36f, .30f, .22f));
            iron = Material("Fortress dark steel", new Color(.115f, .155f, .175f));
            canvas = Material("Fortress khaki canvas", new Color(.399f, .377f, .227f));
            shade = Material("Fortress dark canvas", new Color(.279f, .271f, .155f));
            timber = Material("Fortress weathered wood", new Color(.294f, .204f, .123f));
            marker = Material("Fortress route teal", new Color(.22f, .70f, .63f));
            amber = Material("Fortress warning amber", new Color(.81f, .483f, .152f));
            paper = Material("Fortress chart paper", new Color(.81f, .734f, .521f));
            foliage = Material("Rainy bush cover", new Color(.095f, .27f, .17f));
            stone = Material("Logging site boulder", new Color(.42f, .43f, .40f));
            fire = Material("Campfire embers", new Color(1f, .45f, .12f));

            var mission = new GameObject("Mission 1 / logging site + HUD").AddComponent<WorksiteMission>();
            mission.missionCamera = camera;
            mission.fallLimit = FallLimit;
            mission.ranger = AddRanger(camera);
            mission.ranger.allowCrouch = true;
            mission.ranger.allowJump = true;
            AddCameraFollow(camera, mission.ranger);
            mission.followCamera = camera.GetComponent<RangerCamera>();
            mission.followCamera.ranger = mission.ranger;
            mission.followCamera.distance = 6.2f;
            var operation = mission.gameObject.AddComponent<WorksiteOperation>();
            mission.operation = operation;
            operation.mission = mission;
            operation.startConcealed = true;
            operation.title = "THE LOGGING SITE";

            var root = new GameObject("Logging site").transform;
            var cutline = Node("Section 1 - Cutline", root, Vector3.zero);
            var canopy = Node("Transition 1 - Canopy crossing", root, Vector3.zero);
            var yard = Node("Section 2 - Loading yard and campsite", root, Vector3.zero);
            var squeeze = Node("Transition 2 - Rock squeeze", root, Vector3.zero);
            var camp = Node("Section 3 - Leaders' camp", root, Vector3.zero);
            var escape = Node("Section 4 - Escape valley", root, Vector3.zero);

            BuildTerrain(root);
            Trails(root);

            // Section 1: start hidden at the south clearing, then the felling sites at the pool and the ridge clearing.
            mission.startPoint = Node("Mission start (hidden in brush)", cutline, P(-46f, .08f, -103f));
            mission.startPoint.rotation = Quaternion.Euler(0, 35, 0);
            mission.ranger.transform.SetPositionAndRotation(mission.startPoint.position, mission.startPoint.rotation);
            var cutlineTasks = BuildCutline(cutline, mission);

            // Transition 1: the gorge can only be crossed through the treetops, in either direction.
            var trees = BuildCanopy(canopy, out var eastRim, out var vine);
            var ledge = BuildLedge(canopy);
            mission.climber = mission.ranger.gameObject.AddComponent<RangerTreeClimber>();
            mission.climber.ranger = mission.ranger;
            mission.climber.trees = trees.Prepend(cutlineTasks.lookout).ToArray();
            mission.swing = mission.ranger.gameObject.AddComponent<RangerRopeSwing>();
            mission.swing.ranger = mission.ranger;
            mission.swing.ropes = new[] { vine };
            mission.shimmy = mission.ranger.gameObject.AddComponent<RangerLedgeShimmy>();
            mission.shimmy.ranger = mission.ranger;
            mission.shimmy.ledges = new[] { ledge };

            var yardTasks = BuildYard(yard, operation);
            var squeezeExit = BuildSqueeze(squeeze, operation);
            var campTasks = BuildCamp(camp, operation);
            var companion = BuildEscape(escape, operation, campTasks.recordIndex);

            mission.animal = AddBird(cutline);
            ClearWorkersOfObjects();
            LengthenPatrols();
            mission.workers = personnel.ToArray();
            // The dozen nearest the meeting tent give chase.
            operation.pursuers = personnel.OrderBy(w => Vector3.Distance(w.transform.position, campTasks.retry.position))
                .Take(12).ToArray();
            operation.bushes = bushes.ToArray();
            operation.gates = gates.ToArray();
            operation.conveyorRollers = rollers.ToArray();

            operation.tasks = new[]
            {
                Step(1, Action.Photo, "Photo the tagged timber [F]", cutlineTasks.timber),
                Step(1, Action.Photo, "Photo the protected-forest boundary [F]", cutlineTasks.boundary),
                new Task { phase = 1, action = Action.Photo, label = "Photo the felled cutline [F]",
                    target = cutlineTasks.cutline, checkpoint = cutlineTasks.lookoutCheckpoint },
                new Task { phase = 1, action = Action.Reach, label = "Cross the gorge through the treetops",
                    target = eastRim, checkpoint = eastRim },
                Step(2, Action.Carry, "Lift the heavy stone [E]", yardTasks.stone),
                new Task { phase = 2, action = Action.ShutDown, label = "Jam the conveyor with the stone [E]",
                    target = yardTasks.jam, responder = yardTasks.operatorWorker, checkpoint = yardTasks.jamCheckpoint },
                new Task { phase = 2, action = Action.Take, label = "Take the transport keys [E]",
                    target = yardTasks.keys, checkpoint = yardTasks.keysCheckpoint },
                new Task { phase = 2, action = Action.Reach, label = "Slip through the rock squeeze",
                    target = squeezeExit, checkpoint = squeezeExit },
                Step(3, Action.Photo, "Photo the illegal permits [F]", campTasks.permits),
                Step(3, Action.Photo, "Photo the ledger and plan map [F]", campTasks.ledger),
                new Task { phase = 3, action = Action.Record, label = "Record the leaders' meeting [hold E]",
                    target = campTasks.meeting, checkpoint = campTasks.retry },
                Step(4, Action.Escape, "Escape to the forest", companion.clearing),
                Step(4, Action.Extract, "Mount the elephant [E]", companion.saddle),
            };

            MissionOneBuilder.AddRain(operation, mission, root);
            MissionOneModels.ApplyActors(mission);
            return mission;
        }

        // ---------------------------------------------------------------- terrain

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // Fractal Brownian motion: several octaves of Perlin noise give natural hill variation.
        private static float Fbm(float x, float z)
        {
            float sum = 0f, amplitude = .5f, frequency = 1f;
            for (int octave = 0; octave < 4; octave++)
            {
                sum += amplitude * Mathf.PerlinNoise(x * frequency + 31.7f, z * frequency + 12.3f);
                amplitude *= .5f;
                frequency *= 2.03f;
            }
            return sum;
        }

        // Route vectors store world x, world z and half width in x, y and z.
        private static float SegmentDistance(Vector2 p, Vector3 a, Vector3 b)
        {
            Vector2 start = new(a.x, a.y), end = new(b.x, b.y);
            Vector2 line = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(p - start, line) / line.sqrMagnitude);
            return Vector2.Distance(p, start + line * t) - Mathf.Lerp(a.z, b.z, t);
        }

        // Signed distance to the walkable valley. Zero or less is flat, playable ground.
        internal static float RouteDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = float.MaxValue;
            foreach (var route in new[] { MainRoute, EscapeRoute })
                for (int i = 0; i < route.Length - 1; i++)
                    best = Mathf.Min(best, SegmentDistance(p, route[i], route[i + 1]));
            best = Mathf.Min(best, SegmentDistance(p, MainRoute[^1], EscapeRoute[0]));
            foreach (var c in Clearings) best = Mathf.Min(best, Vector2.Distance(p, new Vector2(c.x, c.y)) - c.z);
            Vector2 half = Compound.size * .5f;
            Vector2 offset = new(Mathf.Abs(x - Compound.center.x) - half.x, Mathf.Abs(z - Compound.center.y) - half.y);
            float box = Vector2.Max(offset, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(offset.x, offset.y), 0f);
            return Mathf.Min(best, box);
        }

        internal static float GroundHeight(float x, float z)
        {
            float d = RouteDistance(x, z) + (Mathf.PerlinNoise(x * .09f, z * .09f) - .5f) * 1.4f;
            float h = 0f;
            if (d > 0f)
                h = Smooth01(d / 7f) * 10f + Fbm(x * .028f, z * .028f) * 7f * Smooth01(d / 12f) + Mathf.Min(d, 70f) * .07f;
            float band = Mathf.Abs(x - RavineX);
            if (band < RavineHalfWidth && z > -26f && z < 32f)
            {
                float edge = Smooth01(RavineHalfWidth - band);
                float taper = Smooth01((z + 26f) / 5f) * Smooth01((32f - z) / 5f);
                h = Mathf.Lerp(h, -7f, edge * taper);
            }
            return h;
        }

        private void BuildTerrain(Transform root)
        {
            string dataPath = Generated + "LoggingSiteTerrain.asset";
            AssetDatabase.DeleteAsset(dataPath);
            var data = new TerrainData { heightmapResolution = HeightResolution, alphamapResolution = SplatResolution };
            data.size = TerrainSize;
            var heights = new float[HeightResolution, HeightResolution];
            for (int zi = 0; zi < HeightResolution; zi++)
            for (int xi = 0; xi < HeightResolution; xi++)
            {
                float x = TerrainOrigin.x + TerrainSize.x * xi / (HeightResolution - 1f);
                float z = TerrainOrigin.z + TerrainSize.z * zi / (HeightResolution - 1f);
                heights[zi, xi] = Mathf.Clamp01((GroundHeight(x, z) - TerrainOrigin.y) / TerrainSize.y);
            }
            data.SetHeights(0, 0, heights);

            data.terrainLayers = new[]
            {
                Layer("Moss", new Color(.20f, .33f, .17f), new Color(.29f, .42f, .21f), 6f),
                Layer("Trail", new Color(.36f, .29f, .20f), new Color(.45f, .37f, .26f), 3f),
                Layer("Rock", new Color(.33f, .34f, .32f), new Color(.46f, .46f, .43f), 5f),
                Layer("Mud", new Color(.24f, .18f, .12f), new Color(.31f, .24f, .16f), 4f),
            };
            var splat = new float[SplatResolution, SplatResolution, 4];
            for (int zi = 0; zi < SplatResolution; zi++)
            for (int xi = 0; xi < SplatResolution; xi++)
            {
                float x = TerrainOrigin.x + TerrainSize.x * (xi + .5f) / SplatResolution;
                float z = TerrainOrigin.z + TerrainSize.z * (zi + .5f) / SplatResolution;
                float d = RouteDistance(x, z);
                float steep = Mathf.Abs(GroundHeight(x + .6f, z) - GroundHeight(x - .6f, z))
                    + Mathf.Abs(GroundHeight(x, z + .6f) - GroundHeight(x, z - .6f));
                float rock = Smooth01((steep - 1.1f) / 1.2f);
                float trail = d < .5f ? 1f - Smooth01((d + 1.5f) / 2f) * .4f : 0f;
                float mud = d < 0f && IsWorkedGround(x, z) ? .8f : 0f;
                float moss = Mathf.Max(0f, 1f - rock - trail - mud);
                float total = moss + trail + rock + mud;
                splat[zi, xi, 0] = moss / total;
                splat[zi, xi, 1] = trail / total;
                splat[zi, xi, 2] = rock / total;
                splat[zi, xi, 3] = mud / total;
            }
            data.SetAlphamaps(0, 0, splat);
            AddTerrainTrees(data);
            AssetDatabase.CreateAsset(data, dataPath);

            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Valley terrain (noise generated)";
            terrainObject.transform.SetParent(root, false);
            terrainObject.transform.position = TerrainOrigin;
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.materialTemplate = TerrainMaterial();
            terrain.treeDistance = 140f;
            terrain.treeBillboardDistance = 90f;
            terrain.heightmapPixelError = 4f;
            terrain.drawInstanced = true;

            // The gorge holds a creek. Falling in returns the ranger to the last checkpoint.
            var creek = Material("Logging site creek water", new Color(.16f, .30f, .33f));
            Shape("Gorge creek", PrimitiveType.Cube, P(RavineX, -6.2f, 3f), P(11f, .1f, 58f), creek, root, false);
        }

        private static bool IsWorkedGround(float x, float z) =>
            (x > 14f && x < 32f && z > 0f && z < 20f) || (x > 50f && x < 80f && z > -20f && z < 60f)
            || (x > 25f && x < 55f && z > 95f && z < 122f) || Compound.Contains(new Vector2(x, z));

        private static Material TerrainMaterial()
        {
            string path = Generated + "LoggingSiteTerrain.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static TerrainLayer Layer(string name, Color dark, Color light, float tile)
        {
            string texturePath = Generated + name + "Albedo.png";
            if (!File.Exists(texturePath))
            {
                var texture = new Texture2D(128, 128, TextureFormat.RGB24, false);
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    // Tileable noise: sample a torus so the texture repeats without seams.
                    float u = x / 128f * Mathf.PI * 2f, v = y / 128f * Mathf.PI * 2f;
                    float n = Mathf.PerlinNoise(Mathf.Cos(u) * 2f + 5f, Mathf.Sin(u) * 2f + Mathf.Cos(v) * 2f + 9f) * .6f
                        + Mathf.PerlinNoise(Mathf.Sin(v) * 5f + 3f, Mathf.Cos(u) * 5f + 1f) * .4f;
                    texture.SetPixel(x, y, Color.Lerp(dark, light, n));
                }
                File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(texturePath);
            }
            string layerPath = Generated + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer != null) return layer;
            layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),
                tileSize = new Vector2(tile, tile),
                smoothness = .05f,
            };
            AssetDatabase.CreateAsset(layer, layerPath);
            return layer;
        }

        private static void AddTerrainTrees(TerrainData data)
        {
            var prefabs = new[]
            {
                Nature + "Trees/Fir/Prefabs/UNS_Spruce_01.prefab", Nature + "Trees/Fir/Prefabs/UNS_Spruce_02.prefab",
            }.Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(prefab => prefab != null).ToArray();
            if (prefabs.Length == 0) return;
            data.treePrototypes = prefabs.Select(prefab => new TreePrototype { prefab = prefab }).ToArray();
            var random = new System.Random(1107);
            var instances = new List<TreeInstance>();
            for (float z = TerrainOrigin.z + 2f; z < TerrainOrigin.z + TerrainSize.z - 2f; z += 4.6f)
            for (float x = TerrainOrigin.x + 2f; x < TerrainOrigin.x + TerrainSize.x - 2f; x += 4.6f)
            {
                float px = x + (float)(random.NextDouble() - .5) * 3.6f;
                float pz = z + (float)(random.NextDouble() - .5) * 3.6f;
                float d = RouteDistance(px, pz);
                if (d < 2.5f || d > 42f) continue;
                if (Mathf.Abs(px - RavineX) < RavineHalfWidth + 1.5f && pz > -28f && pz < 34f) continue;
                if (d > 14f && random.NextDouble() < .35) continue;
                float scale = .85f + (float)random.NextDouble() * .6f;
                instances.Add(new TreeInstance
                {
                    position = new Vector3((px - TerrainOrigin.x) / TerrainSize.x, 0f, (pz - TerrainOrigin.z) / TerrainSize.z),
                    prototypeIndex = random.Next(prefabs.Length),
                    widthScale = scale,
                    heightScale = scale * (.9f + (float)random.NextDouble() * .25f),
                    rotation = (float)random.NextDouble() * Mathf.PI * 2f,
                    color = Color.Lerp(new Color(.78f, .82f, .76f), Color.white, (float)random.NextDouble()),
                    lightmapColor = Color.white,
                });
            }
            data.SetTreeInstances(instances.ToArray(), true);
        }

        private void Trails(Transform root)
        {
            foreach (var route in new[] { MainRoute, EscapeRoute })
                for (int i = 0; i < route.Length - 1; i++)
                {
                    Vector3 a = P(route[i].x, 0, route[i].y), b = P(route[i + 1].x, 0, route[i + 1].y);
                    float west = RavineX - RavineHalfWidth - .5f, east = RavineX + RavineHalfWidth + .5f;
                    // The trail stops at each rim: the gorge is crossed through the treetops only.
                    if (Mathf.Min(a.x, b.x) < west && Mathf.Max(a.x, b.x) > east && a.z > -26f && a.z < 32f)
                    {
                        var (lo, hi) = a.x < b.x ? (a, b) : (b, a);
                        Road(root, lo, Vector3.Lerp(lo, hi, (west - lo.x) / (hi.x - lo.x)), 1.5f, gravel);
                        Road(root, Vector3.Lerp(lo, hi, (east - lo.x) / (hi.x - lo.x)), hi, 1.5f, gravel);
                    }
                    else Road(root, a, b, 1.5f, gravel);
                }
        }

        // ---------------------------------------------------------------- section 1

        private (Transform timber, Transform boundary, Transform cutline, Transform lookoutCheckpoint, ClimbableTree lookout)
            BuildCutline(Transform root, WorksiteMission mission)
        {
            foreach (var p in new[] { P(-46f, 0, -103f), P(-41f, 0, -96f), P(-35f, 0, -88f), P(-24f, 0, -76f),
                         P(-8f, 0, -60f), P(-6f, 0, -47f), P(9f, 0, -44f), P(7f, 0, -28f), P(12.5f, 0, -4f),
                         P(14f, 0, 4f), P(13f, 0, 16f) })
                bushes.Add(MissionOneBuilder.Bush(p, foliage, root));

            // Pool clearing: a felling crew is bucking logs. The tagged timber sits on their stack.
            var pool = Material("Logging site creek water", new Color(.16f, .30f, .33f));
            Shape("Clearing pool", PrimitiveType.Cylinder, P(-3f, .02f, -55f), P(6f, .02f, 4.5f), pool, root, false);
            MissionOneBuilder.LogStack(P(4f, 0, -55f), timber, root);
            MissionOneBuilder.LogStack(P(7f, 0, -50f), timber, root);
            var timberTag = Pin("Tagged timber photo", root, P(4f, 1.35f, -55.4f), amber);
            Sign("LOT 14 - TAGGED", root, P(4f, 1.75f, -54.2f), amber, 1.9f);
            Stumps(root, P(2f, 0, -52f), 9, 8f);
            var lookout = Lookout(root, P(-7f, 0f, -48f), 0f);

            // The boundary marker beside the trail into the ridge clearing.
            Box("Boundary post", root, P(12.8f, 1f, -11f), P(.22f, 2f, .22f), marker);
            Sign("PROTECTED FOREST - NO FELLING", root, P(12.8f, 1.75f, -11.12f), marker, 3.1f);
            var boundary = Pin("Protected boundary photo", root, P(12.8f, 1.3f, -11.2f), marker);

            // Ridge clearing: most of the felling happens here, beside the gorge.
            Stumps(root, P(23f, 0, 10f), 16, 7f);
            var cutline = Pin("Felled cutline photo", root, P(25f, 1.0f, 9f), amber);
            var felled = Shape("Freshly felled trunk", PrimitiveType.Cylinder, P(22f, .45f, 14f), P(.9f, 4f, .9f), timber, root);
            felled.transform.rotation = Quaternion.Euler(0, 70, 90);
            MissionOneBuilder.LogStack(P(15f, 0, 15f), timber, root);
            Lamp("Felling crew lantern", root, P(18f, 2.6f, 8f));

            for (int i = 0; i < 4; i++)
            {
                // The third one stands clear of the log stack it used to be stuck in.
                Vector3 p = P(-2f + i * 3.4f, 0, i == 2 ? -58f : -55f + (i % 2) * 5f);
                Person("Felling worker " + (i + 1), root, p, false, 40f + i * 80f, i % 2 == 0);
            }
            Person("Trail worker", root, P(11f, 0, -18f), false, 10f, true, 6f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = P(16f + (i % 3) * 4f, 0, 5f + (i / 3) * 7f);
                Person("Cutline worker " + (i + 1), root, p, false, 200f + i * 50f, i != 2);
            }

            var checkpoint = Node("Checkpoint at the gorge lookout", root, P(29f, .09f, 3f));
            checkpoint.rotation = Quaternion.Euler(0, 90, 0);
            return (timberTag, boundary, cutline, checkpoint, lookout);
        }

        private void Stumps(Transform root, Vector3 center, int count, float spread)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ForestRecovery/Art/CutTimber/Stump.asset");
            var bark = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForestRecovery/Art/CutTimber/LogBark.mat");
            var grain = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForestRecovery/Art/CutTimber/CutGrain.mat");
            var random = new System.Random(count * 31 + (int)center.x);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = center + new Vector3((float)(random.NextDouble() - .5) * spread * 2f, .17f,
                    (float)(random.NextDouble() - .5) * spread * 2f);
                var stump = Shape("Felled tree stump", PrimitiveType.Cylinder, p, P(.85f, .17f, .85f), timber, root);
                if (mesh == null || bark == null || grain == null) continue;
                stump.GetComponent<MeshFilter>().sharedMesh = mesh;
                stump.GetComponent<Renderer>().sharedMaterials = new[] { bark, grain };
            }
        }

        private static ClimbableTree Lookout(Transform root, Vector3 position, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ForestRecovery/Art/LookoutTree/ClimbableSpruceLookout.prefab");
            if (prefab == null) throw new InvalidOperationException("Missing the climbable lookout prefab.");
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            tree.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return tree.GetComponent<ClimbableTree>();
        }

        // ---------------------------------------------------------------- transition 1

        private ClimbableTree[] BuildCanopy(Transform root, out Transform eastRim, out SwingRope rope)
        {
            // The prefab's perch platform sits 0.7 m to the side and 0.86 m in front of its origin.
            var west = Lookout(root, P(32f, 0f, 3.86f), 0f);
            var east = Lookout(root, P(48.425f, 0f, 2.14f), 180f);
            var plank = Material("Canopy plank", new Color(.42f, .30f, .17f));
            var leaves = Material("Canopy leaves", new Color(.13f, .31f, .17f));
            // Two wide treetop platforms; the 5.6 m gap between them needs the vine swing.
            foreach (float x in new[] { 35.51f, 44.94f })
            {
                Box("Treetop platform", root, P(x, 3.02f, 3f), P(3.83f, .22f, 2.2f), plank);
                Shape("Gorge tree trunk", PrimitiveType.Cylinder, P(x, 2.5f, 4.6f), P(.75f, 9.6f, .75f), timber, root);
                Shape("Gorge tree crown", PrimitiveType.Sphere, P(x, 12.4f, 4.4f), P(6f, 4.5f, 6f), leaves, root, false);
                Box("Platform brace", root, P(x, 2.6f, 3.9f), P(.16f, .8f, 1.6f), timber, false);
            }
            // A branch spans the gorge between the two crowns, with the vine hanging from its middle.
            Box("Overhead branch", root, P(40.225f, 11.4f, 4f), P(9.6f, .4f, .4f), timber, false);
            Box("Vine anchor twig", root, P(40.225f, 11.25f, 3.5f), P(.25f, .25f, 1.1f), timber, false);
            var pivot = Node("Vine pivot", root, P(40.225f, 11.1f, 3f));
            pivot.rotation = Quaternion.Euler(0, 90, 0);
            rope = pivot.gameObject.AddComponent<SwingRope>();
            rope.pivot = pivot;
            rope.length = 6f;
            rope.ropeVisual = SwingVine(root, pivot.position);
            rope.stretchVisual = rope.ropeVisual.name == "Vine";
            Sign("TREETOP ROUTE - SWING", root, P(30f, 2.2f, 1.2f), marker, 1.9f, 90f);
            eastRim = Node("Gorge crossed (checkpoint)", root, P(51.5f, .09f, 3f));
            eastRim.rotation = Quaternion.Euler(0, 110, 0);
            return new[] { west, east };
        }

        // A rock fin spans the gorge just north of the treetops. Its south face carries a ledge:
        // walk off either rim beside the fin, catch the ledge, shimmy across and climb out.
        private ShimmyLedge BuildLedge(Transform root)
        {
            const float face = 6.2f, top = .2f;
            var rock = Material("Gorge rock", new Color(.36f, .36f, .33f));
            var fin = Box("Gorge rock fin", root, P(RavineX, -1.5f, face + .6f), P(13f, 15f, 1.2f), rock);
            var lip = Box("Shimmy ledge lip", root, P(RavineX, top - .09f, face - .1f), P(11.4f, .18f, .2f), marker, false);
            if (RockFin(root, P(RavineX, 0f, face)))
            {
                // The Blender model carries the look (ledge included); the box stays as the collider.
                fin.GetComponent<Renderer>().enabled = false;
                lip.GetComponent<Renderer>().enabled = false;
            }
            var ledge = Node("Shimmy ledge", root, P(RavineX, top, face)).gameObject.AddComponent<ShimmyLedge>();
            ledge.transform.rotation = Quaternion.LookRotation(Vector3.back);
            ledge.start = Node("Ledge west end", ledge.transform, P(34.6f, top, face));
            ledge.end = Node("Ledge east end", ledge.transform, P(45.4f, top, face));
            ledge.startExit = Node("Ledge west exit", ledge.transform, P(32.6f, .1f, 5.3f));
            ledge.endExit = Node("Ledge east exit", ledge.transform, P(47.6f, .1f, 5.3f));
            Sign("ROCK LEDGE", root, P(32.6f, 1.6f, 5.9f), marker, 1.4f);
            return ledge;
        }

        // The Blender rock fin (ArtSource/Mission01/create_rock_fin.py): origin at the centre of the
        // ledge face at rim height, rock behind it to the north, ledge top 0.2 m up.
        private static bool RockFin(Transform root, Vector3 faceCentre)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ForestRecovery/Art/RockFin/RockFin.fbx");
            if (model == null)
                return false;
            // Materials first: Scanned() can reimport textures, which would reset a fresh prefab instance.
            var byName = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["FinRock"] = Scanned("Fin rock", "aerial_rocks_02"),
                ["FinLedge"] = Material("Fin ledge", new Color(.72f, .63f, .44f)),
            };
            var fin = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            fin.name = "Gorge rock fin model";
            fin.transform.SetPositionAndRotation(faceCentre, Quaternion.Euler(0f, 180f, 0f));
            foreach (var renderer in fin.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m != null && byName.TryGetValue(m.name, out var mat) ? mat : m).ToArray();
            }
            return true;
        }

        // A URP Lit material from a Poly Haven photo-scanned texture set (CC0) under Art/Textures/PolyHaven.
        private static Material Scanned(string name, string stem)
        {
            string dir = $"Assets/ForestRecovery/Art/Textures/PolyHaven/{stem}/{stem}";
            var normalPath = dir + "_nor_gl_2k.jpg";
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            var material = Material(name, Color.white);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "_Diffuse_2k.jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", .12f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // The Blender vine (ArtSource/Mission01/create_vine.py) hangs 6 m from its origin.
        private static Transform SwingVine(Transform root, Vector3 top)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ForestRecovery/Art/SwingVine/SwingVine.fbx");
            if (model == null)
                return Shape("Vine", PrimitiveType.Cylinder, top + Vector3.down * 3f, P(.09f, 3f, .09f),
                    Material("Hanging vine", new Color(.20f, .36f, .14f)), root, false).transform;
            var vine = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            vine.name = "Swing vine";
            vine.transform.position = top;
            var bloom = Material("Vine bloom", new Color(1f, .55f, .18f));
            bloom.EnableKeyword("_EMISSION");
            bloom.SetColor("_EmissionColor", new Color(.9f, .42f, .1f));
            EditorUtility.SetDirty(bloom);
            var byName = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["VineBark"] = Material("Vine bark", new Color(.30f, .42f, .12f)),
                ["VineLeaf"] = Material("Vine leaf", new Color(.35f, .72f, .18f)),
                ["VineGrip"] = Material("Vine grip", new Color(.80f, .62f, .30f)),
                ["VineBloom"] = bloom,
            };
            foreach (var renderer in vine.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m != null && byName.TryGetValue(m.name, out var mat) ? mat : m).ToArray();
            return vine.transform;
        }

        // ---------------------------------------------------------------- section 2

        private (Transform stone, Transform jam, Transform jamCheckpoint, Transform keys, Transform keysCheckpoint,
            LoggingWorker operatorWorker) BuildYard(Transform root, WorksiteOperation operation)
        {
            // Conveyor and truck loading.
            var paint = Material("Loader and vehicle paint", new Color(.78f, .45f, .09f));
            Box("Conveyor frame", root, P(64f, .73f, -2f), P(10.8f, 1.18f, 1.4f), iron);
            MissionOneModels.Equipment(root, "Conveyor frame", "Conveyor", 180f);
            for (int i = 0; i < 16; i++)
            {
                var roller = Shape("Working roller", PrimitiveType.Cylinder, P(59.1f + .65f * i, 1.37f, -2f),
                    P(.29f, .76f, .29f), iron, root, false);
                roller.transform.rotation = Quaternion.Euler(90, 0, 0);
                Box("Roller marking", roller.transform, roller.transform.position + Vector3.up * .15f, P(.12f, .04f, 1.31f), amber, false);
                rollers.Add(roller.transform);
            }
            var jam = Node("Conveyor intake (jam point)", root, P(60.2f, 1.62f, -2f));
            operation.statusLights = new[] { Box("Conveyor running lamp", root, P(59f, 1.75f, -1.2f), P(.17f, .18f, .14f), amber, false) };
            Sign("LOG CONVEYOR", root, P(64f, 2.3f, -2.8f), amber, 2.4f);

            foreach (var (name, p) in new[] { ("Loading truck A", P(70.5f, 0, 3f)), ("Loading truck B", P(75f, 0, -9f)),
                         ("Parked truck C", P(75.5f, 0, 35f)), ("Parked truck D", P(72.5f, 0, 48f)) })
            {
                MissionOneBuilder.Vehicle(name, p, paint, iron, root);
                MissionOneModels.Vehicle(root, name, "Hauler", 180f);
            }
            foreach (var p in new[] { P(56f, 0, -15f), P(69f, 0, -16f), P(57f, 0, 6f), P(76f, 0, 0f), P(70f, 0, 24f),
                         P(78f, 0, 54f), P(70f, 0, 80f) })
                MissionOneBuilder.LogStack(p, timber, root);

            // The heavy stone sits in a rock pile at the yard edge.
            foreach (var p in new[] { P(53.5f, .5f, -13f), P(52.4f, .4f, -11f), P(55.2f, .35f, -14f) })
                Shape("Rock pile boulder", PrimitiveType.Sphere, p, P(1.4f, 1f, 1.3f), stone, root);
            var heavy = Shape("Heavy stone", PrimitiveType.Sphere, P(54.6f, .45f, -10.6f), P(.85f, .75f, .8f), stone, root, false).transform;

            foreach (var p in new[] { P(52f, 0, -4f), P(55f, 0, -16f), P(72f, 0, -17f), P(72.5f, 0, 10f), P(71f, 0, 40f),
                         P(74.5f, 0, 70f), P(68f, 0, 90f) })
                bushes.Add(MissionOneBuilder.Bush(p, foliage, root));

            var belt = Person("Conveyor operator", root, P(62f, 0, -.4f), false, 180f, false, 5f);
            Person("Conveyor loader A", root, P(66.5f, 0, -.4f), false, 160f, true, 5f);
            Person("Conveyor loader B", root, P(69.5f, 0, -3.6f), false, 270f, true, 5f);
            Person("Truck driver A", root, P(72.8f, 0, 1.5f), false, 250f, true);
            Person("Truck driver B", root, P(73f, 0, -11f), false, 300f, false);
            Person("Yard guard 1", root, P(58f, 0, -10f), true, 90f, true, 0f, P(70f, 0, -14f));
            Person("Yard guard 2", root, P(66f, 0, 6f), true, 300f, true, 0f, P(56f, 0, 4f));
            Person("Yard guard 3", root, P(74f, 0, 16f), true, 0f, true, 0f, P(74f, 0, 42f));
            Person("Road guard 1", root, P(73.5f, 0, 64f), true, 200f, true, 0f, P(70f, 0, 88f));
            Person("Truck driver C", root, P(74f, 0, 36.5f), false, 90f, false);

            // Workers' campsite: two campfires with resting crews, a crew shelter and the dispatch hut.
            foreach (var (center, count) in new[] { (P(39f, 0, 104f), 7), (P(33f, 0, 113f), 8) })
            {
                Shape("Campfire", PrimitiveType.Cylinder, center + Vector3.up * .12f, P(1f, .12f, 1f), fire, root, false);
                Lamp("Campfire glow", root, center + Vector3.up * .9f);
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 360f / count;
                    Vector3 seat = center + Quaternion.Euler(0, angle, 0) * Vector3.forward * 2.3f;
                    Box("Log seat", root, seat + Vector3.down * .05f, P(.7f, .4f, .5f), timber, false);
                    Person("Resting worker " + (personnel.Count + 1), root, seat, false, angle + 180f, false, 4.4f);
                }
            }
            Shelter("Crew shelter", "CREW REST", root, P(47f, 0, 116f));
            Shelter("Dispatch hut", "DISPATCH", root, P(47f, 0, 100f));
            Box("Key desk", root, P(47f, .44f, 100.6f), P(1.6f, .88f, .83f), timber);
            var keys = Pin("Ring of transport keys", root, P(47f, 1.02f, 100.3f), amber);
            foreach (var p in new[] { P(29f, 0, 102f), P(34f, 0, 119f), P(44f, 0, 120f) })
                Prism("Crew A-frame tent", root, p, 3f, 1.9f, 3.6f, canvas);
            foreach (var p in new[] { P(36f, 0, 96f), P(52f, 0, 108f), P(27f, 0, 109f), P(21f, 0, 96f) })
                bushes.Add(MissionOneBuilder.Bush(p, foliage, root));
            Person("Camp guard 1", root, P(44f, 0, 95f), true, 270f, true, 0f, P(30f, 0, 98f));
            Person("Camp guard 2", root, P(52f, 0, 112f), true, 180f, true, 0f, P(46f, 0, 120f));

            var jamCheckpoint = Node("Checkpoint on the log road", root, P(73.5f, .09f, 22f));
            var keysCheckpoint = Node("Checkpoint past the campsite", root, P(18f, .09f, 94f));
            keysCheckpoint.rotation = Quaternion.Euler(0, 230, 0);
            return (heavy, jam, jamCheckpoint, keys, keysCheckpoint, belt);
        }

        // A tent with a triangular cross-section: ridge along z, closed ends.
        private static GameObject Prism(string name, Transform root, Vector3 floor, float width, float height, float length, Material material)
        {
            float w = width / 2f, l = length / 2f;
            var vertices = new[]
            {
                new Vector3(-w, 0, -l), new Vector3(w, 0, -l), new Vector3(0, height, -l),
                new Vector3(-w, 0, l), new Vector3(w, 0, l), new Vector3(0, height, l),
            };
            var triangles = new[]
            {
                0, 2, 1, 3, 4, 5,            // front and back
                0, 3, 5, 0, 5, 2,            // left roof
                1, 2, 5, 1, 5, 4,            // right roof
                0, 1, 4, 0, 4, 3,            // floor
            };
            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            var tent = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            tent.transform.SetParent(root, false);
            tent.transform.position = floor;
            tent.GetComponent<MeshFilter>().sharedMesh = mesh;
            tent.GetComponent<MeshRenderer>().sharedMaterial = material;
            var box = tent.GetComponent<BoxCollider>();
            box.center = new Vector3(0, height / 2f, 0);
            box.size = new Vector3(width, height, length);
            return tent;
        }

        private void Shelter(string name, string title, Transform parent, Vector3 p)
        {
            var root = Node(name, parent, Vector3.zero);
            Box("Shelter roof", root, p + P(0, 2.52f, 0), P(4.7f, .18f, 3.64f), iron);
            Box("Shelter back wall", root, p + P(0, 1.15f, 1.61f), P(4.36f, 2.3f, .18f), timber);
            foreach (float side in new[] { -2f, 2f })
                Box("Shelter post", root, p + P(side, 1.24f, -1.6f), P(.14f, 2.48f, .14f), iron, false);
            Sign(title, root, p + P(0, 2.45f, -1.86f), amber, 2.6f);
        }

        // ---------------------------------------------------------------- transition 2

        private Transform BuildSqueeze(Transform root, WorksiteOperation operation)
        {
            Vector3 a = P(5f, 0, 82f), b = P(-6f, 0, 72f);
            Vector3 along = (b - a).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, along);
            float length = Vector3.Distance(a, b) + 1f;
            Vector3 middle = (a + b) * .5f;
            foreach (int s in new[] { -1, 1 })
            {
                var wall = Box("Squeeze rock wall", root, middle + side * (s * 2f) + Vector3.up * 3f, P(3f, 6f, length), stone);
                wall.transform.rotation = Quaternion.LookRotation(along);
            }
            var squeezes = new List<BoxCollider>();
            for (int i = 0; i < 5; i++)
            {
                var zone = Node("Squeeze zone " + (i + 1), root, Vector3.Lerp(a, b, (i + .5f) / 5f) + Vector3.up);
                var box = zone.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = P(1.6f, 2.4f, 1.6f);
                squeezes.Add(box);
            }
            operation.squeezes = squeezes.ToArray();
            Sign("NARROW GAP", root, a + P(0, 2.4f, 0) - along * .6f, marker, 1.6f,
                Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg);
            var exit = Node("Squeeze exit (checkpoint)", root, P(-10f, .09f, 70f));
            exit.rotation = Quaternion.Euler(0, 255, 0);
            return exit;
        }

        // ---------------------------------------------------------------- section 3

        private (Transform permits, Transform ledger, Transform meeting, Transform retry, int recordIndex)
            BuildCamp(Transform root, WorksiteOperation operation)
        {
            var permitTent = Tent(root, "A. Permits office", "PERMITS OFFICE", -44f, 69f);
            var ledgerTent = Tent(root, "B. Transport records", "TRANSPORT RECORDS", -29f, 69f);
            var meetingTent = Tent(root, "C. Leaders' meeting", "SITE LEADERS", -44f, 56f);
            Tent(root, "D. Supply store", "SUPPLY STORE", -29f, 56f);
            var permits = Document("Illegal felling permits", permitTent, -44f, 69f);
            var ledger = Document("Transport ledger and plan map", ledgerTent, -29f, 69f);
            FortifiedWorksiteBuilder.ApplyPlanArtwork(ledgerTent);
            var plan = ledgerTent.Find("Survey plan sheet");
            if (plan != null) plan.position = P(-29f, 1.6f, 72.3f);
            Box("Plan board", ledgerTent, P(-29f, 1.6f, 72.45f), P(3.4f, 1.7f, .14f), timber);

            var meeting = Pin("Record the conversation", meetingTent, P(-44f, 1.18f, 53f), marker);
            Box("Meeting table", meetingTent, P(-44f, .48f, 57.6f), P(2.5f, .96f, 1.1f), timber);
            operation.meetingAudio = Sound(meeting.gameObject, "DispatchMeeting", .78f, false);
            var retry = Node("Escape checkpoint outside the meeting", root, P(-44f, .09f, 51f));
            retry.rotation = Quaternion.Euler(0, 200, 0);

            foreach (var p in new[] { P(-22f, 0, 72f), P(-36.5f, 0, 74f), P(-36.5f, 0, 50.5f), P(-51f, 0, 62f), P(-21f, 0, 52f),
                         P(-39.5f, 0, 63.5f), P(-33f, 0, 63.5f), P(-29f, 0, 61f), P(-44f, 0, 51f) })
                bushes.Add(MissionOneBuilder.Bush(p, foliage, root));
            Lamp("Camp floodlight", root, P(-36.5f, 3.5f, 62f));

            Person("Site manager", root, P(-44.7f, 0, 58.6f), false, 5f, false, 3.7f);
            Person("Dispatch lead", root, P(-43.3f, 0, 58.6f), false, 352f, false, 3.7f);
            Person("Camp clerk", root, P(-31.3f, 0, 71f), false, 270f, false, 3.5f);
            Person("Leaders' guard 1", root, P(-21f, 0, 60f), true, 270f, true, 0f, P(-21f, 0, 70f));
            Person("Leaders' guard 2", root, P(-36.5f, 0, 66f), true, 0f, true, 0f, P(-36.5f, 0, 54f));
            Person("Leaders' guard 3", root, P(-50f, 0, 72f), true, 90f, true, 0f, P(-50f, 0, 52f));
            Person("Leaders' guard 4", root, P(-23f, 0, 50f), true, 90f, false);
            Person("Leaders' guard 5", root, P(-23f, 0, 73f), true, 180f, true, 0f, P(-23f, 0, 62f));
            Person("Leaders' guard 6", root, P(-32f, 0, 51f), true, 270f, true, 0f, P(-48f, 0, 49.5f));
            BuildCampExtension(root);
            return (permits, ledger, meeting, retry, 10);
        }

        // The camp runs west and north past the four office tents: staff quarters, a truck park, a log
        // stack and crates for cover, with more guards walking the lanes between them.
        private void BuildCampExtension(Transform root)
        {
            Tent(root, "E. Staff quarters", "STAFF QUARTERS", -70f, 58f);
            Tent(root, "F. Staff mess", "STAFF MESS", -70f, 72f);
            Tent(root, "G. Survey office", "SURVEY OFFICE", -70f, 86f);
            foreach (float x in new[] { -38f, -31f })
            {
                Box("Logging truck bed", root, P(x, 1f, 81.5f), P(2.6f, 1.2f, 6.5f), iron);
                Box("Logging truck cab", root, P(x, 1.5f, 86.3f), P(2.5f, 2.2f, 2.2f), shade);
                Box("Truck load of logs", root, P(x, 1.9f, 81.5f), P(2.2f, .7f, 6f), timber, false);
            }
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row / 2; i++)
                {
                    var log = Shape("Stacked log", PrimitiveType.Cylinder, P(-60f, .38f + row * .72f, 86.8f + i * .74f - row * .37f),
                        P(.72f, 3.2f, .72f), timber, root);
                    log.transform.rotation = Quaternion.Euler(0, 0, 90);
                }
            Box("Generator", root, P(-52f, .6f, 80f), P(2f, 1.2f, 1.2f), iron);
            foreach (var (x, z, yaw) in new[] { (-58f, 70f, 8f), (-55f, 76f, 100f), (-52f, 62f, 20f), (-36f, 77f, 0f),
                         (-24f, 84f, 90f), (-65f, 52f, 0f), (-46f, 82f, 70f) })
                Box("Crate stack (cover)", root, P(x, .7f, z), P(3.2f, 1.4f, 1.1f), timber).transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var p in new[] { P(-75f, 0, 66f), P(-75f, 0, 79f), P(-62f, 0, 60f), P(-56f, 0, 84f), P(-48f, 0, 89f),
                         P(-26f, 0, 90f), P(-22f, 0, 80f), P(-62f, 0, 71f), P(-34f, 0, 89f) })
                bushes.Add(MissionOneBuilder.Bush(p, foliage, root));
            Lamp("Quarters floodlight", root, P(-62f, 3.5f, 66f));
            Lamp("Truck park floodlight", root, P(-40f, 3.5f, 88f));
            Person("Leaders' guard 7", root, P(-60f, 0, 55f), true, 0f, true, 0f, P(-60f, 0, 80f));
            Person("Leaders' guard 8", root, P(-76f, 0, 65f), true, 90f, true, 0f, P(-57f, 0, 65f));
            Person("Leaders' guard 9", root, P(-52f, 0, 90f), true, 90f, true, 0f, P(-28f, 0, 90f));
            Person("Leaders' guard 10", root, P(-64f, 0, 90f), true, 150f, false);
            Person("Camp cook", root, P(-62f, 0, 76f), false, 180f, false, 3.5f);
        }

        private Transform Tent(Transform parent, string name, string sign, float x, float z)
        {
            Transform root = Node(name, parent, Vector3.zero);
            const float wid = 6.8f, len = 7.35f, eave = 2.59f, rise = 1.19f;
            float front = z - len / 2, back = z + len / 2;
            Box("Tent floor", root, P(x, .006f, z), P(wid, .054f, len), shade, false);
            Box("Rear canvas panel", root, P(x, eave / 2, back), P(wid, eave, .15f), shade);
            foreach (int side in new[] { -1, 1 })
            {
                Box("Side canvas wall", root, P(x + side * wid / 2, eave / 2, z), P(.14f, eave, len), canvas);
                Box("Rolled entrance flap", root, P(x + side * 2.2f, 1.25f, front), P(2.37f, 2.5f, .15f), canvas);
                float slope = Mathf.Atan2(rise, wid / 2) * Mathf.Rad2Deg;
                var roof = Box("Sloped canvas roof", root, P(x + side * wid / 4, eave + rise / 2, z),
                    P(Mathf.Sqrt(wid * wid / 4 + rise * rise) + .13f, .095f, len + .2f), side == 1 ? shade : canvas);
                roof.transform.rotation = Quaternion.Euler(0, 0, -side * slope);
            }
            Sign(sign, root, P(x, 2.53f, front - .14f), iron, 2.6f);
            Lamp(name + " lamp", root, P(x, 2.46f, front + .62f));
            return root;
        }

        private Transform Document(string name, Transform root, float x, float z)
        {
            Box("Evidence desk", root, P(x, .43f, z + .45f), P(2.03f, .86f, .94f), timber);
            var file = Node(name, root, P(x, .97f, z + .115f));
            Box("Document packet", file, file.position, P(.38f, .055f, .29f), paper, false);
            Box("Evidence cord", file, P(x, 1.01f, z + .1f), P(.013f, .014f, .25f), amber, false);
            return file;
        }

        // ---------------------------------------------------------------- section 4

        private (Transform clearing, Transform saddle) BuildEscape(Transform root, WorksiteOperation operation, int recordIndex)
        {
            // Crates block the escape valley until the recording is done.
            var barrier = Box("Crate barricade (opens on alarm)", root, P(-50.8f, 1.2f, 46f), P(11f, 2.4f, .9f), timber);
            barrier.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            gates.Add(new Gate { barrier = barrier, opensAfter = recordIndex + 1 });

            // Obstacles down the valley: fallen logs to jump and crate stacks to run around.
            var obstacles = new List<Collider>();
            foreach (var (p, yaw) in new[] { (P(-57.1f, .3f, 17f), 16f), (P(-62.1f, .3f, 0f), 16f), (P(-69.1f, .3f, -27f), 13f) })
            {
                var log = Shape("Fallen log (jump)", PrimitiveType.Cylinder, p, P(.6f, 4.5f, .6f), timber, root);
                log.transform.rotation = Quaternion.Euler(0, yaw, 90);
                obstacles.Add(log.GetComponent<Collider>());
            }
            foreach (var (p, yaw) in new[] { (P(-54.6f, .7f, 36f), 11f), (P(-57.9f, .7f, 8f), 16f), (P(-69.2f, .7f, -20f), 13f) })
            {
                var crates = Box("Crate stack (run around)", root, p, P(3.4f, 1.4f, 1f), timber);
                crates.transform.rotation = Quaternion.Euler(0, yaw, 0);
                obstacles.Add(crates.GetComponent<Collider>());
            }
            operation.chaseObstacles = obstacles.ToArray();
            operation.chasePath = new[] { P(-36.5f, 0, 62f), P(-36.5f, 0, 51f), P(-46f, 0, 50f), P(-50f, 0, 50f),
                    P(-55f, 0, 24f), P(-65f, 0, -10f), P(-71f, 0, -35f) }
                .Select((p, i) => Node("Chase path " + (i + 1), root, p)).ToArray();
            var halfway = Node("Chase checkpoint 1", root, P(-55f, .09f, 24f));
            halfway.rotation = Quaternion.Euler(0, 196, 0);
            var last = Node("Chase checkpoint 2", root, P(-65f, .09f, -10f));
            last.rotation = Quaternion.Euler(0, 194, 0);
            operation.escapeCheckpoints = new[] { null, halfway, last };
            operation.escapeWaypoints = new[]
            {
                Pin("Escape marker 1", root, P(-48f, .83f, 49f), amber),
                Pin("Escape marker 2", root, P(-55f, .83f, 24f), amber),
                Pin("Escape marker 3", root, P(-65f, .83f, -10f), amber),
            };
            var siren = Node("Camp alarm", root, P(-36.5f, 3.6f, 62f));
            operation.alarm = Sound(siren.gameObject, "FortressAlarm", .24f, true);
            operation.alarmLights = new[]
            {
                AlarmLamp("Camp warning lamp", root, P(-36.5f, 4.2f, 62.2f)),
                AlarmLamp("Valley exit beacon", root, P(-50f, 3f, 45f)),
            };

            var saddle = Elephant(root, P(-72f, 0, -37f));
            var clearing = Node("Forest clearing (companion)", root, P(-71f, .83f, -33f));
            return (clearing, saddle);
        }

        // The Blender elephant (ArtSource/Mission01/create_elephant.py). Returns the mount point.
        private Transform Elephant(Transform root, Vector3 position)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ForestRecovery/Art/Elephant/Elephant.fbx");
            if (model == null) throw new InvalidOperationException("Missing the elephant model.");
            // Wrinkled hide: flat grey with the scanned rock normal map at low strength.
            var skin = Material("Elephant skin", new Color(.36f, .33f, .31f));
            skin.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/ForestRecovery/Art/Textures/PolyHaven/aerial_rocks_02/aerial_rocks_02_nor_gl_2k.jpg"));
            skin.EnableKeyword("_NORMALMAP");
            skin.SetFloat("_BumpScale", .35f);
            skin.SetFloat("_Smoothness", .08f);
            EditorUtility.SetDirty(skin);
            var byName = new Dictionary<string, Material>
            {
                ["ElephantSkin"] = skin,
                ["ElephantIvory"] = Material("Elephant ivory", new Color(.86f, .81f, .66f)),
                ["ElephantEye"] = Material("Elephant eye", new Color(.04f, .03f, .02f)),
                ["ElephantCloth"] = Material("Elephant saddle cloth", new Color(.55f, .14f, .09f)),
            };

            var elephant = Node("Elephant companion", root, position);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, elephant);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m != null && byName.TryGetValue(m.name, out var mat) ? mat : m).ToArray();
            Transform Part(string name) => visual.GetComponentsInChildren<Transform>().First(t => t.name == name);
            // Turn the model so that its tusks lead along +Z.
            Vector3 nose = (Part("TuskL").GetComponent<Renderer>().bounds.center
                + Part("TuskR").GetComponent<Renderer>().bounds.center) * .5f - position;
            visual.transform.RotateAround(position, Vector3.up, -Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg);

            var ride = elephant.gameObject.AddComponent<ElephantRide>();
            ride.legs = new[] { Part("LegFrontL"), Part("LegFrontR"), Part("LegBackL"), Part("LegBackR") };
            ride.ears = new[] { Part("EarL"), Part("EarR") };
            ride.trunk = Part("Trunk");
            ride.tail = Part("Tail");
            ride.path = new[] { P(-74f, 0, -60f), P(-76f, 0, -80f) }
                .Select((p, i) => Node("Ride path " + (i + 1), root, p)).ToArray();
            var saddle = Pin("Mount the elephant", elephant, position + P(1.35f, 1.3f, 0f), marker);

            // Solid to the ranger; on Ignore Raycast so the camera and sight lines pass through.
            elephant.gameObject.layer = 2;
            var body = elephant.gameObject.AddComponent<BoxCollider>();
            body.center = P(0, 1.5f, 0);
            body.size = P(1.7f, 3f, 3.2f);
            elephant.rotation = Quaternion.LookRotation(ride.path[0].position - position);
            saddle.position = position + P(1.35f, 1.3f, 0f);
            return saddle;
        }

        private Light AlarmLamp(string name, Transform root, Vector3 point)
        {
            var lamp = Lamp(name, root, point, true);
            lamp.enabled = false;
            return lamp;
        }

        // ---------------------------------------------------------------- shared helpers

        private LoggingWorker Person(string name, Transform root, Vector3 point, bool guard, float yaw, bool patrol,
            float view = 0f, Vector3? patrolTo = null)
        {
            bool manager = name is "Site manager" or "Dispatch lead";
            Vector3 advance = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3[] route = !patrol ? Array.Empty<Vector3>()
                : patrolTo.HasValue ? new[] { patrolTo.Value, point } : new[] { point + advance * 1.6f, point };
            var jacket = manager ? Material("Dispatch managers", new Color(.41f, .25f, .45f))
                : guard ? Material("Unarmed guards rainwear", new Color(.13f, .22f, .26f))
                : Material("Felling worker rainwear", new Color(.64f, .34f, .08f));
            var hat = guard ? Material("Guard cap", new Color(.32f, .40f, .42f))
                : Material("Work crew helmet", new Color(.91f, .62f, .18f));
            // Guard names contain " guard " so MissionOneModels applies the guard model.
            var worker = WorksiteMissionBuilder.Worker(name, jacket, hat, point, yaw, route);
            worker.transform.SetParent(root, true);
            if (patrol) worker.waypoints[0].parent.SetParent(root, true);
            worker.viewDistance = view > 0f ? view : guard ? 8.1f : 5.6f;
            worker.viewAngle = guard ? 69f : 52f;
            worker.detectionSeconds = guard ? 2.75f : 3.05f;
            worker.walkSpeed = guard ? 1.96f : 1.38f;
            personnel.Add(worker);
            return worker;
        }

        // Nobody starts inside a log stack, crate or tent: move anyone overlapping an object to the nearest free spot.
        private void ClearWorkersOfObjects()
        {
            Physics.SyncTransforms();
            var hits = new Collider[16];
            foreach (var worker in personnel)
            {
                Vector3 home = worker.transform.position;
                for (float radius = 0f; radius <= 6f; radius += .5f)
                for (int step = 0; step < (radius == 0f ? 1 : 12); step++)
                {
                    Vector3 spot = home + Quaternion.Euler(0, step * 30f, 0) * Vector3.forward * radius;
                    int count = Physics.OverlapCapsuleNonAlloc(spot + Vector3.up * .4f, spot + Vector3.up * 1.5f, .4f, hits,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    bool blocked = false;
                    for (int i = 0; i < count; i++)
                        if (hits[i].GetComponentInParent<LoggingWorker>() == null && hits[i] is not TerrainCollider) blocked = true;
                    if (blocked) continue;
                    if (radius > 0f)
                    {
                        Vector3 move = spot - home;
                        worker.transform.position += move;
                        if (worker.waypoints != null)
                            foreach (var waypoint in worker.waypoints) waypoint.position += move;
                        Physics.SyncTransforms();
                    }
                    goto placed;
                }
                placed:;
            }
        }

        // Short default patrols look like pacing on the spot and leave no gap to sneak through. Stretch
        // each one along its own line as far as the ground stays open, and let everyone pause at the ends.
        private void LengthenPatrols()
        {
            Physics.SyncTransforms();
            foreach (var worker in personnel)
            {
                worker.pauseSeconds = 4f;
                if (worker.waypoints == null || worker.waypoints.Length < 2) continue;
                Transform far = worker.waypoints[0];
                Vector3 start = worker.transform.position;
                Vector3 line = far.position - start;
                line.y = 0f;
                if (line.magnitude > 2f) continue;
                // Try the authored direction first, then turn until there is room for a proper walk.
                Vector3 best = line.normalized;
                float length = 0f;
                foreach (float turn in new[] { 0f, 180f, 90f, -90f, 45f, -45f, 135f, -135f })
                {
                    Vector3 direction = Quaternion.Euler(0f, turn, 0f) * line.normalized;
                    float open = OpenGround(start, direction);
                    if (open > length + .4f)
                    {
                        best = direction;
                        length = open;
                    }
                }
                far.position = new Vector3(start.x, far.position.y, start.z) + best * length;
            }
        }

        // How far a worker can walk from here in a straight line, up to 7 m.
        private static float OpenGround(Vector3 start, Vector3 direction)
        {
            float length = 0f;
            for (float reach = 1f; reach <= 7f; reach += .5f)
            {
                Vector3 end = start + direction * reach;
                if (RouteDistance(end.x, end.z) > -.5f || Mathf.Abs(end.x - RavineX) < RavineHalfWidth + 1f ||
                    Physics.CheckCapsule(start + direction * .5f + Vector3.up * .6f, end + Vector3.up * .6f, .35f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) break;
                length = reach;
            }
            return length;
        }

        // The bird has no fixed lures: the ranger aims anywhere and it drops in from the sky.
        private AnimalDistraction AddBird(Transform root)
        {
            var feathers = Material("Ranger boots", new Color(0.13f, 0.20f, 0.19f));
            var gold = Material("Seed gold", new Color(1f, 0.76f, 0.19f));
            var animal = new GameObject("Bird companion / distraction").AddComponent<AnimalDistraction>();
            animal.freeAim = true;
            animal.cooldownSeconds = 14f;
            animal.roost = Node("Bird roost", root, P(-44f, 2.8f, -104f));
            animal.bird = Node("Bird", root, animal.roost.position);
            Vector3 at = animal.bird.position;
            Shape("Bird body", PrimitiveType.Sphere, at, P(.37f, .28f, .62f), feathers, animal.bird, false);
            Shape("Bird bill", PrimitiveType.Sphere, at + P(0, .06f, .33f), P(.16f, .12f, .25f), gold, animal.bird, false);
            // Each wing hangs from a pivot at the shoulder so it can flap.
            animal.wings = new[] { -1, 1 }.Select(side =>
            {
                var pivot = Node(side < 0 ? "Wing pivot L" : "Wing pivot R", animal.bird, at + P(side * .16f, .04f, 0));
                Shape("Bird wing", PrimitiveType.Cube, pivot.position + P(side * .45f, 0, 0), P(.9f, .05f, .3f), feathers, pivot, false);
                return pivot;
            }).ToArray();
            animal.lures = Array.Empty<Transform>();
            return animal;
        }

        // The lettering reads correctly from the side the sign faces (yaw 0 faces -z, toward the south).
        private void Sign(string words, Transform root, Vector3 position, Material color, float width, float yaw = 0f)
        {
            var facing = Quaternion.Euler(0, yaw, 0);
            Box(words + " plate", root, position, P(width, .31f, .09f), color, false).transform.rotation = facing;
            var letter = Node(words, root, position + facing * Vector3.back * .053f).gameObject.AddComponent<TextMesh>();
            letter.transform.rotation = facing;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            letter.font = font;
            letter.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            letter.text = words;
            letter.fontSize = 64;
            letter.characterSize = .053f;
            letter.anchor = TextAnchor.MiddleCenter;
            letter.alignment = TextAlignment.Center;
            letter.color = Color.white;
            var bounds = letter.GetComponent<MeshRenderer>().bounds.size;
            letter.transform.localScale *= Mathf.Min(1, (width - .14f) / Mathf.Max(.001f, bounds.x), .216f / Mathf.Max(.001f, bounds.y));
        }

        private Light Lamp(string name, Transform root, Vector3 point, bool emergency = false)
        {
            Box(name + " fixture", root, point, P(.18f, .14f, .16f), amber, false);
            var lamp = Node(name, root, point + Vector3.down * .15f).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = emergency ? new Color(1f, .23f, .10f) : new Color(1f, .76f, .53f);
            lamp.range = emergency ? 14f : 8f;
            lamp.intensity = emergency ? 4.6f : 2.85f;
            return lamp;
        }

        private static AudioSource Sound(GameObject root, string asset, float volume, bool loop)
        {
            var source = root.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/ForestRecovery/Audio/{asset}.wav");
            source.volume = volume;
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        private static void Road(Transform root, Vector3 a, Vector3 b, float width, Material material)
        {
            var middle = (a + b) * .5f;
            middle.y = .01f;
            Box("Trail surface", root, middle, P(width, .012f, Vector3.Distance(a, b) + width * .5f), material, false)
                .transform.rotation = Quaternion.LookRotation(b - a);
        }

        private static Transform Pin(string name, Transform root, Vector3 p, Material mat)
            => Box(name, root, p, Vector3.one * .21f, mat, false).transform;
        private static GameObject Box(string name, Transform root, Vector3 p, Vector3 size, Material mat, bool collide = true)
            => Shape(name, PrimitiveType.Cube, p, size, mat, root, collide);
        private static Task Step(int phase, Action action, string label, Transform target)
            => new Task { phase = phase, action = action, label = label, target = target };
        private static Transform Node(string name, Transform root, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(root, false);
            child.position = position;
            return child;
        }
        private static Vector3 P(float x, float y, float z) => new(x, y, z);
    }
}
