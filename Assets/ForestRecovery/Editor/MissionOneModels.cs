using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ForestRecovery.Editor
{
    internal static class MissionOneModels
    {
        internal const string ModelFolder = "Assets/ForestRecovery/Art/RainyWorksite/";

        [MenuItem("Forest Recovery/Apply Mission 1 Models")]
        public static void Install()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MissionOneBuilder.ScenePath);
            var mission = Object.FindAnyObjectByType<WorksiteMission>();
            Transform layout = GameObject.Find("Worksite greybox").transform;
            Apply(mission, layout.Find("Mission 1 zone layouts"));
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the Mission 1 models.");
        }

        internal static void Apply(WorksiteMission mission, Transform expansion)
        {
            OffsetGroundVisual(expansion.Find("Woodland expansion ground"));
            AddOvercastFill(expansion);

            ApplyActors(mission);
            Vehicle(expansion, "Parked loader", "Loader", 0f);
            foreach (string name in new[] { "Transport hauler A", "Transport hauler B", "Transport hauler C" })
                Vehicle(expansion, name, "Hauler", 180f);

            Equipment(expansion, "Generator housing", "Generator", 180f);
            Equipment(expansion, "Conveyor support", "Conveyor", 180f);
        }

        internal static void ApplyActors(WorksiteMission mission)
        {
            // The Blender exports face -Z in Unity. Characters and the bird follow their parent's +Z.
            Transform body = mission.ranger.body;
            DisableVisuals(body, "Jacket", "Head", "Hat brim", "Hat crown", "Boot");
            Model("Ranger", "Ranger field kit", body, Vector3.zero, 180f, animated: true);

            foreach (var worker in mission.workers)
            {
                string role = worker.name switch
                {
                    "Site manager" or "Dispatch lead" => "Manager",
                    var name when name.Contains(" guard ", StringComparison.Ordinal) => "Guard",
                    _ => "Worker",
                };
                DisableVisuals(worker.transform, "Worker uniform", "Helmet", "Look direction / visor");
                Model(role, role + " rainwear", worker.transform, Vector3.zero, 180f, animated: true);
            }

            Transform bird = mission.animal.bird;
            DisableVisuals(bird, "Bird body", "Bird wings", "Bird bill");
            Model("Bird", "Forest bird model", bird, Vector3.zero, 180f);
        }

        private static void OffsetGroundVisual(Transform ground)
        {
            // The yard floors overlap this surface. Lower the mesh and counter-shift its collider.
            var collider = ground.GetComponent<BoxCollider>();
            float offset = .025f / ground.localScale.y - collider.center.y;
            ground.localPosition -= Vector3.up * (offset * ground.localScale.y);
            collider.center += Vector3.up * offset;
        }

        private static void AddOvercastFill(Transform expansion)
        {
            const string name = "Overcast fill";
            if (expansion.Find(name) != null) return;
            var fill = new GameObject(name).AddComponent<Light>();
            fill.transform.SetParent(expansion, false);
            fill.transform.localRotation = Quaternion.Euler(40f, 148f, 0f);
            fill.type = LightType.Directional;
            fill.shadows = LightShadows.None;
            fill.color = new Color(.77f, .86f, 1f);
            fill.intensity = .36f;
        }

        internal static void Vehicle(Transform expansion, string name, string asset, float yaw)
        {
            Transform chassis = expansion.Find(name);
            // The original cab and tyres are siblings of the chassis, with the same offsets on every vehicle.
            foreach (Transform part in expansion)
            {
                if (part.name != "Cab" && part.name != "Tyre") continue;
                Vector3 offset = part.localPosition - chassis.localPosition;
                if (Mathf.Abs(offset.x) < 1.3f && Mathf.Abs(offset.z) < 1.6f)
                    part.GetComponent<Renderer>().enabled = false;
            }
            Equipment(expansion, name, asset, yaw);
        }

        internal static void Equipment(Transform expansion, string name, string asset, float yaw = 0f)
        {
            Transform block = expansion.Find(name);
            // Leave the existing colliders and their baked NavMesh in place.
            block.GetComponent<Renderer>().enabled = false;
            Vector3 ground = block.localPosition;
            ground.y = 0f;
            Model(asset, name + " model", expansion, ground, yaw);
        }

        private static void DisableVisuals(Transform root, params string[] children)
        {
            foreach (Transform child in root)
                if (children.Contains(child.name) && child.TryGetComponent(out Renderer renderer))
                    renderer.enabled = false;
        }

        private static void Model(string asset, string name, Transform parent, Vector3 position, float yaw = 0f, bool animated = false)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                existing.SetLocalPositionAndRotation(position, rotation);
                return;
            }
            string path = ModelFolder + asset + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new FileNotFoundException("Import the Mission 1 model before applying it.", path);
            var mesh = prefab.GetComponentInChildren<MeshFilter>();
            var skinned = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
            bool hasMesh = animated ? skinned != null && skinned.sharedMesh != null : mesh != null && mesh.sharedMesh != null;
            if (!hasMesh || prefab.GetComponentInChildren<Collider>() != null)
                throw new InvalidDataException("Expected a render mesh without colliders in " + path);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            model.name = name;
            model.transform.SetLocalPositionAndRotation(position, rotation);
            foreach (Transform child in model.GetComponentsInChildren<Transform>())
                child.gameObject.layer = parent.gameObject.layer;
            if (!animated) return;
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterAnimationSetup.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (model.GetComponent<ActorAnimation>() == null) model.AddComponent<ActorAnimation>();
        }
    }

    internal sealed class MissionOneModelImporter : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(MissionOneModels.ModelFolder, StringComparison.Ordinal)) return;
            var model = (ModelImporter)assetImporter;
            // The four characters carry their walk/run/crouch clips; every other model is static.
            model.importAnimation = Array.IndexOf(CharacterAnimationSetup.Characters,
                Path.GetFileNameWithoutExtension(assetPath)) >= 0;
            model.addCollider = false;
            model.importCameras = false;
            model.importLights = false;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        // Hair, eyebrows and eyelashes are cards with a transparent texture: cut out instead of drawing solid.
        private void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith(MissionOneModels.ModelFolder, StringComparison.Ordinal)) return;
            string name = material.name.ToLowerInvariant();
            if (!(name.Contains("eyebrow") || name.Contains("eyelash") || name.Contains("short0") || name.Contains("hair")))
                return;
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", .5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetFloat("_Cull", 0f);
        }
    }
}
