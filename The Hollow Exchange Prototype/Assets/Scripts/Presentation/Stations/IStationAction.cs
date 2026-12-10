namespace HollowExchange.Presentation
{
    /// <summary>
    /// What a station does when used. Put a component implementing this next to a Station to replace its
    /// placeholder message; the station then needs both its game state (StationAvailability) and CanUse.
    /// </summary>
    public interface IStationAction
    {
        /// <summary>False when the action has nothing to act on (for example no patron at the counter).</summary>
        bool CanUse { get; }

        /// <summary>Does the action and returns a one-line message for the player.</summary>
        string Use();
    }
}
