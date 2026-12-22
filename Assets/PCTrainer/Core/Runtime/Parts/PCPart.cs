using System;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// A physical PC component. [PHYSIQUE] Rigidbody, [COLLISIONS] impact detection.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PCPart : MonoBehaviour
    {
        public PartType type;
        [Tooltip("Faulty parts are detected by the multimeter and must be replaced.")]
        public bool isFaulty;
        [Tooltip("Fragile parts get damaged when they hit something too hard.")]
        public bool fragile = true;
        public float breakSpeed = 5f;

        public bool IsDamaged { get; private set; }
        public Socket CurrentSocket { get; internal set; }
        [NonSerialized] public float socketCooldownUntil;

        public Rigidbody Body { get; private set; }
        public string DisplayName => PartSpecs.DisplayName(type);

        /// <summary>Raised when any part gets damaged (the directors listen to it).</summary>
        public static event Action<PCPart> AnyDamaged;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            var g = GetComponent<Grabbable>();
            if (g && string.IsNullOrEmpty(g.displayName)) g.displayName = DisplayName;
        }

        // [COLLISIONS] A hard impact damages the part.
        void OnCollisionEnter(Collision c)
        {
            if (!fragile || IsDamaged || CurrentSocket != null) return;
            // No damage while the player is carrying this part, or when a carried object hits it
            if (TryGetComponent<Grabbable>(out var self) && self.IsHeld) return;
            if (c.rigidbody && c.rigidbody.TryGetComponent<Grabbable>(out var other) && other.IsHeld) return;
            if (c.relativeVelocity.magnitude >= breakSpeed) MarkDamaged();
        }

        public void MarkDamaged()
        {
            if (IsDamaged) return;
            IsDamaged = true;
            TintRenderers(new Color(0.45f, 0.12f, 0.10f));
            HudController.Instance?.Toast($"{DisplayName} endommagé(e) par le choc !", ToastKind.Error);
            Sfx.Bad();
            AnyDamaged?.Invoke(this);
        }

        public void TintRenderers(Color c)
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var m = r.material; // instance
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(m.GetColor("_BaseColor"), c, 0.65f));
                else if (m.HasProperty("_Color")) m.SetColor("_Color", Color.Lerp(m.GetColor("_Color"), c, 0.65f));
            }
        }
    }
}
