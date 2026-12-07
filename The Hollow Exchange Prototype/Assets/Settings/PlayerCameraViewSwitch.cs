using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(CinemachineBrain))]
public sealed class PlayerCameraViewSwitch : MonoBehaviour
{
    [SerializeField] private CinemachineCamera isometricCamera;
    [SerializeField] private CinemachineCamera perspectiveCamera;
    [SerializeField] private string switchBinding = "<Keyboard>/v";

    private CinemachineBrain brain;
    private PrioritySettings initialIsometricPriority;
    private PrioritySettings initialPerspectivePriority;
    private InputAction switchViewAction;

    private void OnEnable()
    {
        if (!isometricCamera || !perspectiveCamera)
            return;

        brain = GetComponent<CinemachineBrain>();
        initialIsometricPriority = isometricCamera.Priority;
        initialPerspectivePriority = perspectiveCamera.Priority;
        switchViewAction = new InputAction("Switch Camera View", InputActionType.Button, switchBinding);
        switchViewAction.performed += SwitchView;
        switchViewAction.Enable();
    }

    private void OnDisable()
    {
        if (switchViewAction == null)
            return;

        switchViewAction.performed -= SwitchView;
        switchViewAction.Dispose();
        switchViewAction = null;

        if (isometricCamera)
            isometricCamera.Priority = initialIsometricPriority;
        if (perspectiveCamera)
            perspectiveCamera.Priority = initialPerspectivePriority;
    }

    private void SwitchView(InputAction.CallbackContext context)
    {
        if (!brain || !isometricCamera || !perspectiveCamera)
            return;

        var current = brain.ActiveBlend?.CamB ?? brain.ActiveVirtualCamera;
        var next = current == perspectiveCamera ? isometricCamera : perspectiveCamera;
        var nextPriority = Mathf.Max(initialIsometricPriority.Value, initialPerspectivePriority.Value);

        isometricCamera.Priority = initialIsometricPriority;
        perspectiveCamera.Priority = initialPerspectivePriority;
        next.Priority = nextPriority + 1;
    }
}
