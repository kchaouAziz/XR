using System;
using System.Collections;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>A physical button in the world, used with [E].</summary>
    public class Button3D : MonoBehaviour, IInteractable
    {
        public string prompt = "Appuyer";
        public bool interactable = true;
        [Tooltip("Moving part of the button (pressed in when used).")]
        public Transform cap;
        public float cooldown = 0.4f;

        public event Action Pressed;

        float nextTime;

        public string Prompt => prompt;
        public bool CanInteract => interactable && Time.time >= nextTime;

        public void Interact(PlayerInteractor who)
        {
            nextTime = Time.time + cooldown;
            Sfx.Click();
            if (cap && isActiveAndEnabled) StartCoroutine(PressAnim());
            Pressed?.Invoke();
        }

        IEnumerator PressAnim()
        {
            Vector3 p = cap.localPosition;
            Vector3 down = p - cap.localRotation * Vector3.up * 0.01f;
            cap.localPosition = down;
            yield return new WaitForSeconds(0.15f);
            cap.localPosition = p;
        }
    }
}
