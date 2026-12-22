using System.Text;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Raycasts from the camera to find what the player looks at, shows the prompt and
    /// handles [E] / left click / F. [RECHERCHE GO] raycast + GetComponentInParent, [INPUT]
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera cam;
        public float range = 2.6f;

        public bool HasHit { get; private set; }
        public RaycastHit Hit { get; private set; }

        Grabber grabber;
        IHoldInteractable activeHold;
        readonly StringBuilder sb = new StringBuilder();

        void Awake()
        {
            grabber = GetComponent<Grabber>();
            if (!cam) cam = GetComponentInChildren<Camera>();
        }

        void Update()
        {
            var hud = HudController.Instance;
            if (UIState.Blocked) { hud?.SetPrompt(null); EndHold(); return; }

            if (hud && hud.IsDialogueOpen)
            {
                hud.SetPrompt(null);
                EndHold();
                if (GameInput.Interact.WasPressedThisFrame()) hud.AdvanceDialogue();
                return;
            }

            HasHit = Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Hit = hit;

            IInteractable inter = null;
            IHoldInteractable hold = null;
            Grabbable grab = null;
            if (HasHit)
            {
                inter = hit.collider.GetComponentInParent<IInteractable>();
                hold = hit.collider.GetComponentInParent<IHoldInteractable>();
                grab = hit.collider.GetComponentInParent<Grabbable>();
                // Parts locked in their socket can't be taken: don't offer it
                if (grab && grab.TryGetComponent<PCPart>(out var gp) && gp.CurrentSocket && !gp.CurrentSocket.allowRemoval) grab = null;
            }

            // ---- prompt
            sb.Clear();
            if (grabber && grabber.Held)
                sb.Append("[Clic G] Lâcher ").Append(grabber.Held.Label).Append("   [F] Lancer   [R / Molette] Tourner");
            else if (grab && grab.canGrab)
                sb.Append("[Clic G] Prendre : ").Append(grab.Label);
            if (inter != null && inter.CanInteract && !string.IsNullOrEmpty(inter.Prompt))
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("[E] ").Append(inter.Prompt);
            }
            if (hold != null && hold.CanHold)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("[Maintenir E] ").Append(hold.HoldPrompt);
            }
            hud?.SetPrompt(sb.Length > 0 ? sb.ToString() : null);

            // ---- input
            if (grabber)
            {
                if (GameInput.Grab.WasPressedThisFrame())
                {
                    if (grabber.Held) grabber.Drop();
                    else if (grab) grabber.TryGrab(grab);
                }
                if (GameInput.Throw.WasPressedThisFrame() && grabber.Held) grabber.Drop(true);
            }

            if (GameInput.Interact.WasPressedThisFrame() && inter != null && inter.CanInteract)
                inter.Interact(this);

            if (hold != null && hold.CanHold && GameInput.Interact.IsPressed())
            {
                if (activeHold != null && activeHold != hold) EndHold();
                activeHold = hold;
                hold.HoldTick(Time.deltaTime);
            }
            else EndHold();
        }

        void EndHold()
        {
            if (activeHold == null) return;
            activeHold.HoldEnd();
            activeHold = null;
        }
    }
}
