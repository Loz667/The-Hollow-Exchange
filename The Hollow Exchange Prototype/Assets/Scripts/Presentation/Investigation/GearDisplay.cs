using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The patron's gear on the crafting bench: a flat box with one glowing cube per inspection clue of tonight's
    /// encounter (noise included). Rebuilt when a patron arrives; shown once the patron has been greeted and has left
    /// the gear on the bench, until they leave.
    /// </summary>
    public sealed class GearDisplay : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] InteractionDriver driver;
        [SerializeField] Material gearMaterial;
        [SerializeField] Material markerMaterial;
        [SerializeField] Vector3 gearSize = new Vector3(1.1f, 0.1f, 0.5f);
        [SerializeField] float markerSize = 0.16f;
        [SerializeField] float markerSpacing = 0.35f;

        readonly List<InspectionMarker> markers = new List<InspectionMarker>();
        ShopInvestigation investigation;
        Encounter shown;
        GameObject gear;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (driver == null) driver = FindFirstObjectByType<InteractionDriver>();
            investigation = new ShopInvestigation(() => game != null ? game.Session : null);

            gear = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gear.name = "Gear";
            Destroy(gear.GetComponent<Collider>());
            gear.transform.SetParent(transform, false);
            gear.transform.localPosition = new Vector3(0f, gearSize.y * 0.5f, 0f);
            gear.transform.localScale = gearSize;
            if (gearMaterial != null) gear.GetComponent<Renderer>().sharedMaterial = gearMaterial;
            gear.SetActive(false);
        }

        void Update()
        {
            var encounter = game != null && game.Session != null ? game.Session.Encounter : null;
            if (encounter != shown) Rebuild(encounter);
            gear.SetActive(investigation.IsInvestigating);
        }

        void Rebuild(Encounter encounter)
        {
            foreach (var marker in markers)
            {
                if (driver != null) driver.Unregister(marker);
                Destroy(marker.gameObject);
            }
            markers.Clear();
            shown = encounter;
            if (encounter == null) return;

            var clues = encounter.GetEvidenceFrom(EvidenceSource.Inspection);
            float start = -(clues.Count - 1) * markerSpacing * 0.5f;
            for (int i = 0; i < clues.Count; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Clue " + (i + 1);
                Destroy(cube.GetComponent<Collider>());
                cube.transform.SetParent(gear.transform.parent, false);
                cube.transform.localPosition = new Vector3(start + i * markerSpacing, gearSize.y + markerSize * 0.5f, 0f);
                cube.transform.localScale = Vector3.one * markerSize;
                if (markerMaterial != null) cube.GetComponent<Renderer>().sharedMaterial = markerMaterial;

                var marker = cube.AddComponent<InspectionMarker>();
                marker.Init(clues[i].Evidence, investigation);
                markers.Add(marker);
                if (driver != null) driver.Register(marker);
            }
        }

        void LateUpdate()
        {
            bool onBench = investigation.IsInvestigating;
            foreach (var marker in markers) marker.gameObject.SetActive(onBench);
        }
    }
}
