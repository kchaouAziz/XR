using UnityEngine;

namespace PCTrainer
{
    /// <summary>Continuous rotation (fans, rollers, beacons). [TRANSFORMATIONS]</summary>
    public class Rotator : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        [Tooltip("Degrees per second.")]
        public float speed = 90f;

        void Update()
        {
            if (Mathf.Abs(speed) > 0.01f) transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
        }
    }
}
