using System;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>An object the player can pick up with the left mouse button. [PHYSIQUE]</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        public bool canGrab = true;
        public float holdDistance = 0.65f;
        public string displayName;

        public bool IsHeld { get; private set; }
        public Rigidbody Body { get; private set; }
        public string Label => string.IsNullOrEmpty(displayName) ? name : displayName;

        public event Action<Grabbable> Grabbed;
        public event Action<Grabbable> Released;

        void Awake() => Body = GetComponent<Rigidbody>();

        internal void NotifyGrabbed() { IsHeld = true; Grabbed?.Invoke(this); }
        internal void NotifyReleased() { IsHeld = false; Released?.Invoke(this); }
    }
}
