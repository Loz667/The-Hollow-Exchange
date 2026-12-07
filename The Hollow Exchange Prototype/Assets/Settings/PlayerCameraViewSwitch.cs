using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerCameraViewSwitch : MonoBehaviour
{
    [SerializeField] private CinemachineCamera isometricCamera;
    [SerializeField] private CinemachineCamera perspectiveCamera;
    [SerializeField] private string switchBinding = "<Keyboard>/v";

    private PrioritySettings initialPerspectivePriority;
    private InputAction switchViewAction;
    private bool showingPerspective;

    private void OnEnable()
    {
        if (perspectiveCamera)
            initialPerspectivePriority = perspectiveCamera.Priority;
        showingPerspective = false;
        switchViewAction = new InputAction("Switch Camera View", InputActionType.Button, switchBinding);
        switchViewAction.performed += SwitchView;
        switchViewAction.Enable();
    }

    private void OnDisable()
    {
        if (switchViewAction != null)
        {
            switchViewAction.performed -= SwitchView;
            switchViewAction.Dispose();
            switchViewAction = null;
        }
        if (perspectiveCamera)
            perspectiveCamera.Priority = initialPerspectivePriority;
    }

    private void SwitchView(InputAction.CallbackContext context)
    {
        if (!isometricCamera || !perspectiveCamera)
            return;

        showingPerspective = !showingPerspective;
        perspectiveCamera.Priority = showingPerspective
            ? (PrioritySettings)(isometricCamera.Priority.Value + 1)
            : initialPerspectivePriority;
    }
}
