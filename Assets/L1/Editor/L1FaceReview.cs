using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class L1FaceReview
{
    const string SceneFile = "Assets/Scenes/L1Face.unity";
    const string MaterialFile = "Assets/L1/Materials/HiyoriFace.mat";

    public static void Build()
    {
        if (File.Exists(SceneFile) || File.Exists(MaterialFile))
            throw new IOException("L1 assets already exist.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/L0.unity");
        if (!EditorSceneManager.SaveScene(scene, SceneFile, true)) throw new IOException(SceneFile);
        scene = EditorSceneManager.OpenScene(SceneFile);
        var original = AssetDatabase.LoadAssetAtPath<Material>("Assets/L0/Hiyori/Materials/顔.mat");
        var face = new Material(original);
        face.SetFloat("_UseShadow",1);
        face.SetFloat("_ShadowStrength",0.65f);
        face.SetFloat("_ShadowBorder",0.40f);
        face.SetFloat("_ShadowBlur",0.055f);
        face.SetFloat("_AsUnlit",0.12f);
        face.SetColor("_ShadowColor",new Color(0.89f,0.82f,0.80f,1));
        face.SetColor("_Shadow2ndColor",Color.clear);
        AssetDatabase.CreateAsset(face,MaterialFile);
        var body = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)
            .Single(r => r.sharedMaterials.Contains(original));
        var slots = body.sharedMaterials;
        int index = Array.IndexOf(slots,original);
        slots[index] = face;
        body.sharedMaterials = slots;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        var cam = GameObject.Find("Face").GetComponent<Camera>();
        foreach (var root in scene.GetRootGameObjects())
            if (root.TryGetComponent<Camera>(out var other)) other.enabled = other == cam;
        EditorSceneManager.SaveScene(scene);
        Capture();
    }

    public static void Capture()
    {
        var scene = EditorSceneManager.OpenScene(SceneFile);
        var original = AssetDatabase.LoadAssetAtPath<Material>("Assets/L0/Hiyori/Materials/顔.mat");
        var face = AssetDatabase.LoadAssetAtPath<Material>(MaterialFile);
        var body = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)
            .Single(r => r.sharedMaterials.Contains(face));
        var slots = body.sharedMaterials;
        int index = Array.IndexOf(slots,face);
        var camera = GameObject.Find("Face").GetComponent<Camera>();
        var light = RenderSettings.sun;
        var initialLight = light.transform.rotation;
        var distance = body.bounds.size.y * 2;
        var focus = camera.transform.position + camera.transform.forward * distance;
        Directory.CreateDirectory("PhaseL1/Review");
        foreach (string view in new[]{"Front","ThreeQuarter","Profile","Backlight"})
        {
            float yaw = view == "Profile" ? 90 : view == "ThreeQuarter" ? 45 : 0;
            var direction = Quaternion.Euler(0,yaw,0) * Vector3.forward;
            camera.transform.SetPositionAndRotation(focus + direction * distance,Quaternion.LookRotation(-direction));
            light.transform.rotation = Quaternion.Euler(0,view == "Backlight" ? 180 : 0,0) * initialLight;
            foreach (var material in new[]{original,face})
            {
                slots[index] = material;
                body.sharedMaterials = slots;
                SaveImage(camera,"PhaseL1/Review/" + view + (material == face ? "-L1.png" : "-L0.png"));
            }
        }
        EditorSceneManager.OpenScene(SceneFile);
    }

    static void SaveImage(Camera camera,string path)
    {
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1024,1024,24,RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(1024,1024,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,1024,1024),0,0);
            pixels.Apply();
            File.WriteAllBytes(path,pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
