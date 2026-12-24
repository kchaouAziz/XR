using PCTrainer;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Uses an XRSocketInteractor as a hover preview only: it shows compatible parts and never selects.
/// The insertion, rejection and scoring stay in Socket.cs / AtelierDirector.cs.
/// </summary>
[RequireComponent(typeof(Socket), typeof(XRSocketInteractor))]
public class XRSocketBridge : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    Socket socket;
    XRSocketInteractor xrSocket;

    public bool canProcess => isActiveAndEnabled;

    void Awake()
    {
        socket = GetComponent<Socket>();
        xrSocket = GetComponent<XRSocketInteractor>();
    }

    void OnEnable()
    {
        xrSocket.hoverFilters.Add(this);
        xrSocket.selectFilters.Add(this);
        Refresh();
    }

    void OnDisable()
    {
        xrSocket.hoverFilters.Remove(this);
        xrSocket.selectFilters.Remove(this);
        xrSocket.socketActive = false;
    }

    void Update() => Refresh();

    void Refresh() => xrSocket.socketActive = socket.active && !socket.IsFilled;

    // Hover filter: only undamaged parts of the right type are previewed.
    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) =>
        interactable.transform.TryGetComponent<PCPart>(out var part)
        && part.type == socket.accepts && !part.IsDamaged;

    // Select filter: never select, otherwise XRI and Socket.cs would both move the part.
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => false;
}
