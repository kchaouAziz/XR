using System;
using System.Collections;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// A slot that accepts one type of part.
    /// [COLLISIONS] trigger detection, [TRANSFORMATIONS] snapping (lerp position / rotation), [PHYSIQUE] rejection impulse.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Socket : MonoBehaviour
    {
        public string label = "Emplacement";
        public PartType accepts;
        public bool active = true;
        public bool allowRemoval = true;
        [Tooltip("If true, the part's yaw must match the socket's yaw (CPU orientation).")]
        public bool requireOrientation;
        public float orientationTolerance = 35f;
        public float snapTime = 0.25f;
        [Tooltip("Optional glowing pad shown while the socket is active and empty.")]
        public Renderer ghost;

        public PCPart Current { get; private set; }
        public bool IsFilled => Current != null;

        public event Action<Socket, PCPart> Inserted;
        public event Action<Socket, PCPart> Removed;

        void Reset() { GetComponent<Collider>().isTrigger = true; }

        void Update()
        {
            if (Current == null && !ReferenceEquals(Current, null)) Current = null; // destroyed part
            if (ghost) ghost.enabled = active && Current == null;
        }

        void OnTriggerStay(Collider other)
        {
            if (!active || Current != null) return;
            var part = other.GetComponentInParent<PCPart>();
            if (part == null || part.CurrentSocket != null) return;
            var grab = part.GetComponent<Grabbable>();
            if (grab && grab.IsHeld) return;               // wait until the player lets go
            if (Time.time < part.socketCooldownUntil) return;
            TryAccept(part);
        }

        public bool TryAccept(PCPart part)
        {
            if (part.type != accepts) { Reject(part, $"{label} : ce n'est pas le bon composant ({part.DisplayName})."); return false; }
            if (part.IsDamaged) { Reject(part, $"{part.DisplayName} est endommagé(e) : utilisez une pièce neuve."); return false; }
            if (requireOrientation)
            {
                float diff = Mathf.Abs(Mathf.DeltaAngle(part.transform.eulerAngles.y, transform.eulerAngles.y));
                if (diff > orientationTolerance) { Reject(part, "Mauvaise orientation : alignez le triangle doré (touche R / molette)."); return false; }
            }
            Insert(part, false);
            return true;
        }

        void Reject(PCPart part, string reason)
        {
            part.socketCooldownUntil = Time.time + 1.2f;
            var rb = part.Body;
            if (rb && !rb.isKinematic)
            {
                Vector3 away = part.transform.position - transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.0001f) away = transform.forward;
                // [PHYSIQUE] push the wrong part back out
                rb.AddForce((away.normalized + Vector3.up * 1.5f).normalized * 2.2f, ForceMode.VelocityChange);
            }
            HudController.Instance?.Toast(reason, ToastKind.Warning);
            Sfx.Bad();
        }

        /// <summary>Places a part in the socket. instant = no animation (used when spawning).</summary>
        public void Insert(PCPart part, bool instant)
        {
            if (part.CurrentSocket) part.CurrentSocket.Release();
            Current = part;
            part.CurrentSocket = this;
            var rb = part.Body ? part.Body : part.GetComponent<Rigidbody>();
            if (rb)
            {
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.isKinematic = true;
            }
            part.transform.SetParent(transform, true);
            if (instant || !isActiveAndEnabled)
            {
                part.transform.localPosition = Vector3.zero;
                part.transform.localRotation = Quaternion.identity;
            }
            else
            {
                StartCoroutine(Snap(part.transform));
                Sfx.Click();
            }
            Inserted?.Invoke(this, part);
        }

        IEnumerator Snap(Transform t)
        {
            Vector3 p0 = t.localPosition;
            Quaternion r0 = t.localRotation;
            float k = 0f;
            while (k < 1f && t != null && t.parent == transform)
            {
                k += Time.deltaTime / snapTime;
                float e = Mathf.SmoothStep(0f, 1f, k);
                t.localPosition = Vector3.Lerp(p0, Vector3.zero, e);
                t.localRotation = Quaternion.Slerp(r0, Quaternion.identity, e);
                yield return null;
            }
        }

        /// <summary>Takes the part out of the socket (it becomes a free physics object again).</summary>
        public PCPart Release()
        {
            var part = Current;
            if (part == null) { Current = null; return null; }
            Current = null;
            part.CurrentSocket = null;
            part.transform.SetParent(null, true);
            var rb = part.Body ? part.Body : part.GetComponent<Rigidbody>();
            if (rb) rb.isKinematic = false;
            part.socketCooldownUntil = Time.time + 0.8f;
            Removed?.Invoke(this, part);
            return part;
        }

        /// <summary>Destroys the part currently in the socket. [INSTANTIATE / DESTROY]</summary>
        public void ClearAndDestroy()
        {
            var part = Current;
            if (part == null) return;
            Current = null;
            part.CurrentSocket = null;
            Removed?.Invoke(this, part);
            Destroy(part.gameObject);
        }
    }
}
