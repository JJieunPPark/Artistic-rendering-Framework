using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class L0Capture
{
    const string ScenePath = "Assets/Scenes/L0.unity";

    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/L0/Hiyori/Hiyori_Tomoe.fbx");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        foreach (var light in instance.GetComponentsInChildren<Light>(true))
            light.enabled = false;
        foreach (var camera in instance.GetComponentsInChildren<Camera>(true))
            camera.enabled = false;
        var body = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .OrderByDescending(r => r.sharedMesh.vertexCount).First();
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Debug.Log($"L0 mesh {renderer.name} {renderer.bounds} {renderer.sharedMaterials.Length} slots");
            if (renderer.sharedMaterials.All(m => m && m.name.StartsWith("mmd_tools_rigid_")))
                renderer.enabled = false;
            foreach (var material in renderer.sharedMaterials)
                if (!material || material.shader.name != "lilToon" || !material.shader.isSupported)
                    throw new Exception("Unexpected material on " + renderer.name);
        }
        var bounds = body.bounds;
        float height = bounds.size.y;
        var center = bounds.center;
        var face = center + Vector3.up * height * 0.40f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.gray;
        RenderSettings.skybox = null;
        var key = new GameObject("White Directional Light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = Color.white;
        key.intensity = 1;
        key.transform.rotation = Quaternion.LookRotation(new Vector3(0.4f,-0.55f,-0.75f));
        RenderSettings.sun = key;
        AddCamera("Front", center + Vector3.up * height * 0.24f, 0, height * 0.32f, height);
        AddCamera("ThreeQuarter", center + Vector3.up * height * 0.24f, 45, height * 0.32f, height);
        AddCamera("Profile", center + Vector3.up * height * 0.24f, 90, height * 0.32f, height);
        AddCamera("Face", face, 0, height * 0.13f, height);
        AddCamera("Full", center, 0, height * 0.58f, height).enabled = true;
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
        Capture();
    }

    static Camera AddCamera(string name, Vector3 focus, float yaw, float size, float height)
    {
        var cam = new GameObject(name).AddComponent<Camera>();
        var direction = Quaternion.Euler(0,yaw,0) * Vector3.forward;
        cam.transform.position = focus + direction * height * 2;
        cam.transform.rotation = Quaternion.LookRotation(-direction);
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.farClipPlane = height * 5;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.43f,0.43f,0.43f);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        cam.enabled = false;
        return cam;
    }

    [MenuItem("Tools/Phase L0/Capture review images")]
    public static void Capture()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Directory.CreateDirectory("PhaseL0/Review");
        foreach (var cam in scene.GetRootGameObjects().Select(root => root.GetComponent<Camera>()).Where(camera => camera))
        {
            var target = RenderTexture.GetTemporary(1024,1024,24,RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(1024,1024,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture = target;
                cam.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0,0,1024,1024),0,0);
                pixels.Apply();
                File.WriteAllBytes("PhaseL0/Review/" + cam.name + ".png",pixels.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
        foreach (var message in ShaderUtil.GetShaderMessages(Shader.Find("lilToon")))
            if (message.severity.ToString() == "Error") throw new Exception(message.message);
    }
}
