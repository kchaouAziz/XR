using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Physics-based pick-up system. The held Rigidbody follows a point in front of the camera
    /// by setting its velocity every FixedUpdate. [PHYSIQUE] [TRANSFORMATIONS] [INPUT]
    /// </summary>
    public class Grabber : MonoBehaviour
    {
        public Camera cam;
        public float throwSpeed = 6f;
        public float maxFollowSpeed = 12f;
        public float rotateStep = 15f;
        public float rotateKeySpeed = 120f;

        public Grabbable Held { get; private set; }

        float yawOffset;
        float holdDist;
        Quaternion baseRot;
        bool prevGravity;
        RigidbodyInterpolation prevInterp;
        Collider[] heldColliders;
        Transform[] heldTransforms;
        int[] prevLayers;
        Collider playerCollider;

        void Awake()
        {
            playerCollider = GetComponent<Collider>();
            if (!cam) cam = GetComponentInChildren<Camera>();
        }

        Quaternion ViewYaw => Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);

        public bool TryGrab(Grabbable g)
        {
            if (Held != null || g == null || !g.canGrab) return false;

            var part = g.GetComponent<PCPart>();
            if (part && part.CurrentSocket)
            {
                if (!part.CurrentSocket.allowRemoval)
                {
                    HudController.Instance?.Toast("Ce composant est fixé : il ne peut plus être retiré.");
                    return false;
                }
                part.CurrentSocket.Release();
            }

            var rb = g.Body ? g.Body : g.GetComponent<Rigidbody>();
            if (rb.isKinematic) rb.isKinematic = false;

            Held = g;
            prevGravity = rb.useGravity;
            prevInterp = rb.interpolation;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            holdDist = g.holdDistance;
            yawOffset = 0f;
            baseRot = Quaternion.Inverse(ViewYaw) * rb.rotation;

            heldColliders = g.GetComponentsInChildren<Collider>();
            if (playerCollider)
                foreach (var c in heldColliders)
                    if (c && !c.isTrigger) Physics.IgnoreCollision(c, playerCollider, true);

            // Put the held object on "Ignore Raycast" so the interaction ray sees through it.
            heldTransforms = g.GetComponentsInChildren<Transform>();
            prevLayers = new int[heldTransforms.Length];
            for (int i = 0; i < heldTransforms.Length; i++)
            {
                prevLayers[i] = heldTransforms[i].gameObject.layer;
                heldTransforms[i].gameObject.layer = 2;
            }

            g.NotifyGrabbed();
            Sfx.Click();
            return true;
        }

        public void Drop(bool toss = false)
        {
            var g = Held;
            Held = null;
            if (g == null) return;

            var rb = g.Body ? g.Body : g.GetComponent<Rigidbody>();
            rb.useGravity = prevGravity;
            rb.interpolation = prevInterp;

            if (playerCollider && heldColliders != null)
                foreach (var c in heldColliders)
                    if (c && !c.isTrigger) Physics.IgnoreCollision(c, playerCollider, false);

            if (heldTransforms != null)
                for (int i = 0; i < heldTransforms.Length; i++)
                    if (heldTransforms[i]) heldTransforms[i].gameObject.layer = prevLayers[i];

            if (!rb.isKinematic)
                rb.linearVelocity = toss ? cam.transform.forward * throwSpeed : Vector3.ClampMagnitude(rb.linearVelocity, 2f);

            g.NotifyReleased();
        }

        void Update()
        {
            if (Held == null) return;
            if (!Held) { Held = null; return; } // destroyed while held
            if (UIState.Blocked) return;

            // [INPUT] mouse wheel / R key rotate the held object
            float scroll = GameInput.Rotate.ReadValue<float>();
            if (Mathf.Abs(scroll) > 0.01f) yawOffset += Mathf.Sign(scroll) * rotateStep;
            if (GameInput.RotateKey.IsPressed()) yawOffset += rotateKeySpeed * Time.deltaTime;
        }

        void FixedUpdate()
        {
            if (Held == null || !Held) return;
            var rb = Held.Body;
            if (rb.isKinematic) { Drop(); return; }

            Vector3 target = cam.transform.position + cam.transform.forward * holdDist;
            Vector3 delta = target - rb.position;
            if (delta.magnitude > 1.6f) { Drop(); return; } // got stuck behind something

            rb.linearVelocity = Vector3.ClampMagnitude(delta / Time.fixedDeltaTime * 0.6f, maxFollowSpeed);
            rb.angularVelocity = Vector3.zero;
            Quaternion targetRot = ViewYaw * Quaternion.Euler(0f, yawOffset, 0f) * baseRot;
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, 0.3f));
        }
    }
}
