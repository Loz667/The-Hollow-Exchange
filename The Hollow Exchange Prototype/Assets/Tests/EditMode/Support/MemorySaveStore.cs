using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>A save store in memory, so tests never touch real save files. Can be told to refuse writes.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        public string Text { get; set; }
        public bool RefuseWrites { get; set; }
        public int Writes { get; private set; }

        public bool TryRead(out string text)
        {
            text = Text;
            return Text != null;
        }

        public bool TryWrite(string text)
        {
            if (RefuseWrites) return false;
            Text = text;
            Writes++;
            return true;
        }
    }
}
