using PCTrainer;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Advances the blocking dialogue with the A button of the right controller.
/// XR Interaction Simulator: press ] to manipulate the right controller, then 1 (Primary Button).
/// </summary>
public class XRDialogueInput : MonoBehaviour
{
    InputAction advance;

    void Awake() => advance = new InputAction("XRAdvanceDialogue", InputActionType.Button, "<XRController>{RightHand}/primaryButton");

    void OnEnable() => advance.Enable();
    void OnDisable() => advance.Disable();
    void OnDestroy() => advance.Dispose();

    void Update()
    {
        var hud = HudController.Instance;
        if (UIState.Blocked || !hud || !hud.IsDialogueOpen) return;
        if (advance.WasPressedThisFrame()) hud.AdvanceDialogue();
    }
}
