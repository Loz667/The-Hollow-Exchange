using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The shop's input, created in code with the Input System (no .inputactions asset, no legacy Input).
    /// Move: WASD and the left stick. Interact: E and the gamepad south button. Pause: Esc and Start.
    /// Notebook: Tab and the north button. Debug: F1 only (shows the debug harness; players are not told about it).
    /// </summary>
    public sealed class ShopInput : MonoBehaviour
    {
        InputAction move, interact, pause, debug, notebook;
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
        }

        void OnEnable()
        {
            move.Enable();
            interact.Enable();
            pause.Enable();
            debug.Enable();
            notebook.Enable();
        }

        void OnDisable()
        {
            move.Disable();
            interact.Disable();
            pause.Disable();
            debug.Disable();
            notebook.Disable();
        }

        void OnDestroy()
        {
            move.Dispose();
            interact.Dispose();
            pause.Dispose();
            debug.Dispose();
            notebook.Dispose();
        }
    }
}
