using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Artistic.L2
{
    [Serializable]
    internal sealed class LightingPalette
    {
        public List<Color> colors = new List<Color>();

        internal static string Key(string property) =>
            "ArtisticLighting." + Application.dataPath + ".Recent." + property;

        internal static LightingPalette Read(string property) =>
            JsonUtility.FromJson<LightingPalette>(EditorPrefs.GetString(Key(property), "{}"))
            ?? new LightingPalette();

        internal void Remember(string property, Color previous)
        {
            colors.RemoveAll(c => c.Equals(previous));
            colors.Insert(0, previous);
            if (colors.Count > 4) colors.RemoveRange(4, colors.Count - 4);
            EditorPrefs.SetString(Key(property), JsonUtility.ToJson(this));
        }
    }

    // The initial snapshot covers the whole gesture, including picker commands
    // sent after the window has lost keyboard focus.
    internal sealed class LightingGesture
    {
        string key;
        Material[] colorTargets;
        Color[] before;
        LightingPalette palette;

        internal bool Active => key != null;
        internal bool Picking => colorTargets != null || key == "Light Color";

        internal void Begin(string property, Object[] targets, LightingPalette history = null)
        {
            if (key == property) return;
            Finish();
            key = property;
            if (history != null)
            {
                palette = history;
                colorTargets = targets.Cast<Material>().ToArray();
                before = colorTargets.Select(m => m.GetColor(property)).ToArray();
            }
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(targets, "Artistic Lighting / " + property.TrimStart('_'));
        }

        internal void Finish(bool remember = true)
        {
            if (!Active) return;
            if (remember && colorTargets != null)
            {
                for (int i = 0; i < colorTargets.Length; i++)
                {
                    if (!colorTargets[i] || colorTargets[i].GetColor(key).Equals(before[i])) continue;
                    palette.Remember(key, before[i]);
                    break;
                }
            }
            key = null;
            before = null;
            colorTargets = null;
            palette = null;
            if (remember) Undo.IncrementCurrentGroup();
        }
    }

    [Serializable]
    internal sealed class LightingPreset
    {
        [Serializable]
        internal struct Value
        {
            public string property;
            public Color data;
        }

        public List<Value> values = new List<Value>();

        internal static LightingPreset Capture(Material[] materials, IEnumerable<string> properties)
        {
            var preset = new LightingPreset();
            foreach (string property in properties)
            {
                Color Read(Material m) => property.EndsWith("Color", StringComparison.Ordinal)
                    ? m.GetColor(property) : new Color(m.GetFloat(property), 0, 0, 0);
                var value = Read(materials[0]);
                if (materials.All(m => Read(m).Equals(value)))
                    preset.values.Add(new Value { property = property, data = value });
            }
            return preset;
        }
    }
}
