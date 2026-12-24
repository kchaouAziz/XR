using PCTrainer;
using PCTrainer.Atelier;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Replaces "hold E": applies thermal paste while the right trigger is held near the CPU socket.
/// XR Interaction Simulator: press ] to manipulate the right controller, move it to the CPU, hold T.
/// </summary>
public class XRThermalPasteBridge : MonoBehaviour
{
    [Tooltip("ThermalPaste component, on the 'Socket_CPU_Socket CPU' object.")]
    public ThermalPaste paste;
    [Tooltip("XR Origin (XR Rig) > Camera Offset > Right Controller")]
    public Transform rightHand;
    public float maxDistance = 0.25f;

    InputAction trigger;
    bool applying;

    void Awake() => trigger = new InputAction("XRPasteTrigger", InputActionType.Value, "<XRController>{RightHand}/trigger");

    void OnEnable()
    {
        if (!paste || !rightHand) Debug.LogError("[VR] XRThermalPasteBridge : assignez 'Paste' et 'Right Hand'.", this);
        trigger.Enable();
    }

    void OnDisable()
    {
        Stop();
        trigger.Disable();
    }

    void OnDestroy() => trigger.Dispose();

    void Update()
    {
        bool hold = paste && rightHand && !UIState.Blocked
            && trigger.ReadValue<float>() > 0.5f
            && paste.CanHold
            && Vector3.Distance(rightHand.position, paste.transform.position) <= maxDistance;

        if (!hold) { Stop(); return; }
        applying = true;
        paste.HoldTick(Time.deltaTime);
    }

    void Stop()
    {
        if (!applying) return;
        applying = false;
        if (paste) paste.HoldEnd();
    }
}
