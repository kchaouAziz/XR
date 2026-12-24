using PCTrainer;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// XR grab for a PC part. Replaces the desktop Grabber: keeps Grabbable.IsHeld up to date
/// (no damage while carried) and takes the part out of its Socket before XRI reads the Rigidbody.
/// </summary>
[RequireComponent(typeof(PCPart), typeof(Grabbable))]
public class XRPartBridge : XRGrabInteractable
{
    PCPart part;
    Grabbable grabbable;

    protected override void Reset()
    {
        base.Reset();
        ApplySettings();
    }

    protected override void Awake()
    {
        base.Awake();
        part = GetComponent<PCPart>();
        grabbable = GetComponent<Grabbable>();
        ApplySettings();
        GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;
    }

    // Applied again at runtime: change the values here, not in the Inspector.
    void ApplySettings()
    {
        movementType = MovementType.VelocityTracking;
        throwOnDetach = true;
        throwVelocityScale = 1f;
        useDynamicAttach = true;
        selectMode = InteractableSelectMode.Single;
        retainTransformParent = false;
        forceGravityOnDetach = true;
    }

    public override bool IsSelectableBy(IXRSelectInteractor interactor)
    {
        // Socket interactors only preview: Socket.cs does the insertion.
        if (interactor is XRSocketInteractor) return false;
        if (!base.IsSelectableBy(interactor) || !grabbable.canGrab) return false;
        // Parts locked by the director cannot be removed.
        return !(part.CurrentSocket && !part.CurrentSocket.allowRemoval);
    }

    protected override void Grab()
    {
        // Must happen first: a socketed part is kinematic and XRI would restore that state on drop.
        if (part.CurrentSocket) part.CurrentSocket.Release();
        base.Grab();
        grabbable.NotifyGrabbed();
        Sfx.Click();
    }

    protected override void Drop()
    {
        base.Drop();
        grabbable.NotifyReleased();
    }
}
