using System;
using System.Collections.Generic;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>A random source that returns queued values in order, so tests control every "random" result.</summary>
    public sealed class FixedRandomSource : IRandomSource
    {
        readonly Queue<int> ints;
        readonly Queue<float> floats;

        public FixedRandomSource(IEnumerable<int> intValues = null, IEnumerable<float> floatValues = null)
        {
            ints = new Queue<int>(intValues ?? new int[0]);
            floats = new Queue<float>(floatValues ?? new float[0]);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (ints.Count == 0) throw new InvalidOperationException("FixedRandomSource has no more integers.");
            int value = ints.Dequeue();
            if (value < minInclusive || value >= maxExclusive)
                throw new ArgumentOutOfRangeException(nameof(value), "Queued value " + value + " is outside [" + minInclusive + ", " + maxExclusive + ").");
            return value;
        }

        public float NextFloat()
        {
            if (floats.Count == 0) throw new InvalidOperationException("FixedRandomSource has no more floats.");
            float value = floats.Dequeue();
            if (value < 0f || value >= 1f)
                throw new ArgumentOutOfRangeException(nameof(value), "Queued float " + value + " is outside [0, 1).");
            return value;
        }
    }

    /// <summary>Random streams for tests: set the source for each purpose you use.</summary>
    public sealed class FixedRandomStreams : IRandomStreams
    {
        readonly Dictionary<RandomPurpose, IRandomSource> sources = new Dictionary<RandomPurpose, IRandomSource>();

        public FixedRandomStreams With(RandomPurpose purpose, IRandomSource source)
        {
            sources[purpose] = source;
            return this;
        }

        public IRandomSource Get(RandomPurpose purpose)
        {
            if (!sources.TryGetValue(purpose, out var source))
                throw new InvalidOperationException("No fixed source set for " + purpose + ".");
            return source;
        }
    }
}
