using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// A station action that opens a panel. With several panels (the ledger desk: hub, night end, run end) it opens
    /// the first that can open now; using it again closes the one that is open. Usable while any of them can open.
    /// </summary>
    public sealed class OpenPanelAction : MonoBehaviour, IStationAction
    {
        [SerializeField] ShopPanel[] panels = new ShopPanel[0];

        public bool CanUse
        {
            get
            {
                foreach (var panel in panels) if (panel != null && panel.CanOpen) return true;
                return false;
            }
        }

        /// <summary>Opens or closes the panel. Panels show their own messages, so this returns none.</summary>
        public string Use()
        {
            foreach (var panel in panels)
            {
                if (panel == null || !panel.IsOpen) continue;
                panel.Close();
                return string.Empty;
            }
            foreach (var panel in panels)
            {
                if (panel == null || !panel.CanOpen) continue;
                panel.Open();
                break;
            }
            return string.Empty;
        }
    }
}
