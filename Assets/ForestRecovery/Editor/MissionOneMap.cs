using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static ForestRecovery.Editor.ForestPrototypeBuilder;
using Object = UnityEngine.Object;

namespace ForestRecovery.Editor
{
    internal static class MissionOneMap
    {
        internal const string RootName = "Rainy Worksite map";
        private const string NavMeshPath = "Assets/ForestRecovery/Scenes/Mission01_RainyWorksiteNavMesh.asset";
        private const string Art = "Assets/ForestRecovery/Art";
        private const string MeshFolder = Art + "/WorksiteMap";
        private const float RoadHeight = .025f;

        [MenuItem("Forest Recovery/Build Rainy Worksite Map")]
        public static void Install()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MissionOneBuilder.ScenePath);
            var mission = Object.FindAnyObjectByType<WorksiteMission>();
            var layout = GameObject.Find("Worksite greybox").transform;
            Apply(mission, layout, layout.Find("Mission 1 zone layouts"));
            BakeNavigation(layout);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Rainy Worksite map was not saved.");
            AssetDatabase.SaveAssets();
        }

        internal static void BakeNavigation(Transform layout)
        {
            WorksiteMissionBuilder.BakeNavigation(layout, NavMeshPath);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            data.name = Path.GetFileNameWithoutExtension(NavMeshPath);
            EditorUtility.SetDirty(data);
        }

        internal static void Apply(WorksiteMission mission, Transform layout, Transform expansion)
        {
            if (layout.Find(RootName) != null)
                throw new InvalidOperationException("The map is already in the scene. Edit the saved landmark groups.");

            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder(Art, "WorksiteMap");
            var map = Group(RootName, layout);
            var forest = Group("01 Forest entry and survey lookout", map);
            var cutline = Group("02 Protected cutline and maintenance shelter", map);
            var yard = Group("03 Transport yard and conveyor", map);
            var dispatch = Group("04 Restricted dispatch compound", map);
            var creek = Group("05 Creek trail and radio station", map);
            var edge = Group("Woodland slopes and backdrop", map);

            var gravel = Material("Map compacted gravel", new Color(.36f, .32f, .25f));
            var track = Material("Map worn wheel tracks", new Color(.23f, .21f, .17f));
            var path = Material("Map damp footpaths", new Color(.27f, .245f, .173f));
            var loam = Material("Map woodland banks", new Color(.145f, .209f, .125f));
            var stone = Material("Map exposed rock", new Color(.26f, .29f, .27f));
            var post = Material("Map aged posts and decking", new Color(.245f, .177f, .114f));
            var plank = Material("Map brown timber siding", new Color(.376f, .284f, .183f));
            var roof = Material("Map blue standing seam metal", new Color(.205f, .291f, .33f));
            var trim = Material("Map dark steel trim", new Color(.111f, .147f, .148f));
            var paint = Material("Map trail sign enamel", new Color(.10f, .336f, .313f));
            var panel = Material("Map caution enamel", new Color(.75f, .51f, .177f));
            var stream = Material("Map creek slow water", new Color(.155f, .313f, .35f));
            var shallows = Material("Map creek shallows", new Color(.247f, .365f, .35f));
            var ripple = Material("Map creek surface lines", new Color(.347f, .460f, .453f));
            var fern = Material("Map fern frond", new Color(.247f, .359f, .157f));
            var blade = Material("Map sedges", new Color(.348f, .406f, .207f));
            stream.SetFloat("_Smoothness", .69f);
            shallows.SetFloat("_Smoothness", .42f);
            roof.SetFloat("_Smoothness", .28f);
            fern.SetFloat("_Cull", (float)CullMode.Off);
            blade.SetFloat("_Cull", (float)CullMode.Off);
            foreach (var material in new[] { stream, shallows, roof, fern, blade }) EditorUtility.SetDirty(material);

            Hide(layout, "Lookout footpath");
            Hide(expansion, "Yard service road", "Return creek", "Return trail", "Dispatch roof",
                "East forest bank", "West forest bank", "North forest bank", "South forest bank");
            Hide(layout, "South ridge");

            var entry = mission.startPoint.position;
            Ribbon("Ranger approach", forest, path, RoadHeight, 1.05f, 0f,
                new Vector2(entry.x, entry.z - 2f), P(-5.2f, -7.2f), P(-5, -3.5f), P(-5.5f, .8f), P(-5.45f, 4.5f));
            Ribbon("Lookout spur", forest, path, RoadHeight + .002f, .69f, .03f,
                P(-5.45f, 4.5f), P(-5.85f, 6.2f), P(-6.7f, 7.55f));
            Ribbon("Lower cutline approach", cutline, path, RoadHeight + .003f, .84f, .03f,
                P(-5.45f, 4.5f), P(-8.1f, 6f), P(-10.6f, 9.7f), P(-10.7f, 14.3f), P(-9.35f, 16.75f), P(-10.25f, 20f), P(-10.8f, 24.3f));
            Sign("Lookout fingerpost", "SURVEY LOOKOUT", forest, new Vector3(-6.6f, 0f, 2.9f), -17f, paint, post, 1.52f);
            Sign("Protected boundary board", "PROTECTED FOREST", cutline, new Vector3(-4.75f, 0f, 11.15f),
                8f, paint, post, 1.68f, .78f);
            Sign("Yard entry board", "TRANSPORT YARD", yard, new Vector3(-12.65f, 0f, 24.65f), -13f, panel, post, 1.62f);
            Sign("Dispatch entrance plate", "DISPATCH", dispatch, new Vector3(5.35f, 2.24f, 57.43f), 0f, panel, trim, 2.58f, .48f);
            Sign("Creek path board", "CREEK RELAY", creek, new Vector3(-15.9f, 0f, 61.6f), 58f, paint, post, 1.48f);

            var haulRoute = new[] { P(-10.8f, 24.1f), P(-7.25f, 27.7f), P(-.5f, 29.5f), P(5.2f, 32.2f),
                P(7.2f, 36.1f), P(7.35f, 44.7f), P(5.6f, 50.4f), P(5.4f, 57.5f) };
            Ribbon("Haul road", yard, gravel, RoadHeight, 2.15f, .08f, haulRoute);
            Ribbon("West tire rut", yard, track, RoadHeight + .005f, .25f, -.84f, haulRoute);
            Ribbon("East tire rut", yard, track, RoadHeight + .007f, .28f, .85f, haulRoute);
            Ribbon("Hauler parking turnout", yard, gravel, RoadHeight - .005f, 1.68f, .03f,
                P(7.2f, 36.6f), P(11.5f, 37.3f), P(16f, 38.8f), P(25f, 39.4f));
            Ribbon("Dispatch to creek path", creek, path, RoadHeight + .004f, 1.02f, .045f,
                P(5.5f, 56.9f), P(-.2f, 56.25f), P(-7.3f, 58.6f), P(-13.3f, 62.0f), P(-18.3f, 62.4f),
                P(-21.3f, 64.25f), P(-22.25f, 67.05f), P(-25.5f, 67.3f), P(-29.2f, 67.3f), P(-29f, 69.3f));
            Ribbon("Shelter side lane", yard, path, RoadHeight + .002f, .79f, .08f,
                P(-10.75f, 24.5f), P(-7f, 28.2f), P(-8f, 31.6f), P(-8.2f, 38.2f), P(-4.8f, 44.5f), P(.75f, 48.0f), P(5.5f, 50.2f));

            DressShelter(cutline, post, plank, trim);
            DressDispatch(dispatch, post, plank, roof, trim, panel);
            Creek(creek, stream, shallows, ripple, post, plank, trim);
            Banks(edge, loam, stone);
            Woodland(edge, forest, creek, fern, blade, stone);
            Box("Entry lantern post", forest, new Vector3(-3.45f, 1.44f, -8.8f),
                new Vector3(.13f, 2.88f, .13f), post);
            Lamp("Entry trail lantern", forest, new Vector3(-3.55f, 2.86f, -8.8f), 8.75f, 3.45f, panel);
            Box("Lookout lantern post", forest, new Vector3(-6.28f, 1.20f, 1.8f),
                new Vector3(.13f, 2.40f, .13f), post);
            Lamp("Lookout trail lantern", forest, new Vector3(-6.15f, 2.4f, 1.8f), 8.5f, 2.35f, panel);
            Lamp("Dispatch porch light", dispatch, new Vector3(5.55f, 2.82f, 57.43f), 7.5f, 2.75f, panel);
            Lamp("Radio shelter lantern", creek, new Vector3(-28.65f, 2.23f, 69.8f), 7f, 2.65f, panel);
        }

        private static void DressShelter(Transform root, Material post, Material plank, Material trim)
        {
            foreach (float x in new[] { -13f, -9f })
            {
                Box("Shelter upright", root, new Vector3(x, 1.16f, 24.18f), new Vector3(.18f, 2.32f, .18f), post);
                Box("Shelter wall upright", root, new Vector3(x, 1.16f, 28.43f), new Vector3(.18f, 2.32f, .18f), post);
                Box("Shelter eave beam", root, new Vector3(x, 2.25f, 26.3f), new Vector3(.15f, .22f, 4.52f), post);
            }
            for (int row = 0; row < 7; row++)
                Box("Shelter rear board", root, new Vector3(-11f, .152f + .30f * row, 28.45f),
                    new Vector3(4.09f, .265f, .12f), row % 3 == 0 ? post : plank);
            Box("Shelter fascia", root, new Vector3(-11, 2.46f, 23.97f), new Vector3(4.76f, .18f, .14f), trim);
        }

        private static void DressDispatch(Transform root, Material post, Material plank, Material roof, Material trim, Material panel)
        {
            const float wallBottom = .14f;
            for (int row = 0; row < 11; row++)
            {
                float y = wallBottom + .285f * row;
                Material siding = row % 4 == 0 ? post : plank;
                Box("Dispatch front siding", root, new Vector3(2.06f, y, 57.639f), new Vector3(3.09f, .265f, .054f), siding);
                Box("Dispatch front siding", root, new Vector3(8.48f, y, 57.639f), new Vector3(2.88f, .265f, .054f), siding);
                Box("Dispatch flank siding", root, new Vector3(.488f, y, 62.18f), new Vector3(.052f, .265f, 9.06f), siding);
                Box("Dispatch flank siding", root, new Vector3(10.01f, y, 62.18f), new Vector3(.052f, .265f, 9.06f), siding);
                Box("Dispatch back siding", root, new Vector3(5.25f, y, 66.762f), new Vector3(9.49f, .265f, .054f), siding);
            }
            foreach (float x in new[] { .51f, 3.55f, 7.14f, 10.0f })
                Box("Dispatch front steel post", root, new Vector3(x, 1.69f, 57.59f),
                    new Vector3(.17f, 3.39f, .14f), trim);
            Box("Dispatch door header", root, new Vector3(5.35f, 2.64f, 57.63f),
                new Vector3(3.73f, .67f, .28f), post);
            Box("Dispatch ceiling and soffit", root, new Vector3(5.25f, 3.41f, 62.2f), new Vector3(10.26f, .22f, 9.83f), trim);

            const float eave = 3.54f;
            const float ridge = 4.74f;
            float pitch = Mathf.Atan2(ridge - eave, 5.3f) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 5.25f + side * 2.64f;
                float angle = -side * pitch;
                Quaternion rotation = Quaternion.Euler(0, 0, angle);
                Box("Pitched metal roof", root, new Vector3(x, (eave + ridge) * .5f, 62.2f),
                    new Vector3(5.47f, .13f, 10.16f), roof).transform.rotation = rotation;
                for (int rib = 0; rib < 12; rib++)
                    Box("Raised roof seam", root, new Vector3(x, (eave + ridge) * .5f + .088f, 57.53f + rib * .85f),
                        new Vector3(5.45f, .043f, .049f), trim).transform.rotation = rotation;
            }
            Box("Dispatch ridge cap", root, new Vector3(5.25f, ridge + .015f, 62.2f),
                new Vector3(.24f, .118f, 10.20f), roof);
            var gable = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-.035f, eave-.035f, 57.53f), new Vector3(10.535f, eave-.035f, 57.53f),
                    new Vector3(5.25f, ridge-.025f, 57.53f),
                    new Vector3(-.035f, eave-.035f, 66.87f), new Vector3(10.535f, eave-.035f, 66.87f),
                    new Vector3(5.25f, ridge-.025f, 66.87f),
                },
                triangles = new[] { 0, 2, 1, 3, 4, 5 }
            };
            SaveMesh("Dispatch gable ends", gable, root, new[] { plank });
            for (int row = 1; row <= 6; row++)
            {
                float fraction = row / 7f;
                Box("Dispatch gable board joint", root, new Vector3(5.25f, Mathf.Lerp(eave, ridge, fraction), 57.526f),
                    new Vector3(10.4f * (1f - fraction), .021f, .022f), post);
            }
            foreach (float x in new[] { 3.69f, 7.02f })
                Box("Dispatch door reflectors", root, new Vector3(x, 1.28f, 57.49f), new Vector3(.075f, .32f, .025f), panel);
        }

        private static void Creek(Transform root, Material water, Material shallows, Material ripple,
            Material post, Material plank, Material trim)
        {
            var course = new[] { P(-25.1f, 34.7f), P(-27.0f, 40.3f), P(-25.8f, 48.5f),
                P(-26.8f, 55.2f), P(-24.9f, 61.9f), P(-25.95f, 67.3f), P(-25.55f, 72.1f), P(-26.25f, 76f) };
            Ribbon("Shallow stone-lined creek bed", root, shallows, .019f, 2.18f, 0f, course);
            Ribbon("Creek channel", root, water, .023f, 1.83f, 0f, course);
            Ribbon("Silver line on south-facing bank", root, ripple, .026f, .07f, -.90f, course);
            Ribbon("Broken current highlights", root, ripple, .027f, .040f, .59f,
                P(-26.1f, 42.2f), P(-25.82f, 44.1f), P(-25.62f, 46.0f));
            Ribbon("Ripples upstream of bridge", root, ripple, .028f, .050f, -.14f,
                P(-24.94f, 63.15f), P(-25.47f, 65.7f), P(-25.9f, 66.3f));

            // The floor sits below a shallow stream. The raised bridge is a genuine walkable surface.
            Box("Creek footbridge deck", root, new Vector3(-25.95f, .057f, 67.3f),
                new Vector3(6.42f, .102f, 2.08f), post, true);
            for (int i = 0; i < 20; i++)
                Box("Crossing plank", root, new Vector3(-29.02f + .323f * i, .105f, 67.30f),
                    new Vector3(.298f, .044f, 2.15f), i % 4 == 0 ? post : plank);
            foreach (float x in new[] { -28.75f, -26.95f, -25.02f, -23.13f })
            foreach (float z in new[] { 66.29f, 68.31f })
                Box("Footbridge post", root, new Vector3(x, .52f, z), new Vector3(.16f, 1.06f, .15f), post);
            foreach (float z in new[] { 66.29f, 68.31f })
                Box("Footbridge rail", root, new Vector3(-25.95f, .96f, z), new Vector3(5.77f, .12f, .12f), trim, true);

            foreach (float x in new[] { -29.60f, -27.57f })
            foreach (float z in new[] { 69.40f, 71.0f })
                Box("Radio canopy post", root, new Vector3(x, 1.18f, z), new Vector3(.14f, 2.36f, .14f), post);
            Box("Radio canopy", root, new Vector3(-28.59f, 2.40f, 70.18f), new Vector3(2.49f, .16f, 2.18f), trim)
                .transform.rotation = Quaternion.Euler(-9f, 0f, 0f);
            Box("Field radio case", root, new Vector3(-28.53f, .992f, 70.12f),
                new Vector3(.39f, .155f, .29f), trim);
            Box("Field radio antenna", root, new Vector3(-28.35f, 1.20f, 70.24f),
                new Vector3(.030f, .45f, .030f), trim).transform.rotation = Quaternion.Euler(0f, 0f, -11f);
        }

        private static void Banks(Transform root, Material soil, Material rock)
        {
            Ridge("South entry ridge", root, soil, rock, P(-43, -15.5f), P(43, -15.5f), Vector2.down, 11, 8);
            Ridge("Northern wooded rise", root, soil, rock, P(-43, 75.5f), P(43, 75.5f), Vector2.up, 13, 91);
            Ridge("Western creek bank backdrop", root, soil, rock, P(-41.5f, -15.5f), P(-41.5f, 75.5f), Vector2.left, 13, 34);
            Ridge("Eastern site backdrop", root, soil, rock, P(41.5f, -15.5f), P(41.5f, 75.5f), Vector2.right, 13, 81);
        }

        private static void Ridge(string name, Transform root, Material soil, Material rock, Vector2 from, Vector2 to,
            Vector2 outward, int sections, int seed)
        {
            var random = new System.Random(seed);
            float[] across = { -4.05f, -2.1f, .3f, 4.9f, 9.0f };
            float[] heights = { -.045f, .70f, 3.05f, 4.0f, 1.5f };
            var vertices = new Vector3[(sections + 1) * across.Length];
            for (int i = 0; i <= sections; i++)
            {
                Vector2 axis = Vector2.Lerp(from, to, i / (float)sections);
                float contour = Range(random, -.76f, 1.9f);
                for (int j = 0; j < across.Length; j++)
                {
                    Vector2 point = axis + outward * (across[j] + Range(random, -.29f, .33f));
                    vertices[i*across.Length + j] = new Vector3(point.x, heights[j] + (j == 0 ? 0f : contour), point.y);
                }
            }
            var mesh = new Mesh { vertices = vertices, subMeshCount = 2 };
            var faces = new[] { new System.Collections.Generic.List<int>(), new System.Collections.Generic.List<int>() };
            for (int i = 0; i < sections; i++)
            for (int j = 0; j < across.Length - 1; j++)
            {
                int a = i*across.Length+j, b = a + across.Length;
                var indices = faces[j == 1 && i % 4 != 1 ? 1 : 0];
                Triangle(vertices, indices, a, b, a + 1);
                Triangle(vertices, indices, b, b + 1, a + 1);
            }
            for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
            SaveMesh(name, mesh, root, new[] { soil, rock });
        }

        private static void Woodland(Transform edge, Transform forest, Transform creek, Material fern, Material blade, Material stone)
        {
            var random = new System.Random(1282);
            var trees = new[] { "TallAlder", "SilverBirch", "SpreadingOak", "FieldMaple" }
                .Select(name => AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/ForestTrees/{name}.prefab")).ToArray();
            if (trees.Any(tree => tree == null)) throw new FileNotFoundException("The Forest Recovery tree kit is missing.");
            for (int i = 0; i < 12; i++)
            {
                float x = -38 + i * 6.8f + Range(random, -.9f, .9f);
                Tree(edge, trees[i % trees.Length], new Vector3(x, 2.9f, -17.8f + Range(random, -.45f, .9f)), random);
                if (i % 2 == 0)
                    Tree(edge, trees[(i + 1) % trees.Length], new Vector3(x, 2.9f, 78.6f + Range(random, -.5f, .7f)), random);
            }
            var forestCenters = new[] { P(-8.7f,-11), P(-3.75f,-11.7f), P(-7.8f,-6.8f), P(-8.65f,-1.65f),
                P(-2.2f,-.6f), P(-9.1f,3.5f), P(-2.1f,6.7f), P(-12.25f,9.3f), P(-12.8f,20.3f) };
            var creekCenters = new[] { P(-27.8f,37.7f), P(-24.7f,43.5f), P(-27.9f,48.7f), P(-25.3f,52.8f),
                P(-28.75f,55.8f), P(-22.9f,60.9f), P(-27.8f,62.83f), P(-22.1f,69.65f), P(-29.1f,72.4f) };
            Plants("Forest undergrowth", forest, fern, forestCenters, random, .68f);
            Plants("Creek sedge clusters", creek, blade, creekCenters, random, .81f);
            foreach (var point in creekCenters)
            for (int i = 0; i < 3; i++)
            {
                float radius = Range(random, .20f, .56f);
                var pebble = Shape("Wet creek stone", PrimitiveType.Sphere,
                    new Vector3(point.x + Range(random,-1.1f,1.1f), .03f, point.y+Range(random,-1.3f,1.3f)),
                    new Vector3(radius * 1.6f, radius * .58f, radius), stone, creek, false);
                pebble.transform.rotation = Quaternion.Euler(Range(random, -11f, 11f), Range(random, 0f, 360f), 0f);
            }
        }

        private static void Plants(string name, Transform root, Material material, Vector2[] centers, System.Random random, float size)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var indices = new System.Collections.Generic.List<int>();
            foreach (var center in centers)
            for (int plant = 0; plant < 8; plant++)
            {
                var b = new Vector3(center.x + Range(random,-.91f,.91f), .006f, center.y+Range(random,-.83f,.83f));
                for (int leaf = 0; leaf < 5; leaf++)
                {
                    float angle = leaf * 1.26f + Range(random, 0f, 1.0f);
                    float length = Range(random, size * .42f, size);
                    var along = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var side = Vector3.Cross(Vector3.up, along) * (length * .13f);
                    int k = vertices.Count;
                    vertices.Add(b);
                    vertices.Add(b + along * (length * .32f) + Vector3.up * (length * .57f) - side);
                    vertices.Add(b + along * (length * .32f) + Vector3.up * (length * .57f) + side);
                    vertices.Add(b + along * length + Vector3.up * (length * .49f));
                    indices.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            SaveMesh(name, mesh, root, new[] { material });
        }

        private static void Tree(Transform root, GameObject prefab, Vector3 position, System.Random random)
        {
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            tree.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Range(random, 0f, 360f), 0f));
            tree.transform.localScale *= Range(random, .57f, .84f);
            foreach (var collider in tree.GetComponentsInChildren<Collider>()) collider.enabled = false;
        }

        private static void Ribbon(string name, Transform root, Material material, float height,
            float halfWidth, float offset, params Vector2[] points)
        {
            // Sample an interpolated centerline so the edges and paired tire grooves follow the same bends.
            var samples = new System.Collections.Generic.List<Vector2>();
            const int detail = 6;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[Mathf.Max(0, i - 1)], b = points[i];
                Vector2 c = points[i + 1], d = points[Mathf.Min(points.Length - 1, i + 2)];
                for (int j = 0; j < detail; j++)
                {
                    float t = j / (float)detail;
                    samples.Add(.5f * (2f*b + (-a+c)*t + (2f*a-5f*b+4f*c-d)*t*t +
                        (-a+3f*b-3f*c+d)*t*t*t));
                }
            }
            samples.Add(points[points.Length - 1]);

            var vertices = new Vector3[samples.Count * 2];
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; i < samples.Count; i++)
            {
                Vector2 tangent = (samples[Mathf.Min(i + 1, samples.Count - 1)] - samples[Mathf.Max(0, i - 1)]).normalized;
                var side = new Vector2(-tangent.y, tangent.x);
                float width = halfWidth * (1f + .048f * Mathf.Sin(i * .7f));
                Vector2 left = samples[i] + side * (offset + width);
                Vector2 right = samples[i] + side * (offset - width);
                vertices[2*i] = new Vector3(left.x, height, left.y);
                vertices[2*i+1] = new Vector3(right.x, height, right.y);
                if (i == 0) continue;
                Triangle(vertices, indices, 2*i-2, 2*i-1, 2*i);
                Triangle(vertices, indices, 2*i, 2*i-1, 2*i+1);
            }
            var mesh = new Mesh { vertices = vertices };
            mesh.SetTriangles(indices, 0);
            SaveMesh(name, mesh, root, new[] { material });
        }

        private static void Triangle(Vector3[] vertices, System.Collections.Generic.List<int> indices, int a, int b, int c)
        {
            if (Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).y < 0f)
                (b, c) = (c, b);
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        private static void SaveMesh(string name, Mesh mesh, Transform root, Material[] materials)
        {
            mesh.name = name;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = $"{MeshFolder}/{name.Replace(' ', '_')}.asset";
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored == null)
            {
                stored = mesh;
                AssetDatabase.CreateAsset(stored, path);
            }
            else
            {
                EditorUtility.CopySerialized(mesh, stored);
                EditorUtility.SetDirty(stored);
                Object.DestroyImmediate(mesh);
            }
            var piece = Group(name, root).gameObject;
            piece.AddComponent<MeshFilter>().sharedMesh = stored;
            piece.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        private static void Sign(string name, string title, Transform root, Vector3 position, float yaw,
            Material paint, Material frame, float width, float height = 1.38f)
        {
            var fixture = Group(name, root);
            fixture.position = position;
            var center = position + Vector3.up * height;
            Box("Sign face", fixture, center, new Vector3(width, .31f, .10f), paint);
            if (position.y < .1f)
                Box("Signpost", fixture, position + Vector3.up * (height * .50f), new Vector3(.12f, height, .14f), frame);
            var text = Group("Sign lettering", fixture);
            text.position = center + new Vector3(0f, 0f, -.064f);
            var letters = text.gameObject.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            letters.font = font;
            letters.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            letters.text = title;
            letters.fontSize = 64;
            letters.characterSize = .059f;
            letters.anchor = TextAnchor.MiddleCenter;
            letters.alignment = TextAlignment.Center;
            letters.color = new Color(.93f, .96f, .82f);
            Vector3 lettering = letters.GetComponent<MeshRenderer>().bounds.size;
            float fit = Mathf.Min((width - .15f) / Mathf.Max(.001f, lettering.x),
                .20f / Mathf.Max(.001f, lettering.y));
            letters.transform.localScale *= Mathf.Min(1f, fit);
            fixture.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void Lamp(string name, Transform root, Vector3 position, float range, float intensity, Material glass)
        {
            Box(name + " glass", root, position, new Vector3(.21f, .11f, .15f), glass);
            var light = Group(name, root).gameObject.AddComponent<Light>();
            light.transform.position = position + Vector3.down * .11f;
            light.type = LightType.Point;
            light.color = new Color(1f, .76f, .51f);
            light.range = range;
            light.intensity = intensity;
        }

        private static Transform Group(string name, Transform root)
        {
            var child = new GameObject(name).transform;
            child.SetParent(root, false);
            return child;
        }

        private static GameObject Box(string name, Transform root, Vector3 point, Vector3 size, Material mat, bool collision = false)
            => Shape(name, PrimitiveType.Cube, point, size, mat, root, collision);

        private static void Hide(Transform root, params string[] names)
        {
            foreach (string name in names)
                root.Find(name).GetComponent<Renderer>().enabled = false;
        }

        private static Vector2 P(float x, float z) => new Vector2(x, z);
        private static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
