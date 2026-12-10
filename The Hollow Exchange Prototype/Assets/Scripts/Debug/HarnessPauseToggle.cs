using UnityEngine;
using HollowExchange.Presentation;

namespace HollowExchange.DebugHarness
{
    /// <summary>In the shop scene, Pause (Esc or Start) shows or hides the debug harness until the pause menu exists (Phase 16).</summary>
    [RequireComponent(typeof(DebugHarnessPanel))]
    public sealed class HarnessPauseToggle : MonoBehaviour
    {
        [SerializeField] ShopInput input;

        DebugHarnessPanel panel;

        void Awake()
        {
            panel = GetComponent<DebugHarnessPanel>();
            if (input == null) input = FindFirstObjectByType<ShopInput>();
        }

        void OnEnable()
        {
            if (input != null) input.OnPause += Toggle;
        }

        void OnDisable()
        {
            if (input != null) input.OnPause -= Toggle;
        }

        void Toggle()
        {
            panel.Visible = !panel.Visible;
        }
    }
}
