using System;

namespace HollowExchange.Core
{
    /// <summary>The shop's reputation. Starts at 0 by default and can go negative. Plain C#.</summary>
    public sealed class Reputation
    {
        public Reputation(int startingValue = 0)
        {
            Value = startingValue;
        }

        public int Value { get; private set; }

        /// <summary>Raised with the new value whenever reputation changes.</summary>
        public event Action<int> OnReputationChanged;

        /// <summary>Adds the change (positive or negative), staying within the int range. A change of 0 does nothing.</summary>
        public int Change(int delta)
        {
            if (delta == 0) return Value;

            long updated = (long)Value + delta;
            Value = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, updated));
            OnReputationChanged?.Invoke(Value);
            return Value;
        }
    }
}
