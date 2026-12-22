using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// First-person movement with a CharacterController. [INPUT] new Input System, [TRANSFORMATIONS] yaw/pitch,
    /// [PHYSIQUE] gravity + pushing light rigidbodies.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Transform cameraPivot;
        public float walkSpeed = 3.2f;
        public float sprintSpeed = 5.5f;
        public float jumpHeight = 0.9f;
        public float gravity = -20f;
        [Tooltip("Degrees per pixel of mouse movement (multiplied by the menu setting).")]
        public float baseSensitivity = 0.1f;
        public float pushPower = 1.5f;

        CharacterController cc;
        float pitch;
        float verticalVelocity;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (!cameraPivot) cameraPivot = GetComponentInChildren<Camera>().transform;
        }

        void Update()
        {
            bool blocked = UIState.Blocked;
            UnityEngine.Cursor.lockState = blocked ? CursorLockMode.None : CursorLockMode.Locked;
            UnityEngine.Cursor.visible = blocked;

            if (!blocked)
            {
                Vector2 look = GameInput.Look.ReadValue<Vector2>() * baseSensitivity * GameManager.Instance.Data.sensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }

            Vector2 move = blocked ? Vector2.zero : GameInput.Move.ReadValue<Vector2>();
            bool sprint = !blocked && GameInput.Sprint.IsPressed();
            Vector3 dir = Vector3.ClampMagnitude(transform.right * move.x + transform.forward * move.y, 1f);

            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (!blocked && cc.isGrounded && GameInput.Jump.WasPressedThisFrame())
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            verticalVelocity += gravity * Time.deltaTime;

            cc.Move((dir * (sprint ? sprintSpeed : walkSpeed) + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        // [PHYSIQUE] [COLLISIONS] push crates, dust, parts lying on the floor
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body = hit.rigidbody;
            if (body == null || body.isKinematic || hit.moveDirection.y < -0.3f) return;
            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            body.linearVelocity = Vector3.Lerp(body.linearVelocity, push * pushPower, 0.5f);
        }
    }
}
