using PCTrainer;
using UnityEngine;

namespace PCTrainer.Atelier
{
    /// <summary>
    /// Cardboard box on the parts table. [E] opens it: the box is destroyed, a few cardboard flaps fly away
    /// and the part appears. [INSTANTIATE / DESTROY] [PHYSIQUE] AddExplosionForce
    /// </summary>
    public class PartBox : MonoBehaviour, IInteractable
    {
        public PCPart partTemplate;
        public Transform spawnPoint;
        public TextMesh label;

        public string Prompt => partTemplate ? $"Ouvrir le carton : {PartSpecs.DisplayName(partTemplate.type)}" : "Carton vide";
        public bool CanInteract => partTemplate != null;

        void Start() => RefreshLabel();

        public void RefreshLabel()
        {
            if (label && partTemplate) label.text = PartSpecs.ShortName(partTemplate.type).ToUpperInvariant();
        }

        public void Interact(PlayerInteractor who)
        {
            Vector3 pos = spawnPoint ? spawnPoint.position : transform.position + Vector3.up * 0.2f;
            // The CPU comes out with a random orientation: the player has to turn it (R / wheel) before inserting it.
            var rot = Quaternion.Euler(0f, Random.Range(0, 4) * 90f, 0f);
            var part = Instantiate(partTemplate, pos, rot);
            part.gameObject.SetActive(true);
            var partCols = part.GetComponentsInChildren<Collider>();

            var mesh = GetComponentInChildren<Renderer>();
            var mat = mesh ? mesh.sharedMaterial : null;
            for (int i = 0; i < 5; i++)
            {
                var flap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flap.name = "CartonFlap";
                flap.transform.position = transform.position + Random.insideUnitSphere * 0.08f + Vector3.up * 0.1f;
                flap.transform.rotation = Random.rotation;
                flap.transform.localScale = new Vector3(0.16f, 0.006f, 0.12f);
                if (mat) flap.GetComponent<Renderer>().sharedMaterial = mat;
                var col = flap.GetComponent<Collider>();
                foreach (var pc in partCols) Physics.IgnoreCollision(col, pc, true);
                var rb = flap.AddComponent<Rigidbody>();
                rb.mass = 0.05f;
                rb.AddExplosionForce(2.5f, transform.position - Vector3.up * 0.05f, 1f, 0.6f, ForceMode.VelocityChange);
                Destroy(flap, 2.5f);
            }
            Sfx.Whoosh();
            Destroy(gameObject);
        }
    }
}
