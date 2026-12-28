using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Artistic.L2
{
    public sealed class ArtisticLightingWindow : EditorWindow
    {
        static readonly string[] ScopeNames = { "Character", "Group", "Material" };
        static readonly string[] Views = { "Original Rendering", "Direct Light Mask", "Form Shadow Mask", "Final Composite", "Cast Shadow Mask", "Shadow Overlap Mask" };
        static readonly string[] Modes = { "Multiply", "Add", "Screen" };
        static readonly string[] Direct = { "_DirectEnabled", "_DirectColor", "_DirectIntensity", "_DirectInfluence", "_DirectOpacity", "_DirectBlend" };
        static readonly string[] Form = { "_FormEnabled", "_FormColor", "_FormIntensity", "_FormThreshold", "_FormSoftness", "_FormInfluence", "_FormOpacity", "_FormBlend" };
        static readonly string[] Cast = Form.Select(field => field.Replace("_Form", "_Cast")).ToArray();
        static readonly string[] Fields = Direct.Concat(Form).Concat(Cast).ToArray();
        static readonly Type Picker = typeof(EditorWindow).Assembly.GetType("UnityEditor.ColorPicker");
        static string PresetKey => "ArtisticLighting." + Application.dataPath + ".Preset";

        [SerializeField] int scope, group, individual;
        [SerializeField] bool directOpen = true, formOpen = true, castOpen = true, lightOpen;
        [SerializeField] Vector2 scroll;
        readonly LightingGesture gesture = new LightingGesture();
        readonly Dictionary<string, LightingPalette> palettes = new Dictionary<string, LightingPalette>();
        Material[] all = Array.Empty<Material>();
        Material[] targets = Array.Empty<Material>();
        string[] names, groups;
        LightingPreset preset;
        Light sun;
        bool sawPicker, dragging;
        double lastEdit;

        [MenuItem("Tools/Artistic Lighting")]
        public static void Open()
        {
            var window = GetWindow<ArtisticLightingWindow>("Artistic Lighting");
            window.minSize = new Vector2(370, 370);
            window.Refresh();
        }

        void OnEnable()
        {
            preset = JsonUtility.FromJson<LightingPreset>(EditorPrefs.GetString(PresetKey, "{}"));
            Undo.undoRedoPerformed += AfterUndo;
            EditorApplication.hierarchyChanged += Refresh;
            EditorApplication.projectChanged += Refresh;
            EditorApplication.playModeStateChanged += PlayState;
            Refresh();
        }

        void OnDisable()
        {
            Finish();
            Undo.undoRedoPerformed -= AfterUndo;
            EditorApplication.hierarchyChanged -= Refresh;
            EditorApplication.projectChanged -= Refresh;
            EditorApplication.playModeStateChanged -= PlayState;
        }

        void PlayState(PlayModeStateChange state) => Refresh();

        static string GroupOf(Material material)
        {
            switch (material.name)
            {
                case "Eye": case "Eye_hi": return "Eyes";
                case "Skin": case "Hand": return "Skin";
                case "Hair_Back": case "Hair_Front": case "Hair_Side": return "Hair";
                case "Horn_Meltal": case "Metal1": case "Coat_Metal1": case "Coat_Metal2": return "Metal";
                case "Face": case "Face_Mouth": case "Face_parts": case "Face_EdgeOFF1":
                case "Morph_parts": case "tere": case "tere_red": return "Face";
                case "Halo": case "Horn": return "Accessories";
                default: return "Clothing";
            }
        }

        static bool IsLightingMaterial(Material material)
        {
            if (!material || !material.shader || !AssetDatabase.IsMainAsset(material)) return false;
            var shader = material.shader.name;
            return (shader == "Artistic/L2/lilToonOpaque" || shader == "Artistic/L2/lilToonCutout")
                && AssetDatabase.GetAssetPath(material).StartsWith("Assets/", StringComparison.Ordinal);
        }

        void Refresh()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var found = scene.isLoaded
                ? scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                    .SelectMany(r => r.sharedMaterials)
                    .Where(IsLightingMaterial)
                    .Distinct().OrderBy(m => m.name, StringComparer.Ordinal).ToArray()
                : Array.Empty<Material>();
            sun = found.Length > 0 ? RenderSettings.sun : null;
            if (!all.SequenceEqual(found))
            {
                Finish();
                all = found;
                names = all.Select(m => m.name).ToArray();
                groups = all.Select(GroupOf).Distinct().OrderBy(s => s).ToArray();
                SelectScope();
            }
            Repaint();
        }

        void SelectScope()
        {
            Finish();
            if (Event.current != null) GUIUtility.keyboardControl = 0;
            if (all.Length == 0) { targets = all; return; }
            individual = Mathf.Clamp(individual, 0, all.Length - 1);
            group = Mathf.Clamp(group, 0, groups.Length - 1);
            targets = scope == 0 ? all : scope == 1
                ? all.Where(m => GroupOf(m) == groups[group]).ToArray()
                : new[] { all[individual] };
        }

        void Finish()
        {
            gesture.Finish();
            dragging = sawPicker = false;
        }

        void Update()
        {
            if (!gesture.Active) return;
            if (gesture.Picking && Picker != null && Resources.FindObjectsOfTypeAll(Picker).Length > 0)
            {
                sawPicker = true;
                return;
            }
            if (!dragging && GUIUtility.hotControl == 0 && (sawPicker || EditorApplication.timeSinceStartup - lastEdit > 0.6))
                Finish();
        }

        void OnInspectorUpdate() => Repaint();

        void AfterUndo()
        {
            gesture.Finish(false);
            dragging = sawPicker = false;
            Sync();
        }

        void Sync()
        {
            Repaint();
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        void OnGUI()
        {
            var evt = Event.current;
            if (evt.type == EventType.MouseDown && !sawPicker) Finish();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Undo", EditorStyles.toolbarButton)) { Finish(); Undo.PerformUndo(); }
                if (GUILayout.Button("Redo", EditorStyles.toolbarButton)) { Finish(); Undo.PerformRedo(); }
                GUILayout.FlexibleSpace();
                GUILayout.Label(targets.Length > 0 ? "● Live Editing" : "No target", EditorStyles.miniBoldLabel);
            }
            if (targets.Length == 0 || targets.Any(m => !m))
            {
                EditorGUILayout.HelpBox("Use a LAMPT Opaque or Cutout material from Assets in the active scene.", MessageType.Info);
                return;
            }
            EditorGUI.BeginChangeCheck();
            scope = GUILayout.Toolbar(scope, ScopeNames);
            if (scope == 1) group = EditorGUILayout.Popup("Group", group, groups);
            if (scope == 2) individual = EditorGUILayout.Popup("Material", individual, names);
            if (EditorGUI.EndChangeCheck()) SelectScope();
            EditorGUILayout.LabelField($"{targets.Length} materials", EditorStyles.miniBoldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawProperty("_ArtView");
            Layer("Direct Light", Direct, ref directOpen);
            Layer("Form Shadow", Form, ref formOpen);
            Layer("Cast Shadow", Cast, ref castOpen);
            if (castOpen) EditorGUILayout.HelpBox("Threshold and Softness remap sampled shadow coverage. Set shadow filtering and bias on the light.", MessageType.None);
            DrawLight();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save preset"))
                {
                    preset = LightingPreset.Capture(targets, Fields);
                    EditorPrefs.SetString(PresetKey, JsonUtility.ToJson(preset));
                }
                using (new EditorGUI.DisabledScope(preset == null || preset.values.Count == 0))
                    if (GUILayout.Button("Recall preset")) Recall();
            }
            EditorGUILayout.LabelField("Preset stores shared layer values only.", EditorStyles.miniLabel);
            EditorGUILayout.EndScrollView();
            if (gesture.Active && !gesture.Picking && GUIUtility.hotControl != 0)
                dragging = true;
            if (evt.rawType == EventType.MouseUp && !gesture.Picking) Finish();
        }

        void Layer(string title, string[] fields, ref bool expanded)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                expanded = EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
                if (GUILayout.Button("Reset layer", EditorStyles.miniButton, GUILayout.Width(86))) ResetFields(fields);
            }
            if (expanded) foreach (string field in fields) DrawProperty(field);
            EditorGUILayout.Space(5);
        }

        LightingPalette Palette(string field)
        {
            if (!palettes.TryGetValue(field, out var palette))
                palettes[field] = palette = LightingPalette.Read(field);
            return palette;
        }

        void DrawProperty(string field)
        {
            var shader = targets[0].shader;
            int index = shader.FindPropertyIndex(field);
            var label = new GUIContent(shader.GetPropertyDescription(index));
            bool color = field.EndsWith("Color", StringComparison.Ordinal);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                if (color)
                {
                    Color value = targets[0].GetColor(field);
                    EditorGUI.showMixedValue = targets.Any(m => !m.GetColor(field).Equals(value));
                    var next = EditorGUILayout.ColorField(label, value, true, true, true);
                    if (EditorGUI.EndChangeCheck()) Edit(field, next);
                }
                else
                {
                    float value = targets[0].GetFloat(field);
                    EditorGUI.showMixedValue = targets.Any(m => m.GetFloat(field) != value);
                    float next;
                    if (field.EndsWith("Enabled", StringComparison.Ordinal))
                        next = EditorGUILayout.Toggle(label, value != 0) ? 1 : 0;
                    else if (field == "_ArtView" || field.EndsWith("Blend", StringComparison.Ordinal))
                        next = EditorGUILayout.Popup(label.text, (int)value, field == "_ArtView" ? Views : Modes);
                    else
                    {
                        Vector2 limits = shader.GetPropertyRangeLimits(index);
                        next = EditorGUILayout.Slider(label, value, limits.x, limits.y);
                    }
                    if (EditorGUI.EndChangeCheck()) Edit(field, new Color(next, 0, 0, 0));
                }
                EditorGUI.showMixedValue = false;
                if (GUILayout.Button("Reset", EditorStyles.miniButton, GUILayout.Width(48))) ResetFields(new[]{field});
            }
            if (!color) return;
            var colors = Palette(field).colors;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Recent Colors", EditorStyles.miniLabel, GUILayout.Width(100));
                for (int i = 0; i < 4; i++)
                {
                    var rect = GUILayoutUtility.GetRect(30, 18, GUILayout.ExpandWidth(true));
                    using (new EditorGUI.DisabledScope(i >= colors.Count))
                    {
                        if (GUI.Button(rect, GUIContent.none, EditorStyles.miniButton))
                        {
                            var chosen = colors[i];
                            Edit(field, chosen);
                            Finish();
                        }
                    }
                    if (i < colors.Count && Event.current.type == EventType.Repaint)
                    {
                        Color c = colors[i];
                        c.a = 1;
                        EditorGUI.DrawRect(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4), c);
                    }
                }
            }
        }

        void Edit(string field, Color value)
        {
            bool color = field.EndsWith("Color", StringComparison.Ordinal);
            gesture.Begin(field, targets, color ? Palette(field) : null);
            lastEdit = EditorApplication.timeSinceStartup;
            foreach (var m in targets)
            {
                if (color) m.SetColor(field, value);
                else m.SetFloat(field, value.r);
                EditorUtility.SetDirty(m);
            }
            Sync();
        }

        void ResetFields(string[] fields)
        {
            Finish();
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(targets, "Reset Artistic Lighting");
            foreach (var field in fields)
            {
                bool color = field.EndsWith("Color", StringComparison.Ordinal);
                if (color)
                {
                    var first = targets[0];
                    Color defaultColor = first.shader.GetPropertyDefaultVectorValue(first.shader.FindPropertyIndex(field));
                    if (!first.GetColor(field).Equals(defaultColor)) Palette(field).Remember(field, first.GetColor(field));
                }
                foreach (var m in targets)
                {
                    int index = m.shader.FindPropertyIndex(field);
                    if (color) m.SetColor(field, m.shader.GetPropertyDefaultVectorValue(index));
                    else m.SetFloat(field, m.shader.GetPropertyDefaultFloatValue(index));
                    EditorUtility.SetDirty(m);
                }
            }
            Undo.IncrementCurrentGroup();
            Sync();
        }

        void Recall()
        {
            Finish();
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(targets, "Recall Artistic Lighting");
            foreach (var entry in preset.values)
            {
                if (!Fields.Contains(entry.property)) continue;
                bool color = entry.property.EndsWith("Color", StringComparison.Ordinal);
                if (color && !targets[0].GetColor(entry.property).Equals(entry.data))
                    Palette(entry.property).Remember(entry.property, targets[0].GetColor(entry.property));
                foreach (var m in targets)
                {
                    if (color) m.SetColor(entry.property, entry.data);
                    else m.SetFloat(entry.property, entry.data.r);
                    EditorUtility.SetDirty(m);
                }
            }
            Undo.IncrementCurrentGroup();
            Sync();
        }

        void DrawLight()
        {
            if (!sun || sun.gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene()) return;
            lightOpen = EditorGUILayout.Foldout(lightOpen, "Directional Light", true, EditorStyles.foldoutHeader);
            if (!lightOpen) return;
            void Change(string key, Object owner, Action action)
            {
                gesture.Begin(key, new[] { owner });
                lastEdit = EditorApplication.timeSinceStartup;
                action();
                EditorSceneManager.MarkSceneDirty(sun.gameObject.scene);
                Sync();
            }
            var go = sun.gameObject;
            EditorGUI.BeginChangeCheck();
            bool active = EditorGUILayout.Toggle("Active", go.activeSelf);
            if (EditorGUI.EndChangeCheck()) Change("Light Active", go, () => go.SetActive(active));
            EditorGUI.BeginChangeCheck();
            Color color = EditorGUILayout.ColorField("Light Color", sun.color);
            if (EditorGUI.EndChangeCheck()) Change("Light Color", sun, () => sun.color = color);
            EditorGUI.BeginChangeCheck();
            float intensity = EditorGUILayout.Slider("Light Intensity", sun.intensity, 0, 8);
            if (EditorGUI.EndChangeCheck()) Change("Light Intensity", sun, () => sun.intensity = intensity);
            EditorGUI.BeginChangeCheck();
            var angles = EditorGUILayout.Vector3Field("Rotation", sun.transform.eulerAngles);
            if (EditorGUI.EndChangeCheck()) Change("Light Rotation", sun.transform, () => sun.transform.eulerAngles = angles);
        }
    }
}
