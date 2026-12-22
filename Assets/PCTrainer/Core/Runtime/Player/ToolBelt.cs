using System.Linq;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>Base class for hand tools (scanner, multimeter, blower...). Used with the right mouse button.</summary>
    public abstract class ToolBase : MonoBehaviour
    {
        public string toolName = "Outil";
        public string usageHint = "[Clic D] Utiliser";
        public float range = 3f;

        protected Camera Cam { get; private set; }

        protected virtual void Awake() => Cam = GetComponentInChildren<Camera>();

        public virtual void OnSelected() { }
        public virtual void OnDeselected() { }
        public virtual void UsePressed() { }
        public virtual void UseHeld(float dt) { }
        public virtual void UseReleased() { }

        protected bool Ray(out RaycastHit hit) =>
            Physics.Raycast(Cam.transform.position, Cam.transform.forward, out hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Selects a tool with keys 1-3 and forwards right-click to it. [INPUT] [UI]</summary>
    public class ToolBelt : MonoBehaviour
    {
        ToolBase[] tools;
        int index;
        bool holding;

        public ToolBase Active => tools != null && tools.Length > 0 ? tools[index] : null;

        void Awake() => tools = GetComponents<ToolBase>();

        void Start()
        {
            if (tools.Length > 0) tools[0].OnSelected();
            RefreshHud();
        }

        void Update()
        {
            if (tools == null || tools.Length == 0 || UIState.Blocked) return;

            if (GameInput.Tool1.WasPressedThisFrame()) Select(0);
            if (GameInput.Tool2.WasPressedThisFrame()) Select(1);
            if (GameInput.Tool3.WasPressedThisFrame()) Select(2);

            var tool = Active;
            if (GameInput.Use.WasPressedThisFrame()) { holding = true; tool.UsePressed(); }
            if (holding && GameInput.Use.IsPressed()) tool.UseHeld(Time.deltaTime);
            if (holding && GameInput.Use.WasReleasedThisFrame()) { holding = false; tool.UseReleased(); }
        }

        void Select(int i)
        {
            if (i >= tools.Length || i == index) return;
            if (holding) { holding = false; Active.UseReleased(); }
            Active.OnDeselected();
            index = i;
            Active.OnSelected();
            Sfx.Click();
            RefreshHud();
        }

        void RefreshHud()
        {
            if (tools.Length == 0) return;
            HudController.Instance?.SetToolbar(tools.Select(t => t.toolName).ToList(), index, Active.usageHint);
        }
    }
}
