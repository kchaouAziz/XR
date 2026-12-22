using System.Collections.Generic;
using System;
using PCTrainer;
using UnityEngine;

namespace PCTrainer.Atelier
{
    /// <summary>
    /// Thermal paste applied on the CPU by holding [E]. Too little or too much = bad cooling.
    /// [INPUT] hold action, [INSTANTIATE / DESTROY] paste blobs, [TRANSFORMATIONS] blob scale, [UI] gauge.
    /// Put on the CPU socket: looking at the installed CPU finds this component in its parents.
    /// </summary>
    public class ThermalPaste : MonoBehaviour, IHoldInteractable
    {
        public Socket cpuSocket;
        public Material pasteMaterial;
        [Tooltip("Amount added per second while holding E (1 = 100 %).")]
        public float rate = 0.35f;
        public const float Max = 1.3f;

        public float Amount { get; private set; }
        public bool Enabled { get; private set; }
        public bool Locked { get; private set; }
        public event Action<float> Changed;

        readonly List<GameObject> blobs = new List<GameObject>();
        GameObject mainBlob;
        float spawnTimer;

        public string HoldPrompt => "Appliquer la pâte thermique";
        public bool CanHold => Enabled && !Locked && cpuSocket && cpuSocket.IsFilled && Amount < Max;

        /// <summary>0 = useless, 1 = perfect (ideal between 45 % and 70 %).</summary>
        public float Quality
        {
            get
            {
                if (Amount < 0.1f) return 0f;
                if (Amount <= 0.45f) return Mathf.Lerp(0.2f, 1f, (Amount - 0.1f) / 0.35f);
                if (Amount <= 0.7f) return 1f;
                return Mathf.Clamp01(1f - (Amount - 0.7f) / 0.6f);
            }
        }

        public void Enable() { Enabled = true; ShowBar(); }
        public void Lock() => Locked = true;

        public void HoldTick(float dt)
        {
            Amount = Mathf.Min(Max, Amount + rate * dt);
            var cpu = cpuSocket.Current.transform;
            float top = PartSpecs.Size(PartType.CPU).y / 2f;
            if (!mainBlob) mainBlob = CreateBlob(cpu, Vector3.up * top);

            float d = Mathf.Lerp(0.008f, 0.05f, Mathf.Clamp01(Amount));
            float h = 0.003f + Amount * 0.004f;
            mainBlob.transform.localScale = new Vector3(d, h, d);
            mainBlob.transform.localPosition = Vector3.up * (top + h * 0.4f);

            // Too much paste overflows on the sides
            spawnTimer -= dt;
            if (Amount > 0.75f && spawnTimer <= 0f)
            {
                spawnTimer = 0.15f;
                Vector2 r = UnityEngine.Random.insideUnitCircle.normalized * d * 0.55f;
                var extra = CreateBlob(cpu, new Vector3(r.x, top, r.y));
                extra.transform.localScale = new Vector3(0.012f, 0.004f, 0.012f);
            }
            ShowBar();
            Changed?.Invoke(Amount);
        }

        public void HoldEnd() { }

        GameObject CreateBlob(Transform parent, Vector3 localPos)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "PasteBlob";
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.localPosition = localPos;
            b.transform.localScale = Vector3.one * 0.008f;
            if (pasteMaterial) b.GetComponent<Renderer>().sharedMaterial = pasteMaterial;
            blobs.Add(b);
            return b;
        }

        public void ResetPaste()
        {
            foreach (var b in blobs) if (b) Destroy(b);
            blobs.Clear();
            mainBlob = null;
            Amount = 0f;
            Locked = false;
            Enabled = true;
            ShowBar();
            Changed?.Invoke(Amount);
        }

        void ShowBar()
        {
            var hud = HudController.Instance;
            if (!hud) return;
            string label = $"Pâte thermique : {Mathf.RoundToInt(Amount * 100f)} %";
            if (UpgradeCatalog.Has(UpgradeCatalog.PasteGuide)) label += "   (idéal : 45 – 70 %)";
            Color c = Amount < 0.1f ? new Color(0.6f, 0.6f, 0.65f)
                    : Quality > 0.85f ? new Color(0.25f, 0.8f, 0.45f)
                    : Amount > 0.7f ? new Color(0.95f, 0.35f, 0.25f)
                    : new Color(1f, 0.75f, 0.25f);
            hud.SetBar("paste", label, Amount / Max, c);
        }
    }
}
