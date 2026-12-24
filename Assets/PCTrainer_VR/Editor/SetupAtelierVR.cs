using System.Collections.Generic;
using System.Linq;
using PCTrainer;
using PCTrainer.Atelier;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>One-click wiring of 01_Atelier_VR. Safe to run several times. Can be deleted once the scene is saved.</summary>
public static class SetupAtelierVR
{
    const string SceneName = "01_Atelier_VR";
    const string Samples = "Assets/Samples/XR Interaction Toolkit/3.6.1/";
    const string RigPath = Samples + "Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string SimulatorPath = Samples + "XR Interaction Simulator/XR Interaction Simulator.prefab";

    static readonly List<string> done = new List<string>();
    static int warnings, errors;
    static Scene scene;

    [MenuItem("PC Trainer/Setup 01_Atelier_VR")]
    static void Run()
    {
        scene = SceneManager.GetActiveScene();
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

        var origin = SetupRig();
        SetupManagerAndSimulator();
        SetupTeleportFloor();
        var input = SetupInput();
        SetupParts();
        SetupSockets();
        SetupInteractables();
        SetupPaste(input, origin);

        EditorSceneManager.MarkSceneDirty(scene);
        if (EditorSceneManager.SaveScene(scene)) done.Add("Scène sauvegardée : " + scene.path);
        else Error("La scène n'a pas pu être sauvegardée.");

        string report = $"[VR Setup] Terminé : {errors} erreur(s), {warnings} avertissement(s).\n - " + string.Join("\n - ", done);
        if (errors > 0) Debug.LogError(report);
        else if (warnings > 0) Debug.LogWarning(report);
        else Debug.Log(report);
    }

    static void Refuse(string message)
    {
        Debug.LogError("[VR Setup] " + message);
        EditorUtility.DisplayDialog("Setup 01_Atelier_VR", message, "OK");
    }

    // ------------------------------------------------------------------ rig
    static XROrigin SetupRig()
    {
        var player = All<FirstPersonController>().FirstOrDefault();
        if (player)
        {
            Undo.RecordObject(player.gameObject, "VR Setup");
            player.gameObject.SetActive(false);
            done.Add($"'{player.name}' (joueur PC) désactivé.");
        }
        else Warn("Joueur PC (FirstPersonController) introuvable.");

        var origin = All<XROrigin>().FirstOrDefault();
        if (!origin)
        {
            var go = Spawn(RigPath);
            if (!go) return null;
            origin = go.GetComponent<XROrigin>();
            if (!origin) { Error("Le prefab XR Origin n'a pas de composant XROrigin."); return null; }
            done.Add("XR Origin (XR Rig) ajouté.");
        }
        else done.Add("XR Origin déjà présent : réglages revérifiés.");

        var root = origin.gameObject;
        Undo.RecordObjects(new Object[] { root, root.transform, origin }, "VR Setup");
        root.SetActive(true);
        root.tag = "Player";
        root.transform.SetPositionAndRotation(new Vector3(0f, 0f, -2.8f), Quaternion.identity);
        root.transform.localScale = Vector3.one;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        Record(root, root.transform, origin);
        done.Add("XR Origin : position (0, 0, -2.8), tag Player, Tracking Origin = Floor.");

        var offset = origin.CameraFloorOffsetObject;
        if (offset)
        {
            Undo.RecordObject(offset.transform, "VR Setup");
            offset.transform.localPosition = Vector3.zero;
            Record(offset.transform);
            done.Add("Camera Offset : localPosition (0, 0, 0).");
        }
        else Error("Camera Offset non assigné sur XROrigin.");

        var cam = origin.Camera;
        if (cam)
        {
            if (!cam.CompareTag("MainCamera"))
            {
                Undo.RecordObject(cam.gameObject, "VR Setup");
                cam.gameObject.tag = "MainCamera";
                Record(cam.gameObject);
            }
            done.Add($"'{cam.name}' : tag MainCamera.");
        }
        else Error("Caméra non assignée sur XROrigin.");
        return origin;
    }

    static void SetupManagerAndSimulator()
    {
        var managers = All<XRInteractionManager>();
        if (managers.Count == 0)
        {
            var go = NewRoot("XR Interaction Manager");
            Undo.AddComponent<XRInteractionManager>(go);
            done.Add("XR Interaction Manager créé.");
        }
        else if (managers.Count == 1) done.Add("XR Interaction Manager déjà présent.");
        else Warn($"{managers.Count} XR Interaction Manager dans la scène : gardez-en un seul.");

        if (All<XRInteractionSimulator>().Count > 0) done.Add("XR Interaction Simulator déjà présent.");
        else if (Spawn(SimulatorPath))
            done.Add("XR Interaction Simulator ajouté (désactivez-le pour jouer avec un vrai casque).");
    }

    static void SetupTeleportFloor()
    {
        var floor = Find("Environment", "Atelier/Floor");
        if (!floor) return;
        if (!floor.GetComponentInChildren<Collider>()) { Error("Floor n'a aucun Collider : pas de TeleportationArea."); return; }

        var area = floor.GetComponent<TeleportationArea>();
        if (!area) area = Undo.AddComponent<TeleportationArea>(floor.gameObject);

        int layer = InteractionLayerMask.NameToLayer("Teleport");
        if (layer < 0)
        {
            Error("Couche d'interaction 'Teleport' absente (InteractionLayerSettings) : masque du sol non modifié.");
            return;
        }
        Undo.RecordObject(area, "VR Setup");
        area.interactionLayers = 1 << layer;
        EditorUtility.SetDirty(area);
        done.Add("Floor : TeleportationArea, Interaction Layer = Teleport.");
    }

