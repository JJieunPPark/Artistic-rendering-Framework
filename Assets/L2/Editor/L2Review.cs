using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class L2Review
{
    const string Baseline = "Assets/Scenes/AruBaseline.unity";
    const string Scene = "Assets/L2/Scenes/AruLighting.unity";

    const string Review = "PhaseL2/Review/";

    static Renderer Body() => Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)
        .Single(r => r.sharedMaterials.Length == 29);

    public static void Open()
    {
        EditorSceneManager.OpenScene(Scene);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Material>("Assets/L2/Materials/Face.mat");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.ExecuteMenuItem("Window/General/Inspector");
    }

    public static void Run()
    {
        Directory.CreateDirectory(Review);
        EditorSceneManager.OpenScene(Baseline);
        Capture("Baseline");
        RenderSettings.sun.gameObject.SetActive(true);
        Capture("LitBaseline");
        RenderSettings.sun.gameObject.SetActive(false);
        var originals = Body().sharedMaterials.Select(m => AssetDatabase.GetAssetPath(m)).ToArray();
        EditorSceneManager.OpenScene(Scene);
        var body = Body();
        var copies = body.sharedMaterials;
        for (int i = 0; i < copies.Length; i++)
        {
            var a = AssetDatabase.LoadAssetAtPath<Material>(originals[i]);
            var b = copies[i];
            if (a == b || a.mainTexture != b.mainTexture || a.color != b.color ||
                a.renderQueue != b.renderQueue || a.shader.name.Contains("Cutout") != b.shader.name.Contains("Cutout"))
                throw new Exception("Slot mismatch " + a.name);
            foreach (var key in new[]{"_Cutoff","_Cull","_OutlineWidth","_AlphaMaskMode","_UseShadow"})
                if (a.HasProperty(key) && a.GetFloat(key) != b.GetFloat(key)) throw new Exception(a.name + key);
        }
        Debug.Log($"L2 slots {copies.Length}, textures {copies.Select(m=>m.mainTexture).Distinct().Count()}");
        var test = copies.Select(m => new Material(m) { hideFlags = HideFlags.HideAndDontSave }).ToArray();
        body.sharedMaterials = test;
        var sun = RenderSettings.sun;
        var initial = sun.transform.rotation;
        void Set(string name, float value) { foreach (var m in test) m.SetFloat(name,value); }
        void Tint(string name, Color value) { foreach (var m in test) m.SetColor(name,value); }
        try
        {
            // Warm up the first render after changing scenes before measuring.
            Capture(null);
            Capture("Disabled");
            Set("_DirectEnabled",1);
            Set("_FormEnabled",1);
            Set("_ArtView",0);
            Capture("Original");
            sun.gameObject.SetActive(true);
            Set("_ArtView",3);
            Set("_DirectEnabled",0);
            Set("_FormEnabled",0);
            Capture("LitDisabled");
            Set("_DirectEnabled",1);
            Set("_FormEnabled",1);
            foreach (int angle in new[]{0,90,180})
            {
                sun.transform.rotation = Quaternion.Euler(0,angle,0) * initial;
                Set("_ArtView",1); Capture("Direct" + angle);
                Set("_ArtView",2); Capture("Form" + angle);
                Set("_ArtView",3); Capture("Final" + angle);
            }
            sun.transform.rotation = initial;
            Tint("_DirectColor",new Color(1,0.55f,0.3f));
            Capture("DirectTint");
            Tint("_DirectColor",Color.white);
            Tint("_FormColor",new Color(0.3f,0.6f,1));
            Capture("FormTint");
            Set("_ArtView",2);
            Set("_FormThreshold",0.45f); Capture("Threshold");
            Set("_FormSoftness",0.45f); Capture("Softness");
            Set("_ArtView",3);
            Set("_DirectInfluence",0);
            Set("_FormInfluence",0);
            Capture("WhiteZero");
            sun.color = new Color(0.35f,0.65f,1);
            Capture("BlueZero");
            Set("_DirectInfluence",1);
            Set("_FormInfluence",1);
            Capture("BlueOne");
            Set("_FormEnabled",0);
            Capture("DirectOnly");
            Set("_DirectEnabled",0);
            Set("_FormEnabled",1);
            Capture("FormOnly");
            Set("_FormOpacity",0);
            Capture("ZeroOpacity");
            foreach (var shader in copies.Select(m => m.shader).Distinct())
            {
                if (!shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new Exception("Shader unavailable: " + shader.name);
                Debug.Log($"L2 verified {shader.name} ({shader.passCount} passes)");
            }
        }
        finally
        {
            body.sharedMaterials = copies;
            foreach (var m in test) Object.DestroyImmediate(m);
            sun.transform.rotation = initial;
            sun.color = Color.white;
            sun.gameObject.SetActive(false);
        }
        Debug.Log("L2 review done");
    }

    static void Capture(string name)
    {
        var cam = GameObject.Find("Full").GetComponent<Camera>();
        var old = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(768,768,24,RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(768,768,TextureFormat.RGB24,false);
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            pixels.ReadPixels(new Rect(0,0,768,768),0,0);
            pixels.Apply();
            if (name != null) File.WriteAllBytes(Review + name + ".png", pixels.EncodeToPNG());
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(pixels);
        }
    }
}
