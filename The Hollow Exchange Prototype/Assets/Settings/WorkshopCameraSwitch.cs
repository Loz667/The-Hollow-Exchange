using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WorkshopCameraSwitch : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform workshopSpace;
    [SerializeField] private CinemachineCamera perspectiveCamera;
    [SerializeField] private CinemachineCamera workshopCamera;
    [SerializeField] private Vector3 roomCenter = new Vector3(0f, 1.65f, -9.04f);
    [SerializeField] private Vector3 roomSize = new Vector3(7.7f, 3.7f, 7.12f);
    [SerializeField, Min(0f)] private float exitMargin = 0.15f;

    private PrioritySettings perspectivePriority;
    private PrioritySettings workshopPriority;
    private bool ready;
    private bool inside;

    private void OnEnable()
    {
        if (!player || !workshopSpace || !perspectiveCamera || !workshopCamera)
            return;

        perspectivePriority = perspectiveCamera.Priority;
        workshopPriority = workshopCamera.Priority;
        ready = true;
        Apply(IsInside(0f));
    }

    private void Update()
    {
        if (!ready || !player || !workshopSpace)
            return;

        bool entered = IsInside(inside ? exitMargin : 0f);
        if (entered != inside)
            Apply(entered);
    }

    private bool IsInside(float margin)
    {
        var bounds = new Bounds(roomCenter, roomSize + Vector3.one * (margin * 2f));
        return bounds.Contains(workshopSpace.InverseTransformPoint(player.position));
    }

    private void Apply(bool entered)
    {
        inside = entered;
        perspectiveCamera.Priority = entered ? 0 : 10;
        workshopCamera.Priority = entered ? 20 : 0;
    }

    private void OnDisable()
    {
        if (!ready)
            return;

        if (perspectiveCamera)
            perspectiveCamera.Priority = perspectivePriority;
        if (workshopCamera)
            workshopCamera.Priority = workshopPriority;
        ready = false;
    }
}