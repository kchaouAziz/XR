using Unity.AI.Navigation;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>Safety net: if the baked NavMesh asset is missing, bake it at runtime. [AI NAVIGATION]</summary>
    [RequireComponent(typeof(NavMeshSurface))]
    [DefaultExecutionOrder(-200)]
    public class NavMeshBootstrap : MonoBehaviour
    {
        void Awake()
        {
            var surface = GetComponent<NavMeshSurface>();
            if (surface.navMeshData == null)
            {
                Debug.Log("[PC Trainer] NavMesh absent : génération à l'exécution.");
                surface.BuildNavMesh();
            }
        }
    }
}
