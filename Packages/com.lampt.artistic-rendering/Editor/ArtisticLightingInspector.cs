using UnityEditor;
using UnityEngine;

public sealed class ArtisticLightingInspector : ShaderGUI
{
    bool direct = true;
    bool form = true;
    bool cast = true;
    bool original;
    readonly lilToon.lilToonInspector toon = new lilToon.lilToonInspector();

    public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
    {
        void Draw(string property)
        {
            var item = FindProperty(property, properties);
            editor.ShaderProperty(item, item.displayName);
        }

        void Layer(string prefix, string title, ref bool expanded)
        {
            expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, title);
            if (expanded)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    Draw(prefix + "Enabled");
                    Draw(prefix + "Color");
                    Draw(prefix + "Intensity");
                    if (prefix == "_Form" || prefix == "_Cast")
                    {
                        Draw(prefix + "Threshold");
                        Draw(prefix + "Softness");
                    }
                    Draw(prefix + "Influence");
                    Draw(prefix + "Opacity");
                    Draw(prefix + "Blend");
                }
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        EditorGUILayout.LabelField("Artistic Lighting", EditorStyles.boldLabel);
        var sun = RenderSettings.sun;
        if (sun && !sun.gameObject.activeSelf && sun.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
        {
            EditorGUILayout.HelpBox("The scene directional light is inactive. Enable it to preview the masks.", MessageType.Info);
            if (GUILayout.Button("Enable Directional Light"))
            {
                Undo.RecordObject(sun.gameObject, "Enable Directional Light");
                sun.gameObject.SetActive(true);
                SceneView.RepaintAll();
            }
        }
        Draw("_ArtView");
        Layer("_Direct", "Direct Light", ref direct);
        Layer("_Form", "Form Shadow", ref form);
        Draw("_ASEEnabled");
        Layer("_Cast", "Cast Shadow", ref cast);
        original = EditorGUILayout.Foldout(original, "lilToon", true);
        if (original) toon.OnGUI(editor, properties);
    }
}
