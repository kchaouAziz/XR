using System;
using System.Collections;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>A cable that can be unplugged (fault) and plugged back in with [E]. [TRANSFORMATIONS]</summary>
    public class CableConnector : MonoBehaviour, IInteractable
    {
        public string cableName = "Câble";
        public bool connected = true;
        public Transform plug;
        public Vector3 connectedLocalPos;
        public Vector3 disconnectedLocalPos = new Vector3(0f, -0.05f, -0.08f);
        public Vector3 disconnectedLocalEuler = new Vector3(35f, 0f, 20f);

        public event Action<CableConnector> Changed;

        public string Prompt => connected ? "" : $"Rebrancher : {cableName}";
        public bool CanInteract => !connected;

        void Start() => ApplyInstant();

        public void Interact(PlayerInteractor who) => Connect();

        public void Connect()
        {
            if (connected) return;
            connected = true;
            if (isActiveAndEnabled && plug) StartCoroutine(Move(connectedLocalPos, Vector3.zero));
            else ApplyInstant();
            Sfx.Click();
            Changed?.Invoke(this);
        }

        public void Disconnect()
        {
            if (!connected) return;
            connected = false;
            ApplyInstant();
            Changed?.Invoke(this);
        }

        void ApplyInstant()
        {
            if (!plug) return;
            plug.localPosition = connected ? connectedLocalPos : disconnectedLocalPos;
            plug.localRotation = Quaternion.Euler(connected ? Vector3.zero : disconnectedLocalEuler);
        }

        IEnumerator Move(Vector3 pos, Vector3 euler)
        {
            Vector3 p0 = plug.localPosition;
            Quaternion r0 = plug.localRotation;
            Quaternion r1 = Quaternion.Euler(euler);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
            {
                plug.localPosition = Vector3.Lerp(p0, pos, t);
                plug.localRotation = Quaternion.Slerp(r0, r1, t);
                yield return null;
            }
            plug.localPosition = pos;
            plug.localRotation = r1;
        }
    }
}
