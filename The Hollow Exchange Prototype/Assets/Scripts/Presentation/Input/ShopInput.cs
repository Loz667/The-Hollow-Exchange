using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The shop's input, created in code with the Input System (no .inputactions asset, no legacy Input).
    /// Move: WASD and the left stick. Interact: E and the gamepad south button. Pause: Esc and Start.
    /// </summary>
    public sealed class ShopInput : MonoBehaviour
    {
        InputAction move, interact, pause;

        /// <summary>Raised when Interact is pressed.</summary>
        public event Action OnInteract;

        /// <summary>Raised when Pause is pressed.</summary>
        public event Action OnPause;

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
            pause.performed += _ => OnPause?.Invoke();
        }

        void OnEnable()
        {
            move.Enable();
            interact.Enable();
            pause.Enable();
        }

        void OnDisable()
        {
            move.Disable();
            interact.Disable();
            pause.Disable();
        }

        void OnDestroy()
        {
            move.Dispose();
            interact.Dispose();
            pause.Dispose();
        }
    }
}
