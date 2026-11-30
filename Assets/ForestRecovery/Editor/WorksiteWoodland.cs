using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ForestRecovery.Editor
{
    internal static class WorksiteWoodland
    {
        private const string ForestArt = "Assets/ForestRecovery/Art/ForestTrees";
        internal const string TimberArt = "Assets/ForestRecovery/Art/CutTimber";
        private const string GroupName = "Green woodland trees";

        private readonly struct TreePlacement
        {
            internal readonly string Prefab;
            internal readonly Vector3 Position;
            internal readonly float Scale;
            internal readonly float Yaw;

            internal TreePlacement(string prefab, float x, float z, float scale, float yaw)
            {
                Prefab = prefab;
                Position = new Vector3(x, 0f, z);
                Scale = scale;
                Yaw = yaw;
            }
        }

        // Preserve the original trunk locations before extending the woodland around the path.
        private static readonly TreePlacement[] OriginalTrees =
        {
            new TreePlacement("SilverBirch", -8f, -10f, .58f, 37f),
            new TreePlacement("TallAlder", -11f, -8f, .65f, 12f),
            new TreePlacement("FieldMaple", -12f, -1f, .58f, 113f),
            new TreePlacement("SpreadingOak", -10f, 7f, .60f, 63f),
            new TreePlacement("FieldMaple", -14f, 10f, .59f, 145f),
            new TreePlacement("TallAlder", -8f, 15f, .64f, 87f),
            new TreePlacement("SilverBirch", -2f, 17f, .57f, 218f),
            new TreePlacement("SpreadingOak", 2f, 16f, .65f, 193f),
            new TreePlacement("FieldMaple", 15f, -7f, .64f, 245f),
        };

        private static readonly TreePlacement[] AdditionalTrees =
        {
            new TreePlacement("SpreadingOak", -12.4f, -11.8f, .57f, 342f),
            new TreePlacement("SilverBirch", -14.5f, -8.5f, .55f, 205f),
            new TreePlacement("FieldMaple", -9.3f, -4.5f, .48f, 128f),
            new TreePlacement("TallAlder", -14.8f, -4.0f, .60f, 183f),
            new TreePlacement("TallAlder", -10.2f, 1.8f, .53f, 29f),
            new TreePlacement("SilverBirch", -14.7f, 4.2f, .50f, 232f),
            new TreePlacement("SilverBirch", -13.7f, 14.1f, .54f, 103f),
            new TreePlacement("SpreadingOak", -11.6f, 17.2f, .54f, 284f),
            new TreePlacement("FieldMaple", -5.1f, 18.2f, .48f, 72f),
            new TreePlacement("TallAlder", 9.2f, 17.5f, .54f, 311f),
            new TreePlacement("SilverBirch", 14.5f, 14.8f, .56f, 143f),
        };

        internal static void Populate(Transform environment)
        {
            Transform group = environment.Find(GroupName);
            if (group == null)
            {
                group = new GameObject(GroupName).transform;
                group.SetParent(environment, false);
            }

            foreach (var placement in OriginalTrees) PlaceTree(group, placement, true);
            foreach (var placement in AdditionalTrees) PlaceTree(group, placement, false);

            var placeholders = environment.Cast<Transform>().Where(part =>
                part.name == "Forest pine / trunk" || part.name == "Forest pine / crown").ToArray();
            foreach (var placeholder in placeholders) Object.DestroyImmediate(placeholder.gameObject);
        }

        private static void PlaceTree(Transform group, TreePlacement placement, bool preserveOriginalCollider)
        {
            Vector3 position = group.TransformPoint(placement.Position);
            var tree = group.Cast<Transform>().FirstOrDefault(child =>
                (child.position - position).sqrMagnitude < .0001f);
            if (tree == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestArt}/{placement.Prefab}.prefab");
                if (prefab == null) throw new InvalidOperationException($"Missing woodland prefab {placement.Prefab}.");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                tree = instance.transform;
                tree.localPosition = placement.Position;
                tree.localRotation = Quaternion.Euler(0f, placement.Yaw, 0f);
                tree.localScale = Vector3.one * placement.Scale;
            }

            if (!preserveOriginalCollider) return;

            var collider = tree.GetComponent<CapsuleCollider>();
            float scale = tree.localScale.y;
            collider.center = Vector3.up * (1.25f / scale);
            collider.height = 2.5f / scale;
            collider.radius = .3f / scale;
            collider.enabled = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }

        internal static void ApplyCutTimber(Transform environment)
        {
            var stump = AssetDatabase.LoadAssetAtPath<Mesh>($"{TimberArt}/Stump.asset");
            var log = AssetDatabase.LoadAssetAtPath<Mesh>($"{TimberArt}/Log.asset");
            var bark = AssetDatabase.LoadAssetAtPath<Material>($"{TimberArt}/LogBark.mat");
            var rings = AssetDatabase.LoadAssetAtPath<Material>($"{TimberArt}/CutGrain.mat");
            if (stump == null || log == null || bark == null || rings == null)
                throw new InvalidOperationException("Missing the textured Worksite Recon timber assets.");

            var materials = new[] { bark, rings };
            foreach (Transform prop in environment)
            {
                Mesh mesh = prop.name switch
                {
                    "Fresh logging stump" => stump,
                    "Felled timber" => log,
                    "Low timber crossing / hold Ctrl" => log,
                    _ => null
                };
                if (mesh == null) continue;

                prop.GetComponent<MeshFilter>().sharedMesh = mesh;
                prop.GetComponent<MeshRenderer>().sharedMaterials = materials;
            }
        }
    }
}
