using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Moves the shop camera into a close-up (the bench top, the gear under inspection) and back. While focused the
    /// isometric rig is switched off and the camera is a perspective camera gliding to the anchor's pose; Release
    /// glides back and hands the camera to the rig again. Sits on the main camera next to IsometricCameraRig.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CloseUpCamera : MonoBehaviour
    {
        [SerializeField] float fieldOfView = 40f;
        [SerializeField] float glideSeconds = 0.35f;

        Camera cam;
        IsometricCameraRig rig;
        Transform anchor;
        Vector3 fromPosition, homePosition;
        Quaternion fromRotation, homeRotation;
        float orthographicSize;
        float glide;
        bool releasing;

        /// <summary>The camera itself, for rays from the pointer.</summary>
        public Camera Camera => cam != null ? cam : cam = GetComponent<Camera>();

        /// <summary>True while focused on an anchor (or gliding back from one).</summary>
        public bool IsFocused => anchor != null || releasing;

        void Awake()
        {
            cam = GetComponent<Camera>();
            rig = GetComponent<IsometricCameraRig>();
        }

        /// <summary>Glides to the anchor's position and rotation and holds there until Release.</summary>
        public void Focus(Transform target)
        {
            if (target == null) return;
            if (anchor == null && !releasing)
            {
                homePosition = transform.position;
                homeRotation = transform.rotation;
                orthographicSize = Camera.orthographicSize;
            }
            anchor = target;
            releasing = false;
            fromPosition = transform.position;
            fromRotation = transform.rotation;
            glide = 0f;
            if (rig != null) rig.enabled = false;
            Camera.orthographic = false;
            Camera.fieldOfView = fieldOfView;
        }

        /// <summary>Glides back to where the isometric rig had the camera, then gives it back to the rig.</summary>
        public void Release()
        {
            if (anchor == null) return;
            anchor = null;
            releasing = true;
            fromPosition = transform.position;
            fromRotation = transform.rotation;
            glide = 0f;
        }

        void LateUpdate()
        {
            if (anchor == null && !releasing) return;
            glide = glideSeconds <= 0f ? 1f : Mathf.Min(1f, glide + Time.unscaledDeltaTime / glideSeconds);
            float t = Mathf.SmoothStep(0f, 1f, glide);

            if (anchor != null)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, anchor.position, t),
                    Quaternion.Slerp(fromRotation, anchor.rotation, t));
                return;
            }

            transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, homePosition, t), Quaternion.Slerp(fromRotation, homeRotation, t));
            if (glide < 1f) return;
            releasing = false;
            Camera.orthographic = true;
            Camera.orthographicSize = orthographicSize;
            if (rig == null) return;
            rig.enabled = true;
            rig.SnapToTarget();
        }
    }
}
