using System.Collections.Generic;
using System.Linq;
using PCTrainer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>One-click world space HUD for 01_Atelier_VR. Safe to run several times.</summary>
public static class SetupHudVR
{
    const string SceneName = "01_Atelier_VR";
    const string SourcePath = "Assets/PCTrainer/Core/Resources/PCT_PanelSettings.asset";
    const string TargetPath = "Assets/PCTrainer_VR/PCT_PanelSettings_VR.asset";
    const int PanelWidth = 1200, PanelHeight = 750;
    const float WidthMetres = 1.4f;

    static readonly List<string> done = new List<string>();
    static int warnings, errors;

    [MenuItem("PC Trainer/Setup HUD VR")]
    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Refuse("Arrêtez le mode Play avant de lancer le setup.");
            return;
        }
        if (scene.name != SceneName)
        {
            Refuse($"La scène active est \"{scene.name}\". Ouvrez \"{SceneName}\" puis relancez.");
            return;
        }

        done.Clear();
        warnings = errors = 0;

        var huds = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<HudController>(true)).ToList();
        if (huds.Count != 1) Error($"{huds.Count} HudController dans la scène (1 attendu).");
        else
        {
            var settings = EnsurePanelSettings();
            if (settings) SetupHud(huds[0], settings);
        }

        AssetDatabase.SaveAssets();
        if (errors == 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            done.Add("Scène marquée modifiée : enregistrez-la avec Ctrl+S.");
        }

        string report = $"[HUD VR Setup] Terminé : {errors} erreur(s), {warnings} avertissement(s).\n - " + string.Join("\n - ", done);
        if (errors > 0) Debug.LogError(report);
        else if (warnings > 0) Debug.LogWarning(report);
        else Debug.Log(report);
    }

    /// <summary>Copy of the PC panel settings, switched to world space. The original is only read.</summary>
    static PanelSettings EnsurePanelSettings()
    {
        var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(TargetPath);
        if (!settings)
        {
            if (!AssetDatabase.CopyAsset(SourcePath, TargetPath))
            {
                Error($"Copie impossible : {SourcePath} -> {TargetPath}");
                return null;
            }
            settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(TargetPath);
            done.Add("Asset créé : " + TargetPath);
        }
        else done.Add("Asset déjà présent : " + TargetPath);

        var so = new SerializedObject(settings);
        Set(so, "m_RenderMode", p => p.intValue = (int)PanelRenderMode.WorldSpace);
        // 1 = Keep: the engine does not create a BoxCollider that would block XR rays.
        Set(so, "m_ColliderUpdateMode", p => p.intValue = 1);
        Set(so, "m_PixelsPerUnit", p => p.floatValue = XRHudVR.PixelsPerUnit);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(settings);
        done.Add($"Panel : World Space, aucun Collider automatique, {XRHudVR.PixelsPerUnit} px par unité.");
        return settings;
    }

    static void SetupHud(HudController hud, PanelSettings settings)
    {
        var go = hud.gameObject;
        var document = go.GetComponent<UIDocument>();
        if (!document) { Error($"{go.name} : UIDocument introuvable."); return; }

        var so = new SerializedObject(document);
        Set(so, "m_PanelSettings", p => p.objectReferenceValue = settings);
        Set(so, "m_WorldSpaceSizeMode", p => p.intValue = 1);   // Fixed
        Set(so, "m_WorldSpaceWidth", p => p.floatValue = PanelWidth);
        Set(so, "m_WorldSpaceHeight", p => p.floatValue = PanelHeight);
        Set(so, "m_Pivot", p => p.intValue = 0);                // Center
        Set(so, "m_PivotReferenceSize", p => p.intValue = 1);   // Layout
        so.ApplyModifiedProperties();

        // Preview in the Scene view only: XRHudVR places the panel at runtime.
        Undo.RecordObject(go.transform, "HUD VR Setup");
        go.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, -1.3f), Quaternion.identity);
        go.transform.localScale = Vector3.one * (WidthMetres * XRHudVR.PixelsPerUnit / PanelWidth);

        if (!go.GetComponent<XRHudVR>())
        {
            Undo.AddComponent<XRHudVR>(go);
            done.Add($"XRHudVR ajouté sur '{go.name}'.");
        }
        else done.Add($"XRHudVR déjà présent sur '{go.name}' (réglages Inspector conservés).");

        done.Add($"UIDocument : {PanelWidth}x{PanelHeight} px, largeur visée {WidthMetres} m.");
        if (go.GetComponentsInChildren<Collider>(true).Length > 0)
            Warn($"'{go.name}' contient un Collider : il peut bloquer les rayons XR.");
    }

    static void Set(SerializedObject so, string name, System.Action<SerializedProperty> write)
    {
        var property = so.FindProperty(name);
        if (property == null) Error($"{so.targetObject.name} : propriété '{name}' introuvable.");
        else write(property);
    }

    static void Refuse(string message)
    {
        Debug.LogError("[HUD VR Setup] " + message);
        EditorUtility.DisplayDialog("Setup HUD VR", message, "OK");
    }

    static void Warn(string message)
    {
        warnings++;
        done.Add("ATTENTION : " + message);
    }

    static void Error(string message)
    {
        errors++;
        done.Add("ERREUR : " + message);
    }
}
