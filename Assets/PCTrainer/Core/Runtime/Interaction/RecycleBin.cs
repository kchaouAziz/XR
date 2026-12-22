using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Trigger that destroys what falls into it (parts, crates, dust).
    /// [COLLISIONS] OnTriggerEnter, [INSTANTIATE / DESTROY] Destroy, [TRANSFORMATIONS] shrink animation.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RecycleBin : MonoBehaviour
    {
        public string binName = "Bac de recyclage";
        public bool acceptParts = true;
        public bool acceptCrates = true;
        public bool acceptDust = true;

        public event Action<GameObject> Recycled;

        readonly HashSet<GameObject> processing = new HashSet<GameObject>();

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null || rb.isKinematic) return;
            var go = rb.gameObject;
            if (processing.Contains(go)) return;
            var g = go.GetComponent<Grabbable>();
            if (g && g.IsHeld) return;

            bool ok = (acceptParts && go.GetComponent<PCPart>()) ||
                      (acceptCrates && go.CompareTag("Crate")) ||
                      (acceptDust && go.CompareTag("Dust"));
            if (!ok) return;

            processing.Add(go);
            Recycled?.Invoke(go);
            StartCoroutine(ShrinkAndDestroy(go));
        }

        IEnumerator ShrinkAndDestroy(GameObject go)
        {
            Vector3 s = go.transform.localScale;
            for (float t = 0; t < 1f && go; t += Time.deltaTime / 0.35f)
            {
                go.transform.localScale = Vector3.Lerp(s, Vector3.zero, t);
                yield return null;
            }
            processing.Remove(go);
            if (go) Destroy(go);
        }
    }
}
