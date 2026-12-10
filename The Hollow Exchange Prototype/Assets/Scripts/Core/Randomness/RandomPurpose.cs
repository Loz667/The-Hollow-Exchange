namespace HollowExchange.Core
{
    /// <summary>
    /// The separate random streams of a run. Each system draws only from its own stream, so changing how
    /// much one system uses randomness does not change what the others get. Values are explicit and must not be
    /// reordered, because they feed the seed derivation.
    /// </summary>
    public enum RandomPurpose
    {
        PatronDraw = 0,
        EvidenceGeneration = 1,
        Supplier = 2,
        Boons = 3,
        DescentVariance = 4
    }
}
