using PCTrainer;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Calls the existing [E] action (PartBox, Button3D) when an XR hand selects the object.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class XRInteractableBridge : MonoBehaviour
{
    XRSimpleInteractable simple;
    IInteractable target;

    void Awake()
    {
        simple = GetComponent<XRSimpleInteractable>();
        target = GetComponent<IInteractable>();
        if (target == null) Debug.LogError("[VR] Aucun IInteractable (PartBox / Button3D) sur " + name, this);
    }

    void OnEnable() => simple.selectEntered.AddListener(OnSelect);
    void OnDisable() => simple.selectEntered.RemoveListener(OnSelect);

    void OnSelect(SelectEnterEventArgs args)
    {
        // PartBox and Button3D do not use the PlayerInteractor argument.
        if (target != null && target.CanInteract) target.Interact(null);
    }
}
