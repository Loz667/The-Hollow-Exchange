using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// The hidden reason a patron is in trouble. It stays hidden until the player unlocks DiagnosisInsight.
    /// The cause decides which evidence exists, which two hazard rooms appear, and what clue follows the descent.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Cause")]
    public sealed class CauseDefinition : DefinitionBase
    {
        [SerializeField] private List<EvidenceDefinition> coreEvidence = new List<EvidenceDefinition>();
        [SerializeField] private List<EvidenceDefinition> optionalEvidence = new List<EvidenceDefinition>();
        [SerializeField] private InsightDefinition diagnosisInsight;
        [SerializeField] private HazardDefinition hazardRoom;
        [SerializeField] private HazardDefinition deepHazardRoom;
        [SerializeField] private EvidenceDefinition failureClue;
        [SerializeField] private TagDefinition discoveryRequiresTag;
        [SerializeField] private EvidenceDefinition discoveryEvidence;

        /// <summary>Always present in the encounter.</summary>
        public IReadOnlyList<EvidenceDefinition> CoreEvidence => coreEvidence;

        /// <summary>Each is present in an encounter with a seeded chance.</summary>
        public IReadOnlyList<EvidenceDefinition> OptionalEvidence => optionalEvidence;

        /// <summary>Unlocking this insight diagnoses the cause. The authoritative link.</summary>
        public InsightDefinition DiagnosisInsight => diagnosisInsight;

        public HazardDefinition HazardRoom => hazardRoom;
        public HazardDefinition DeepHazardRoom => deepHazardRoom;

        /// <summary>Granted when the patron does not Triumph.</summary>
        public EvidenceDefinition FailureClue => failureClue;

        /// <summary>The item tag needed for a Discovery on Triumph. Set together with DiscoveryEvidence.</summary>
        public TagDefinition DiscoveryRequiresTag => discoveryRequiresTag;

        public EvidenceDefinition DiscoveryEvidence => discoveryEvidence;

        internal void Setup(string id, string displayName, IEnumerable<EvidenceDefinition> core,
            IEnumerable<EvidenceDefinition> optional, InsightDefinition diagnosis, HazardDefinition room,
            HazardDefinition deepRoom, EvidenceDefinition failure, TagDefinition discoveryTag = null,
            EvidenceDefinition discovery = null)
        {
            SetIdentity(id, displayName);
            coreEvidence = new List<EvidenceDefinition>(core ?? new EvidenceDefinition[0]);
            optionalEvidence = new List<EvidenceDefinition>(optional ?? new EvidenceDefinition[0]);
            diagnosisInsight = diagnosis;
            hazardRoom = room;
            deepHazardRoom = deepRoom;
            failureClue = failure;
            discoveryRequiresTag = discoveryTag;
            discoveryEvidence = discovery;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (coreEvidence.Count == 0) report.Error(this, "CoreEvidence is empty.");
            report.CheckReferences(this, "CoreEvidence", coreEvidence);
            report.CheckReferences(this, "OptionalEvidence", optionalEvidence);

            foreach (var e in coreEvidence)
                if (e != null && e.IsNoise) report.Error(this, "CoreEvidence '" + e.Id + "' is noise.");
            foreach (var e in optionalEvidence)
            {
                if (e == null) continue;
                if (e.IsNoise) report.Error(this, "OptionalEvidence '" + e.Id + "' is noise.");
                if (coreEvidence.Contains(e)) report.Warning(this, "'" + e.Id + "' is listed as both core and optional evidence.");
            }

            report.CheckReference(this, "DiagnosisInsight", diagnosisInsight);
            report.CheckReference(this, "HazardRoom", hazardRoom);
            report.CheckReference(this, "DeepHazardRoom", deepHazardRoom);
            report.CheckReference(this, "FailureClue", failureClue);

            if (diagnosisInsight != null && coreEvidence.Count > 0 && !diagnosisInsight.IsSatisfiedBy(coreEvidence))
                report.Error(this, "The core evidence cannot unlock the diagnosis insight '" + diagnosisInsight.Id + "'.");

            if ((discoveryRequiresTag == null) != (discoveryEvidence == null))
                report.Error(this, "DiscoveryRequiresTag and DiscoveryEvidence must be set together.");
        }
    }
}
