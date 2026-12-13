using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[AddComponentMenu("Cinemachine/Extensions/Scroll Camera Dolly")]
public sealed class ScrollCameraDolly : CinemachineExtension
{
    [SerializeField, Min(0f), Tooltip("Maximum travel toward the player, in metres.")]
    private float closerLimit = 2.4f;

    [SerializeField, Min(0f), Tooltip("Maximum travel away from the player, in metres.")]
    private float fartherLimit = 2.4f;

    [SerializeField, Min(0.01f), Tooltip("Travel per scroll step, in metres.")]
    private float metresPerStep = 0.6f;

    [SerializeField, Min(0.01f), Tooltip("How quickly the dolly settles after scrolling.")]
    private float smoothingTime = 0.17f;

    private float targetTravel;
    private float travel;
    private float velocity;

    protected override void OnEnable()
    {
        base.OnEnable();
        targetTravel = 0f;
        travel = 0f;
        velocity = 0f;
    }

    private void Update()
    {
        if (!Application.isPlaying || !CinemachineCore.IsLive(ComponentOwner))
            return;

        var mouse = Mouse.current;
        if (mouse != null)
        {
            float steps = mouse.scroll.ReadValue().y;
            if (Application.platform == RuntimePlatform.WindowsPlayer ||
                Application.platform == RuntimePlatform.WindowsEditor)
            {
                if (InputSystem.settings.scrollDeltaBehavior ==
                    InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange)
                    steps /= 120f;
            }

            targetTravel = Mathf.Clamp(
                targetTravel + Mathf.Clamp(steps, -4f, 4f) * metresPerStep,
                -fartherLimit, closerLimit);
        }

        travel = Mathf.SmoothDamp(
            travel, targetTravel, ref velocity, smoothingTime,
            Mathf.Infinity, Time.unscaledDeltaTime);
    }

    protected override void PostPipelineStageCallback(
        CinemachineVirtualCameraBase camera, CinemachineCore.Stage stage,
        ref CameraState state, float deltaTime)
    {
        if (!Application.isPlaying || stage != CinemachineCore.Stage.Finalize ||
            Mathf.Abs(travel) < 0.0001f)
            return;

        Vector3 forward = state.GetFinalOrientation() * Vector3.forward;
        float offset = travel;

        if (state.Lens.Orthographic && camera.Follow != null)
        {
            // A pure dolly does not change framing in orthographic projection.
            float distance = Mathf.Max(1f, Vector3.Dot(camera.Follow.position - state.RawPosition, forward));
            offset = Mathf.Min(offset, distance * 0.5f);
            state.Lens.OrthographicSize *= 1f - offset / distance;
        }

        state.PositionCorrection += forward * offset;
    }
}
