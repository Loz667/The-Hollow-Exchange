namespace HollowExchange.Data
{
    /// <summary>
    /// The stats ingredients provide and commissions score against.
    /// Adding a new stat means adding one line here; no definition class changes.
    /// Values are explicit so reordering never corrupts serialized assets.
    /// </summary>
    public enum StatType
    {
        Durability = 0,
        ChemicalResistance = 1
    }
}
