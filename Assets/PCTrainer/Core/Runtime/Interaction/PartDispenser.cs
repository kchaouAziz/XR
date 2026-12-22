using UnityEngine;

namespace PCTrainer
{
    /// <summary>A drawer / spare cart that spawns a new part. [INSTANTIATE / DESTROY] Instantiate from a template.</summary>
    public class PartDispenser : MonoBehaviour, IInteractable
    {
        [Tooltip("Inactive template object to copy.")]
        public PCPart template;
        public Transform spawnPoint;
        [Tooltip("-1 = unlimited")]
        public int stock = -1;

        float nextTime;

        public string Prompt => template == null ? "Vide"
            : stock < 0 ? $"Prendre : {PartSpecs.DisplayName(template.type)} neuf(ve)"
            : $"Prendre : {PartSpecs.DisplayName(template.type)} ({stock} en stock)";

        public bool CanInteract => template != null && stock != 0 && Time.time >= nextTime;

        public void Interact(PlayerInteractor who)
        {
            nextTime = Time.time + 0.8f;
            Transform p = spawnPoint ? spawnPoint : transform;
            var part = Instantiate(template, p.position, p.rotation);
            part.gameObject.SetActive(true);
            part.isFaulty = false;
            if (stock > 0) stock--;
            Sfx.Click();
        }
    }
}
