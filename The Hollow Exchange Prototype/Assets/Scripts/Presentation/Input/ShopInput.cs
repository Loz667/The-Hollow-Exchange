using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The shop's input, created in code with the Input System (no .inputactions asset, no legacy Input).
    /// Move: WASD and the left stick. Interact: E and the gamepad south button. Pause: Esc and Start.
    /// Notebook: Tab and the north button. Debug: F1 only (shows the debug harness; players are not told about it).
    /// Close-up views (bench, inspection) also read the pointer (mouse position and movement), Click (left mouse
    /// button) and Look (right stick, for turning the gear).
    /// </summary>
    public sealed class ShopInput : MonoBehaviour
    {
        InputAction move, interact, pause, debug, notebook, point, pointDelta, click, look;
        object modalOwner;
        Action modalCancel;

        /// <summary>Raised when Interact is pressed.</summary>
        public event Action OnInteract;

        /// <summary>Raised when Notebook (Tab or the gamepad's north button) is pressed.</summary>
        public event Action OnNotebook;

        /// <summary>Raised when Debug (F1) is pressed.</summary>
        public event Action OnDebug;

        /// <summary>Raised when Pause is pressed and no panel is open (an open panel gets the press instead).</summary>
        public event Action OnPause;

        /// <summary>True while a panel has taken the Pause press.</summary>
        public bool HasModal => modalOwner != null;

        /// <summary>An open panel takes the Pause press: it calls onCancel (usually Close) instead of raising OnPause.</summary>
        public void SetModal(object owner, Action onCancel)
        {
            modalOwner = owner;
            modalCancel = onCancel;
        }

        /// <summary>Releases the Pause press, if this owner holds it.</summary>
        public void ClearModal(object owner)
        {
            if (modalOwner != owner) return;
            modalOwner = null;
            modalCancel = null;
        }

        void HandlePause()
        {
            if (modalCancel != null) modalCancel();
            else OnPause?.Invoke();
        }

        /// <summary>The move input, each axis from -1 to 1.</summary>
        public Vector2 Move => move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// <summary>The mouse (or pointer) position in screen pixels, origin bottom left.</summary>
        public Vector2 PointerPosition => point != null ? point.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>How far the pointer moved this frame, in screen pixels.</summary>
        public Vector2 PointerDelta => pointDelta != null ? pointDelta.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>True while the left mouse button is held.</summary>
        public bool ClickHeld => click != null && click.IsPressed();

        /// <summary>True on the frame the left mouse button was pressed.</summary>
        public bool ClickPressed => click != null && click.WasPressedThisFrame();

        /// <summary>True on the frame the left mouse button was released.</summary>
        public bool ClickReleased => click != null && click.WasReleasedThisFrame();

        /// <summary>The right stick, each axis from -1 to 1 (turns the gear in the inspection view).</summary>
        public Vector2 Look => look != null ? Vector2.ClampMagnitude(look.ReadValue<Vector2>(), 1f) : Vector2.zero;

        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonSouth");
            interact.performed += _ => OnInteract?.Invoke();

            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");
            pause.performed += _ => HandlePause();

            debug = new InputAction("Debug", InputActionType.Button, "<Keyboard>/f1");
            debug.performed += _ => OnDebug?.Invoke();

            notebook = new InputAction("Notebook", InputActionType.Button, "<Keyboard>/tab");
            notebook.AddBinding("<Gamepad>/buttonNorth");
            notebook.performed += _ => OnNotebook?.Invoke();

            point = new InputAction("Point", InputActionType.PassThrough, "<Pointer>/position", expectedControlType: "Vector2");
            pointDelta = new InputAction("PointDelta", InputActionType.PassThrough, "<Pointer>/delta", expectedControlType: "Vector2");
            click = new InputAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            look = new InputAction("Look", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");
        }

        InputAction[] All => new[] { move, interact, pause, debug, notebook, point, pointDelta, click, look };

        void OnEnable()
        {
            foreach (var action in All) action.Enable();
        }

        void OnDisable()
        {
            foreach (var action in All) action.Disable();
        }

        void OnDestroy()
        {
            foreach (var action in All) action.Dispose();
        }
    }
}
