using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class IndoorCameraCutaway : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform building;
    [SerializeField] private CinemachineBrain brain;
    [SerializeField] private CinemachineCamera perspectiveCamera;
    [SerializeField] private Renderer roof;
    [SerializeField] private Renderer wallShell;
    [SerializeField] private Collider wallCollision;

    private bool roofVisible;
    private bool shellVisible;
    private bool inside;

    private void OnEnable()
    {
        if (roof) roofVisible = roof.enabled;
        if (wallShell) shellVisible = wallShell.enabled;
    }

    private void LateUpdate()
    {
        if (!player || !building || !brain || !perspectiveCamera)
            return;

        Vector3 p = building.InverseTransformPoint(player.position);
        float edge = inside ? 0.16f : 0f;
        float halfWidth = p.z > -5.5f ? 3.27f : 3.87f;
        inside = Mathf.Abs(p.x) <= halfWidth + edge && p.z <= edge &&
                 p.z >= -12.45f - edge && p.y >= -0.18f && p.y <= 3.05f;

        if (roof) roof.enabled = roofVisible && !inside;
        if (!wallShell || !wallCollision)
            return;

        bool perspectiveLive = brain.ActiveVirtualCamera == perspectiveCamera ||
            brain.ActiveBlend?.CamA == perspectiveCamera || brain.ActiveBlend?.CamB == perspectiveCamera;
        bool blocked = inside && perspectiveLive && IsShellBlockingPlayer();
        wallShell.enabled = shellVisible && !blocked;
    }

    private bool IsShellBlockingPlayer()
    {
        Vector3 start = brain.transform.position;
        Vector3 end = player.position + Vector3.up * 1.25f;
        Vector3 delta = end - start;
        float length = delta.magnitude;
        if (length < 0.1f) return false;

        return wallCollision.Raycast(new Ray(start, delta / length), out _, length) ||
               wallCollision.Raycast(new Ray(end, -delta / length), out _, length);
    }

    private void OnDisable()
    {
        if (roof) roof.enabled = roofVisible;
        if (wallShell) wallShell.enabled = shellVisible;
    }
}
