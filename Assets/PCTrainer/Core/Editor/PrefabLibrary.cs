using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PCTrainer.Building
{
    /// <summary>
    /// List of 3D models used by the scene builders. Drag your imported models (FBX / prefabs) into the slots,
    /// then rebuild the scenes: each model is automatically scaled to the right size. Empty slot = primitive shapes.
    /// Asset: Assets/PCTrainer/PrefabLibrary.asset
    /// </summary>
    [CreateAssetMenu(menuName = "PC Trainer/Prefab Library")]
    public class PrefabLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string key;
            public GameObject prefab;
            [Tooltip("Rotation applied to the model before fitting (e.g. -90 on X for some FBX).")]
            public Vector3 rotationOffset;
            [Min(0.01f)] public float scaleMultiplier = 1f;
            [TextArea(1, 3)] public string note;
        }

        public const string AssetPath = "Assets/PCTrainer/PrefabLibrary.asset";

        public List<Entry> entries = new List<Entry>();

        static PrefabLibrary instance;

        public static PrefabLibrary Instance
        {
            get
            {
                if (instance) return instance;
                instance = AssetDatabase.LoadAssetAtPath<PrefabLibrary>(AssetPath);
                if (!instance)
                {
                    instance = CreateInstance<PrefabLibrary>();
                    AssetDatabase.CreateAsset(instance, AssetPath);
                    AssetDatabase.SaveAssets();
                }
                return instance;
            }
        }

        /// <summary>Returns the entry for this key, creating an empty slot if needed.</summary>
        public Entry Ensure(string key, string note = null)
        {
            foreach (var e in entries)
                if (e.key == key)
                {
                    if (string.IsNullOrEmpty(e.note) && !string.IsNullOrEmpty(note)) { e.note = note; EditorUtility.SetDirty(this); }
                    return e;
                }
            var entry = new Entry { key = key, note = note };
            entries.Add(entry);
            entries.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
            EditorUtility.SetDirty(this);
            return entry;
        }

        [MenuItem("PC Trainer/Ouvrir la bibliothèque de modèles 3D", priority = 20)]
        static void Select()
        {
            Selection.activeObject = Instance;
            EditorGUIUtility.PingObject(Instance);
        }
    }
}
