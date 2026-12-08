using UnityEngine;

namespace HollowExchange.Data
{
    public enum UnlockEffectType
    {
        StartingGold = 0,
        AddBoonToPool = 1,
        AddPatronToPool = 2
    }

    /// <summary>A permanent upgrade bought with Renown between runs.</summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Unlock")]
    public sealed class UnlockDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private int renownCost;
        [SerializeField] private UnlockEffectType effectType;
        [SerializeField] private int magnitude;
        [SerializeField] private BoonDefinition boon;
        [SerializeField] private PatronTemplate patron;

        public string Description => description;
        public int RenownCost => renownCost;
        public UnlockEffectType EffectType => effectType;

        /// <summary>Extra starting gold for StartingGold.</summary>
        public int Magnitude => magnitude;

        /// <summary>The boon added to the pool by AddBoonToPool.</summary>
        public BoonDefinition Boon => boon;

        /// <summary>The patron added to the pool by AddPatronToPool.</summary>
        public PatronTemplate Patron => patron;

        internal void Setup(string id, string displayName, string text, int cost, UnlockEffectType effect,
            int amount = 0, BoonDefinition addedBoon = null, PatronTemplate addedPatron = null)
        {
            SetIdentity(id, displayName);
            description = text;
            renownCost = cost;
            effectType = effect;
            magnitude = amount;
            boon = addedBoon;
            patron = addedPatron;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(description)) report.Warning(this, "Description is empty.");
            if (renownCost < 0) report.Error(this, "RenownCost is negative.");

            switch (effectType)
            {
                case UnlockEffectType.StartingGold:
                    if (magnitude < 1) report.Error(this, "StartingGold needs a Magnitude of at least 1.");
                    break;
                case UnlockEffectType.AddBoonToPool:
                    report.CheckReference(this, "Boon", boon);
                    break;
                case UnlockEffectType.AddPatronToPool:
                    report.CheckReference(this, "Patron", patron);
                    break;
            }
        }
    }
}
