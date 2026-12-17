using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CharacterComparison
{
    const string ScenePath = "Assets/Scenes/CharacterComparison.unity";
    const string GroupName = "Comparison Subjects";
    static readonly string[] Categories = {"Face","Skin","Hair","Eyes","Clothing","Metal","Unclassified"};

    public static void Initialize()
    {
        if (File.Exists(ScenePath)) throw new IOException(ScenePath);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/L0.unity");
        if (!EditorSceneManager.SaveScene(scene,ScenePath,true)) throw new IOException(ScenePath);
        scene = EditorSceneManager.OpenScene(ScenePath);
        var reference = scene.GetRootGameObjects().Single(o => o.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0);
        reference.transform.SetParent(new GameObject(GroupName).transform,true);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
    }

    [MenuItem("Tools/Character Comparison/Add selected model")]
    public static void AddSelected()
    {
        var model = Selection.activeObject as GameObject;
        var path = AssetDatabase.GetAssetPath(model);
        if (!model || !EditorUtility.IsPersistent(model) || PrefabUtility.GetPrefabAssetType(model) == PrefabAssetType.NotAPrefab)
            throw new InvalidOperationException("Select an imported model or prefab in the Project window.");
        VerifyVrmAttributes(path);
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open CharacterComparison.unity first.");
        var group = scene.GetRootGameObjects().Single(o => o.name == GroupName).transform;
        var shader = Shader.Find("lilToon");
        if (!shader || !shader.isSupported) throw new InvalidOperationException("lilToon is unavailable.");
        var fullCamera = scene.GetRootGameObjects().Single(o => o.name == "Full").GetComponent<Camera>();
        // L0 Full uses 0.58 character heights for its orthographic half-height.
        float comparisonHeight = fullCamera.orthographicSize / 0.58f;
        Vector3 comparisonCenter = fullCamera.transform.position + fullCamera.transform.forward * (2 * comparisonHeight);
        var folder = AssetDatabase.GenerateUniqueAssetPath("Assets/CharacterTests/" + Path.GetFileNameWithoutExtension(path) + "_Materials");
        var wrapper = new GameObject(model.name + " (comparison)");
        try
        {
            wrapper.transform.SetParent(group,false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model,scene);
            instance.transform.SetParent(wrapper.transform,true);
            var sourceBounds = BoundsOf(instance);
            wrapper.transform.localScale = Vector3.one * (comparisonHeight / sourceBounds.size.y);
            wrapper.transform.position = comparisonCenter - BoundsOf(instance).center;
            foreach (var component in instance.GetComponentsInChildren<Behaviour>(true))
                if (component is Light || component is Camera || component is AudioListener)
                {
                    component.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                }
            foreach (var category in Categories) Directory.CreateDirectory(folder + "/" + category);
            AssetDatabase.Refresh();
            var copies = new Dictionary<Material,Material>();
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    var source = slots[i];
                    if (!source) continue;
                    if (!copies.TryGetValue(source,out var copy))
                    {
                        copy = CopyMaterial(source,shader);
                        string name = string.Concat(source.name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                        string target = folder + "/" + Classify(source.name) + "/" + name + ".mat";
                        AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(target));
                        copies.Add(source,copy);
                    }
                    slots[i] = copy;
                }
                renderer.sharedMaterials = slots;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            AssetDatabase.SaveAssets();
        }
        catch
        {
            Object.DestroyImmediate(wrapper);
            if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            throw;
        }
        foreach (Transform subject in group) subject.gameObject.SetActive(subject == wrapper.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = wrapper;
    }

    [MenuItem("Tools/Character Comparison/Show selected subject")]
    public static void ShowSelected()
    {
        var subject = Selection.activeTransform;
        if (!subject || subject.gameObject.scene.path != ScenePath ||
            !subject.parent || subject.parent.name != GroupName)
            throw new InvalidOperationException("Select a direct child of Comparison Subjects.");
        foreach (Transform child in subject.parent)
        {
            Undo.RecordObject(child.gameObject,"Switch comparison subject");
            child.gameObject.SetActive(child == subject);
        }
        EditorSceneManager.MarkSceneDirty(subject.gameObject.scene);
    }

    static Bounds BoundsOf(GameObject subject)
    {
        var renderers = subject.GetComponentsInChildren<Renderer>(true)
            .Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer)).ToArray();
        if (renderers.Length == 0) throw new InvalidOperationException("No enabled character mesh.");
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.y < 0.00001f) throw new InvalidOperationException("Empty character bounds.");
        return bounds;
    }

    // UniGLTF rebuilds tangents. Detect authored channels before accepting a comparison.
    static void VerifyVrmAttributes(string path)
    {
        if (!path.EndsWith(".vrm",StringComparison.OrdinalIgnoreCase)) return;
        using var reader = new BinaryReader(File.OpenRead(path));
        if (reader.ReadUInt32() != 0x46546C67 || reader.ReadUInt32() != 2)
            throw new InvalidDataException("Expected a binary glTF 2 VRM.");
        reader.ReadUInt32();
        int length = checked((int)reader.ReadUInt32());
        if (reader.ReadUInt32() != 0x4E4F534A || length > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Invalid VRM JSON chunk.");
        string json = System.Text.Encoding.UTF8.GetString(reader.ReadBytes(length));
        var keys = System.Text.RegularExpressions.Regex.Matches(json,
            @"""(TANGENT|TEXCOORD_[0-9]+)""\s*:\s*\d+");
        foreach (System.Text.RegularExpressions.Match key in keys)
        {
            string channel = key.Groups[1].Value;
            if (channel != "TEXCOORD_0" && channel != "TEXCOORD_1")
                throw new InvalidDataException("UniVRM cannot guarantee original " + channel +
                    " values. Use a source FBX with imported vertex attributes for this comparison.");
        }
    }
    static Material CopyMaterial(Material source, Shader shader)
    {
        if (source.shader && source.shader.name.Contains("lilToon")) return new Material(source);
        var copy = new Material(shader);
        var texture = source.mainTexture;
        if (texture)
        {
            copy.mainTexture = texture;
            copy.mainTextureScale = source.mainTextureScale;
            copy.mainTextureOffset = source.mainTextureOffset;
        }
        foreach (string property in new[]{"_BaseColor","_Color"})
            if (source.HasProperty(property)) { copy.color = source.GetColor(property); break; }
        return copy;
    }

    static string Classify(string name)
    {
        string[][] terms = {
            new[]{"face","顔","얼굴"},new[]{"skin","body","肌","身体","首","피부"},
            new[]{"hair","髪","머리카락"},new[]{"eye","iris","瞳","白目","目の光","눈"},
            new[]{"cloth","shirt","jacket","dress","シャツ","ジャケット","의상"},
            new[]{"metal","buckle","金具","バックル","금속"}
        };
        var matches = Enumerable.Range(0,terms.Length)
            .Where(i => terms[i].Any(term => name.IndexOf(term,StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
        return matches.Length == 1 ? Categories[matches[0]] : "Unclassified";
    }
}
