using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The patron's gear on the crafting bench's right end: a greybox model of it (shield, satchel, lantern...) with
    /// every inspection clue of tonight's encounter modelled on its surface (decoys included), some on the back.
    /// Rebuilt when a patron arrives; shown once the patron has been greeted and has left the gear on the bench, until
    /// they leave. It is also the interactable that opens the inspection view ("Inspect the gear").
    /// </summary>
    public sealed class GearDisplay : MonoBehaviour, IInteractable
    {
        [SerializeField] GameManager game;
        [SerializeField] InspectionView view;
        [SerializeField] Material metalMaterial;
        [SerializeField] Material leatherMaterial;
        [SerializeField] Material detailMaterial;
        [SerializeField] float restHeight = 0.36f;

        readonly List<ClueDetail> details = new List<ClueDetail>();
        ShopInvestigation investigation;
        Encounter shown;
        Transform pivot;

        /// <summary>The turning point of the model: the inspection view rotates it.</summary>
        public Transform Pivot => pivot;

        /// <summary>Tonight's clue details on the gear.</summary>
        public IReadOnlyList<ClueDetail> Details => details;

        public ShopInvestigation Investigation => investigation;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            investigation = new ShopInvestigation(() => game != null ? game.Session : null);
        }

        void Update()
        {
            var encounter = game != null && game.Session != null ? game.Session.Encounter : null;
            if (encounter != shown) Rebuild(encounter);
            if (pivot != null) pivot.gameObject.SetActive(investigation.IsInvestigating);
        }

        /// <summary>Puts the gear back as it lay on the bench (after the inspection view turned it).</summary>
        public void ResetRotation()
        {
            if (pivot != null) pivot.localRotation = Quaternion.identity;
        }

        void Rebuild(Encounter encounter)
        {
            details.Clear();
            if (pivot != null) Destroy(pivot.gameObject);
            pivot = null;
            shown = encounter;
            if (encounter == null) return;

            pivot = new GameObject("Gear Pivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0f, restHeight, 0f);

            var spots = GearModelBuilder.Build(pivot, encounter.Patron.Template.GearName, metalMaterial, leatherMaterial);
            var clues = encounter.GetEvidenceFrom(EvidenceSource.Inspection);
            var places = GearModelBuilder.Assign(spots, clues.Count);
            for (int i = 0; i < clues.Count; i++)
                details.Add(ClueDetail.Build(pivot, clues[i].Evidence, places[i], detailMaterial, i * 31 + 7));
            pivot.gameObject.SetActive(investigation.IsInvestigating);
        }

        // ---------- IInteractable: opens the inspection view ----------

        public Vector3 InteractionPoint => transform.position;

        public bool IsInteractable => view != null && view.CanOpen;

        public string Prompt => "Inspect the gear";

        public string Interact()
        {
            if (view != null) view.Toggle();
            return string.Empty;
        }

        public void SetHighlighted(bool value) { }
    }
}
