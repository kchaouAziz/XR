using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCTrainer
{
    /// <summary>
    /// [INPUT] Access point for the new Input System.
    /// Loads Resources/PCTrainerControls.inputactions (map "Player"). If the asset is missing,
    /// the same bindings are created in code so the game still runs.
    /// </summary>
    public static class GameInput
    {
        static InputActionAsset asset;
        static InputActionMap map;
        static readonly Dictionary<string, InputAction> actions = new Dictionary<string, InputAction>();

        public static InputAction Move => Get("Move");
        public static InputAction Look => Get("Look");
        public static InputAction Interact => Get("Interact");
        public static InputAction Grab => Get("Grab");
        public static InputAction Use => Get("Use");
        public static InputAction Throw => Get("Throw");
        public static InputAction Rotate => Get("Rotate");
        public static InputAction RotateKey => Get("RotateKey");
        public static InputAction Sprint => Get("Sprint");
        public static InputAction Jump => Get("Jump");
        public static InputAction Pause => Get("Pause");
        public static InputAction Tool1 => Get("Tool1");
        public static InputAction Tool2 => Get("Tool2");
        public static InputAction Tool3 => Get("Tool3");
        public static InputAction Dashboard => Get("Dashboard");

        static InputAction Get(string name)
        {
            Ensure();
            if (!actions.TryGetValue(name, out var a))
            {
                a = map.FindAction(name, true);
                actions[name] = a;
            }
            return a;
        }

        static void Ensure()
        {
            if (map != null && asset != null) return;
            actions.Clear();
            asset = Resources.Load<InputActionAsset>("PCTrainerControls");
            if (asset == null)
            {
                Debug.LogWarning("[PC Trainer] Resources/PCTrainerControls.inputactions introuvable : création des actions par code.");
                asset = BuildFallback();
            }
            map = asset.FindActionMap("Player", true);
            map.Enable();
        }

        static InputActionAsset BuildFallback()
        {
            var a = ScriptableObject.CreateInstance<InputActionAsset>();
            var m = a.AddActionMap("Player");
            m.AddAction("Move", InputActionType.Value).AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            m.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            m.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            m.AddAction("Grab", InputActionType.Button, "<Mouse>/leftButton");
            m.AddAction("Use", InputActionType.Button, "<Mouse>/rightButton");
            m.AddAction("Throw", InputActionType.Button, "<Keyboard>/f");
            m.AddAction("Rotate", InputActionType.Value, "<Mouse>/scroll/y");
            m.AddAction("RotateKey", InputActionType.Button, "<Keyboard>/r");
            m.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            m.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            m.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            m.AddAction("Tool1", InputActionType.Button, "<Keyboard>/1");
            m.AddAction("Tool2", InputActionType.Button, "<Keyboard>/2");
            m.AddAction("Tool3", InputActionType.Button, "<Keyboard>/3");
            m.AddAction("Dashboard", InputActionType.Button, "<Keyboard>/tab");
            return a;
        }
    }
}
