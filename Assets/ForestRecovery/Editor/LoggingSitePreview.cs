using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestRecovery.Editor
{
    // Renders an overhead map and a few eye-level views of the logging site to Documentation/Evidence.
    internal static class LoggingSitePreview
    {
        private const string Folder = "Documentation/Evidence/logging-site";

        [MenuItem("Forest Recovery/Capture Logging Site Previews")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(LoggingSiteBuilder.ScenePath);
            Directory.CreateDirectory(Folder);
            bool fog = RenderSettings.fog;
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.29f, .37f, .40f);

            RenderSettings.fog = false;
            camera.orthographic = true;
            camera.orthographicSize = 138f;
            camera.farClipPlane = 400f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 150f, -2f), Quaternion.Euler(90f, 0f, 0f));
            Save(camera, "overview", 1400, 1960);

            RenderSettings.fog = fog;
            camera.orthographic = false;
            camera.fieldOfView = 60f;
            camera.farClipPlane = 140f;
            Shot(camera, "01-start", new Vector3(-48f, 3.2f, -110f), new Vector3(-30f, 1f, -86f));
            Shot(camera, "02-pool-crew", new Vector3(-12f, 4f, -64f), new Vector3(3f, 1f, -52f));
            Shot(camera, "03-cutline", new Vector3(8f, 4f, 0f), new Vector3(22f, 1f, 10f));
            Shot(camera, "04-canopy", new Vector3(28f, 4.5f, -3f), new Vector3(42f, 3f, 3f));
            Shot(camera, "04b-vine", new Vector3(34.5f, 4.6f, -2.5f), new Vector3(40.2f, 6.5f, 3f));
            Shot(camera, "04c-ledge", new Vector3(37f, 1.5f, -2f), new Vector3(41f, -.5f, 6.2f));
            Shot(camera, "05-conveyor", new Vector3(50f, 4f, -14f), new Vector3(63f, 1f, -2f));
            Shot(camera, "06-campsite", new Vector3(58f, 5f, 104f), new Vector3(38f, 1f, 108f));
            Shot(camera, "07-squeeze", new Vector3(10f, 2f, 87f), new Vector3(-6f, 1.2f, 72f));
            Shot(camera, "08-leaders-camp", new Vector3(-17f, 6f, 60f), new Vector3(-40f, 1f, 62f));
            Shot(camera, "09-escape", new Vector3(-48f, 4f, 52f), new Vector3(-56f, 1f, 20f));
            Shot(camera, "10-elephant", new Vector3(-66f, 3.2f, -41f), new Vector3(-72f, 1.7f, -37.5f));
            Object.DestroyImmediate(camera.gameObject);
            Debug.Log("Logging site previews saved to " + Folder);
        }

        private static void Shot(Camera camera, string name, Vector3 from, Vector3 to)
        {
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            Save(camera, name, 1280, 720);
        }

        private static void Save(Camera camera, string name, int width, int height)
        {
            var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes($"{Folder}/{name}.png", image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }
}
