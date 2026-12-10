namespace HollowExchange.Core
{
    /// <summary>What ProfileService.Load found.</summary>
    public enum ProfileLoadStatus
    {
        /// <summary>A saved profile was read.</summary>
        Loaded,

        /// <summary>Nothing was saved yet (or it could not be read); a fresh profile is used.</summary>
        NotFound,

        /// <summary>The saved text was not a valid profile; a fresh profile is used and the old text is left alone until the next save.</summary>
        Corrupt
    }
}
