using System;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>How much a commission cares about a stat when scoring an item.</summary>
    [Serializable]
    public struct StatWeight
    {
        [SerializeField] private StatType stat;
        [SerializeField] private float weight;

        public StatWeight(StatType stat, float weight)
        {
            this.stat = stat;
            this.weight = weight;
        }

        public StatType Stat => stat;
        public float Weight => weight;
    }
}
