using System.Collections;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>Exit door: locked until the workshop objective is done, then opens and loads the next scene.</summary>
    public class SceneDoor : MonoBehaviour, IInteractable
    {
        public string nextScene = SceneCatalog.MainMenu;
        public string destinationLabel = "Menu principal";
        public bool locked = true;
        [Tooltip("Pivot rotated when the door opens.")]
        public Transform leaf;
        public float openAngle = 100f;
        public Renderer indicator;
        public Material lockedMaterial;
        public Material unlockedMaterial;

        bool opening;

        public string Prompt => locked ? "Porte verrouillée — terminez l'objectif" : $"Aller vers : {destinationLabel}";
        public bool CanInteract => !opening;

        void Start() => RefreshIndicator();

        public void Unlock()
        {
            locked = false;
            RefreshIndicator();
        }

        void RefreshIndicator()
        {
            if (indicator && lockedMaterial && unlockedMaterial)
                indicator.sharedMaterial = locked ? lockedMaterial : unlockedMaterial;
        }

        public void Interact(PlayerInteractor who)
        {
            if (locked)
            {
                Sfx.Bad();
                HudController.Instance?.Toast("La porte est verrouillée : terminez d'abord l'objectif.", ToastKind.Warning);
                return;
            }
            // The next workshop may not be installed in this project: go back to the menu instead
            if (!Application.CanStreamedLevelBeLoaded(nextScene))
            {
                HudController.Instance?.Toast($"« {destinationLabel} » n'est pas installé : retour au menu principal.", ToastKind.Warning);
                nextScene = SceneCatalog.MainMenu;
                destinationLabel = "Menu principal";
            }
            StartCoroutine(Open());
        }

        // [TRANSFORMATIONS] rotate the door leaf, then load the next scene
        IEnumerator Open()
        {
            opening = true;
            Sfx.Good();
            if (leaf)
            {
                Quaternion from = leaf.localRotation;
                Quaternion to = from * Quaternion.Euler(0f, -openAngle, 0f);
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
                {
                    leaf.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
                    yield return null;
                }
            }
            SceneLoader.Load(nextScene);
        }
    }
}
