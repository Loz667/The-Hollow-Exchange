using System;

namespace HollowExchange.Core
{
    /// <summary>
    /// Every boon and unlock effect that changes how a run plays, collected in one place. Other systems read
    /// these values and never need to know which boon or unlock produced them. Changes come only from Core.
    /// </summary>
    public sealed class RunModifiers
    {
        /// <summary>Percentage taken off supplier prices, from 0 to 100.</summary>
        public int SupplierDiscountPercent { get; private set; }

        /// <summary>Extra knowledge bonus, added to the run's base KnowledgeBonus on cause rooms. Never below 0.</summary>
        public int KnowledgeBonus { get; private set; }

        /// <summary>Extra Resolve given to every patron. Never below 0.</summary>
        public int PatronResolve { get; private set; }

        /// <summary>Raised after any value actually changes.</summary>
        public event Action OnChanged;

        internal void AddSupplierDiscountPercent(int amount)
        {
            Apply(SupplierDiscountPercent, amount, 100, v => SupplierDiscountPercent = v);
        }

        internal void AddKnowledgeBonus(int amount)
        {
            Apply(KnowledgeBonus, amount, int.MaxValue, v => KnowledgeBonus = v);
        }

        internal void AddPatronResolve(int amount)
        {
            Apply(PatronResolve, amount, int.MaxValue, v => PatronResolve = v);
        }

        void Apply(int current, int amount, int max, Action<int> set)
        {
            long updated = Math.Max(0L, Math.Min((long)max, (long)current + amount));
            if (updated == current) return;

            set((int)updated);
            OnChanged?.Invoke();
        }
    }
}
