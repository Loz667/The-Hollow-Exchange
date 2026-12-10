using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>The notebook desk's action: opens or closes the notebook panel. Usable while a run is in progress.</summary>
    public sealed class OpenNotebookAction : MonoBehaviour, IStationAction
    {
        [SerializeField] NotebookPanel panel;

        void Awake()
        {
            if (panel == null) panel = FindFirstObjectByType<NotebookPanel>();
        }

        public bool CanUse => panel != null && panel.HasRun;

        public string Use()
        {
            panel.Toggle();
            return panel.IsOpen ? "You open the notebook." : "You close the notebook.";
        }
    }
}
