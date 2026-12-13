namespace HollowExchange.Core
{
    /// <summary>
    /// The only way game code gets random numbers. Inject it so tests can use fixed values and runs can be replayed.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns an integer from minInclusive up to, but not including, maxExclusive.</summary>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary>Returns a float from 0 up to, but not including, 1.</summary>
        float NextFloat();
    }
}
