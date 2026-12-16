namespace HollowExchange.Data
{
    /// <summary>
    /// How a clue found by inspection looks on the gear in the 3D inspection view. Presentation only: the rules never
    /// read it. New values go at the end so saved assets keep their meaning.
    /// </summary>
    public enum ClueMark
    {
        Stain = 0,
        Pits = 1,
        Cracks = 2,
        Dust = 3,
        Scorch = 4,
        Frost = 5,
        Bites = 6,
        Droppings = 7,
        Mould = 8,
        Scuff = 9,
        Dent = 10,
        Patch = 11,
        Stamp = 12,
    }
}
