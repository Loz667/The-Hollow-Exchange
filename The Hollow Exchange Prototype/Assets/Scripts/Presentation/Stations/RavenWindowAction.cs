using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The raven window's action: once the raven has landed, opens the report (RavenReport) or the boon cards (BoonPick).
    /// </summary>
    public sealed class RavenWindowAction : MonoBehaviour, IStationAction
    {
        [SerializeField] RavenPresenter raven;
        [SerializeField] ReportPanel report;
        [SerializeField] BoonPanel boons;

        public bool CanUse => raven != null && raven.HasLanded && (report.CanOpen || boons.CanOpen);

        public string Use()
        {
            if (report.CanOpen) report.Toggle();
            else boons.Toggle();
            return string.Empty;
        }
    }
}
