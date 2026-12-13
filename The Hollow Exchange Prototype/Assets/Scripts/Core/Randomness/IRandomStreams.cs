namespace HollowExchange.Core
{
    /// <summary>Gives each system its own random stream. Tests supply a stub; a run uses SeededRandomStreams.</summary>
    public interface IRandomStreams
    {
        /// <summary>The stream for a purpose. The same object is returned every time, so the sequence continues.</summary>
        IRandomSource Get(RandomPurpose purpose);
    }
}
