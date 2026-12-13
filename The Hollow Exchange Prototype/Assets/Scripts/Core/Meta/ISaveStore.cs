namespace HollowExchange.Core
{
    /// <summary>Where the profile's JSON text is kept. Implementations never throw; they report failure with false.</summary>
    public interface ISaveStore
    {
        /// <summary>Reads the saved text. False if there is nothing saved or it could not be read.</summary>
        bool TryRead(out string text);

        /// <summary>Replaces the saved text. False if it could not be written.</summary>
        bool TryWrite(string text);
    }
}
