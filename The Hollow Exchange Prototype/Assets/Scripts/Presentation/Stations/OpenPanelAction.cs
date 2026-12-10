using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>A station action that opens or closes a panel (notebook, supplier, bench, night end). Usable while the panel can open.</summary>
    public sealed class OpenPanelAction : MonoBehaviour, IStationAction
    {
        [SerializeField] ShopPanel panel;

        public bool CanUse => panel != null && panel.CanOpen;

        /// <summary>Toggles the panel. The panel shows its own messages, so this returns none.</summary>
        public string Use()
        {
            panel.Toggle();
            return string.Empty;
        }
    }
}
