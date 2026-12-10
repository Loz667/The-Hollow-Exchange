using System;

namespace HollowExchange.Core
{
    /// <summary>IRandomSource backed by System.Random with a fixed seed.</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        const float LargestFloatBelowOne = 0.99999994f;

        readonly Random random;

        public SystemRandomSource(int seed)
        {
            random = new Random(seed);
        }

        /// <summary>Like System.Random.Next(min, max): throws ArgumentOutOfRangeException if max is below min.</summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            return random.Next(minInclusive, maxExclusive);
        }

        public float NextFloat()
        {
            // Converting a double just below 1 to float can round up to exactly 1, so guard it.
            float value = (float)random.NextDouble();
            return value >= 1f ? LargestFloatBelowOne : value;
        }
    }
}
