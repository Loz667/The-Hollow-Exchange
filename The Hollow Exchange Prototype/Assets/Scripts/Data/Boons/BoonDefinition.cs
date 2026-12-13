using UnityEngine;

namespace HollowExchange.Data
{
    public enum BoonEffectType
    {
        SupplierDiscountPercent = 0,
        KnowledgeBonus = 1,
        PatronResolve = 2,
        GoldNow = 3,
        GrantIngredient = 4
    }

    /// <summary>
    /// A reward picked after a Raven Report. Effects are applied by switching on EffectType;
    /// there are no boon-specific classes. Magnitude is a percentage, a stat bonus, a resolve bonus,
    /// an amount of gold or an ingredient count, depending on the effect.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Boon")]
    public sealed class BoonDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private BoonEffectType effectType;
        [SerializeField] private int magnitude = 1;
        [SerializeField] private IngredientDefinition ingredient;
        [SerializeField] private bool isStackable = true;

        public string Description => description;
        public BoonEffectType EffectType => effectType;
        public int Magnitude => magnitude;

        /// <summary>Only used by GrantIngredient.</summary>
        public IngredientDefinition Ingredient => ingredient;

        /// <summary>If false, the boon is not offered again once taken in a run.</summary>
        public bool IsStackable => isStackable;

        internal void Setup(string id, string displayName, string text, BoonEffectType effect, int amount,
            IngredientDefinition grantedIngredient = null, bool stackable = true)
        {
            SetIdentity(id, displayName);
            description = text;
            effectType = effect;
            magnitude = amount;
            ingredient = grantedIngredient;
            isStackable = stackable;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(description)) report.Warning(this, "Description is empty.");
            if (magnitude < 1) report.Error(this, "Magnitude must be at least 1.");
            if (effectType == BoonEffectType.SupplierDiscountPercent && magnitude > 100)
                report.Error(this, "A discount cannot be more than 100 percent.");

            if (effectType == BoonEffectType.GrantIngredient) report.CheckReference(this, "Ingredient", ingredient);
            else if (ingredient != null) report.Warning(this, "Ingredient is set but only GrantIngredient uses it.");
        }
    }
}
