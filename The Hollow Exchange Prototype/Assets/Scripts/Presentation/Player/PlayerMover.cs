using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>Moves the player capsule relative to the camera's view, with gravity, and turns it to face the way it walks.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMover : MonoBehaviour
    {
        [SerializeField] ShopInput input;
        [SerializeField] Transform cameraTransform;
        [SerializeField] float speed = 5f;
        [SerializeField] float gravity = -20f;
        [SerializeField] float turnSpeed = 720f;

        CharacterController controller;
        float verticalSpeed;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<ShopInput>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        void Update()
        {
            Vector2 stick = input != null ? input.Move : Vector2.zero;
            Vector3 direction = CameraRelative(stick);

            verticalSpeed = controller.isGrounded ? -1f : verticalSpeed + gravity * Time.deltaTime;
            controller.Move((direction * speed + Vector3.up * verticalSpeed) * Time.deltaTime);

            if (direction.sqrMagnitude > 0.0001f)
            {
                var facing = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
            }
        }

        Vector3 CameraRelative(Vector2 stick)
        {
            if (cameraTransform == null) return new Vector3(stick.x, 0f, stick.y);
            Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            return Vector3.ClampMagnitude(forward * stick.y + right * stick.x, 1f);
        }
    }
}
