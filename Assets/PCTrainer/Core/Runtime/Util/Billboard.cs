using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Keeps a label facing the camera (NPC name tags, crate labels). [TRANSFORMATIONS]
    /// If "follow" is set, the label also stays above that object even when it tumbles.
    /// </summary>
    public class Billboard : MonoBehaviour
    {
        public Transform follow;
        public Vector3 worldOffset = new Vector3(0f, 0.35f, 0f);

        Camera cam;

        void LateUpdate()
        {
            if (follow) transform.position = follow.position + worldOffset;
            if (!cam) cam = Camera.main;
            if (!cam) return;
            Vector3 d = transform.position - cam.transform.position;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