    static GameObject SetupInput()
    {
        var go = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "VR_Input");
        if (!go) go = NewRoot("VR_Input");
        Ensure<XRDialogueInput>(go);
        done.Add("VR_Input : XRDialogueInput.");
        return go;
    }

    // ------------------------------------------------------------------ parts & sockets
    static void SetupParts()
    {
        var holder = Find("Gameplay", "PartTemplates (inactifs)");
        if (!holder) return;
        var parts = Children<PCPart>(holder);
        foreach (var p in parts)
        {
            Ensure<XRPartBridge>(p.gameObject);
            var rb = p.GetComponent<Rigidbody>();
            Undo.RecordObject(rb, "VR Setup");
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            EditorUtility.SetDirty(rb);
        }
        Count("XRPartBridge + Interpolate", parts.Count, 6);
    }

    static void SetupSockets()
    {
        var pcCase = Find("Gameplay", "PCCase");
        if (!pcCase) return;
        var sockets = Children<Socket>(pcCase);
        foreach (var s in sockets)
        {
            var box = s.GetComponent<BoxCollider>();
            if (!box) { Error($"{s.name} : pas de BoxCollider."); continue; }
            if (!box.isTrigger)
            {
                Undo.RecordObject(box, "VR Setup");
                box.isTrigger = true;
                EditorUtility.SetDirty(box);
            }
            Ensure<XRSocketBridge>(s.gameObject);
            var xr = s.GetComponent<XRSocketInteractor>();
            if (!xr) { Error($"{s.name} : XRSocketInteractor manquant."); continue; }
            Undo.RecordObject(xr, "VR Setup");
            xr.showInteractableHoverMeshes = true;
            EditorUtility.SetDirty(xr);
        }
        Count("XRSocketBridge + XRSocketInteractor", sockets.Count, 7);
    }

    // ------------------------------------------------------------------ boxes, button, paste
    static void SetupInteractables()
    {
        var gameplay = Find("Gameplay", null);
        if (!gameplay) return;

        var boxes = Children<PartBox>(gameplay);
        var cartons = boxes.Where(b => b.name.StartsWith("Carton_")).ToList();
        foreach (var b in cartons) Ensure<XRInteractableBridge>(b.gameObject);
        Count("XRInteractableBridge sur les cartons", cartons.Count, 7);

        var template = boxes.FirstOrDefault(b => b.name == "BoxTemplate (inactif)");
        if (template) Ensure<XRInteractableBridge>(template.gameObject);
        Count("XRInteractableBridge sur BoxTemplate", template ? 1 : 0, 1);

        var pcCase = Find("Gameplay", "PCCase");
        var buttons = pcCase ? Children<Button3D>(pcCase) : new List<Button3D>();
        foreach (var b in buttons) Ensure<XRInteractableBridge>(b.gameObject);
        Count("XRInteractableBridge sur le bouton d'alimentation", buttons.Count, 1);
    }

    static void SetupPaste(GameObject input, XROrigin origin)
    {
        var paste = All<ThermalPaste>().FirstOrDefault();
        var hand = origin ? origin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Right Controller") : null;
        if (!paste) Error("ThermalPaste introuvable (Socket_CPU_Socket CPU).");
        if (!hand) Error("'Right Controller' introuvable sous XR Origin.");

        var bridge = Ensure<XRThermalPasteBridge>(input);
        var so = new SerializedObject(bridge);
        if (paste) so.FindProperty("paste").objectReferenceValue = paste;
        if (hand) so.FindProperty("rightHand").objectReferenceValue = hand;
        so.ApplyModifiedProperties();
        if (paste && hand) done.Add($"XRThermalPasteBridge : Paste = '{paste.name}', Right Hand = '{hand.name}'.");
    }

    // ------------------------------------------------------------------ helpers
    /// <summary>Components of the active scene, inactive objects included.</summary>
    static List<T> All<T>() where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToList();

    static List<T> Children<T>(Transform parent) where T : Component =>
        parent.Cast<Transform>().Select(c => c.GetComponent<T>()).Where(c => c != null).ToList();

    static Transform Find(string rootName, string path)
    {
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == rootName);
        var t = root ? (path == null ? root.transform : root.transform.Find(path)) : null;
        if (!t) Error($"Objet introuvable : {rootName}{(path == null ? "" : "/" + path)}");
        return t;
    }

    static T Ensure<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c ? c : Undo.AddComponent<T>(go);
    }

    static GameObject NewRoot(string name)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        Undo.RegisterCreatedObjectUndo(go, "VR Setup");
        return go;
    }

    static GameObject Spawn(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) { Error("Prefab introuvable : " + path); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        Undo.RegisterCreatedObjectUndo(go, "VR Setup");
        return go;
    }

    static void Record(params Object[] targets)
    {
        foreach (var t in targets) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    }

    static void Count(string what, int found, int expected)
    {
        if (found == expected) done.Add($"{what} : {found}/{expected}.");
        else Error($"{what} : {found}/{expected} objet(s) trouvé(s).");
    }

    static void Warn(string message)
    {
        warnings++;
        done.Add("ATTENTION : " + message);
        Debug.LogWarning("[VR Setup] " + message);
    }

    static void Error(string message)
    {
        errors++;
        done.Add("ERREUR : " + message);
        Debug.LogError("[VR Setup] " + message);
    }
}
