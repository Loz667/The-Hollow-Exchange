using UnityEngine;
using HollowExchange.Presentation;

namespace HollowExchange.DebugHarness
{
    /// <summary>In the shop scene, the Debug key (F1) shows or hides the debug harness. Esc belongs to the pause menu.</summary>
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
            if (input != null) input.OnDebug += Toggle;
        }

        void OnDisable()
        {
            if (input != null) input.OnDebug -= Toggle;
        }

        void Toggle()
        {
            panel.Visible = !panel.Visible;
        }
    }
}
