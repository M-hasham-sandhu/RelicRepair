using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RelicRepair
{
    public static class CreateWorkshop
    {
        private const string ScenePath = "Assets/RelicRepair/Scenes/Workshop.unity";

        public static void RefreshMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/RelicRepair/Scenes/Plaque.mat");
            if (material == null) throw new System.InvalidOperationException("Plaque material is missing.");
            material.shader = Shader.Find("Unlit/Transparent");
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new System.InvalidOperationException("Workshop scene already exists.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Workshop Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -5);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.045f, .065f, .10f);
            camera.orthographic = true;
            camera.orthographicSize = 1.8f;

            var plaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plaque.name = "Museum Plaque";
            plaque.transform.localScale = Vector3.one * 2.05f;
            var material = new Material(Shader.Find("Unlit/Transparent"));
            AssetDatabase.CreateAsset(material, "Assets/RelicRepair/Scenes/Plaque.mat");
            plaque.GetComponent<MeshRenderer>().sharedMaterial = material;
            var cleaning = new SerializedObject(plaque.AddComponent<RelicCleaning>());
            cleaning.FindProperty("view").objectReferenceValue = camera;
            cleaning.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Could not save Workshop scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
    }
}

