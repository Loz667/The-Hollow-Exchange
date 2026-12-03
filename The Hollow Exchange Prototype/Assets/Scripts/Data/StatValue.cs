using System;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>A stat and an integer amount, e.g. Durability 40.</summary>
    [Serializable]
    public struct StatValue
    {
        [SerializeField] private StatType stat;
        [SerializeField] private int value;

        public StatValue(StatType stat, int value)
        {
            this.stat = stat;
            this.value = value;
        }

        public StatType Stat => stat;
        public int Value => value;
    }
}
