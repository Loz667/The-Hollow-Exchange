using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Fixed third-person isometric camera: orthographic, about 35 degrees pitch and 45 degrees yaw, smoothly
    /// following the target. The player cannot rotate it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float pitch = 35f;
        [SerializeField] float yaw = 45f;
        [SerializeField] float distance = 20f;
        [SerializeField] float orthographicSize = 6f;
        [SerializeField] float smoothTime = 0.15f;

        Vector3 velocity;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        /// <summary>The fixed view rotation.</summary>
        public Quaternion ViewRotation => Quaternion.Euler(pitch, yaw, 0f);

        void Awake()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            SnapToTarget();
        }

        void LateUpdate()
        {
            transform.rotation = ViewRotation;
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref velocity, smoothTime);
        }

        /// <summary>Places the camera on the target at once (used when the scene starts).</summary>
        public void SnapToTarget()
        {
            transform.rotation = ViewRotation;
            if (target != null) transform.position = DesiredPosition();
        }

        Vector3 DesiredPosition() => target.position - ViewRotation * Vector3.forward * distance;
    }
}
