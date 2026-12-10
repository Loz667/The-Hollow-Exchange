using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>
    /// One independent, repeatable random stream per RandomPurpose, all derived from a single run seed.
    /// The same seed always gives the same streams.
    /// </summary>
    public sealed class SeededRandomStreams : IRandomStreams
    {
        readonly Dictionary<RandomPurpose, IRandomSource> streams = new Dictionary<RandomPurpose, IRandomSource>();

        public SeededRandomStreams(int seed)
        {
            Seed = seed;
        }

        public int Seed { get; }

        public IRandomSource Get(RandomPurpose purpose)
        {
            if (!Enum.IsDefined(typeof(RandomPurpose), purpose))
                throw new ArgumentOutOfRangeException(nameof(purpose), "Unknown random purpose.");

            if (!streams.TryGetValue(purpose, out var stream))
            {
                stream = new SystemRandomSource(DeriveSeed(Seed, purpose));
                streams[purpose] = stream;
            }
            return stream;
        }

        /// <summary>
        /// Mixes the run seed and the purpose into a stream seed (SplitMix64). Deterministic on every platform.
        /// Do not change it: doing so changes every seed's runs.
        /// </summary>
        public static int DeriveSeed(int runSeed, RandomPurpose purpose)
        {
            unchecked
            {
                ulong z = (ulong)(uint)runSeed + (ulong)((int)purpose + 1) * 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return (int)(z & 0x7FFFFFFFUL);
            }
        }
    }
}
