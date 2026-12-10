using System;
using System.IO;
using UnityEngine;

namespace HollowExchange.Core
{
    /// <summary>
    /// Keeps the profile in a file, by default profile.json in Application.persistentDataPath. Writes go to a
    /// temporary file first and then replace the old one, so a failed write never leaves a half-written profile.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        public const string DefaultFileName = "profile.json";

        /// <summary>Uses profile.json in Application.persistentDataPath.</summary>
        public FileSaveStore() : this(Path.Combine(Application.persistentDataPath, DefaultFileName))
        {
        }

        public FileSaveStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A file path is required.", nameof(path));
            FilePath = path;
        }

        public string FilePath { get; }

        public bool TryRead(out string text)
        {
            text = null;
            try
            {
                if (!File.Exists(FilePath)) return false;
                text = File.ReadAllText(FilePath);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public bool TryWrite(string text)
        {
            string temp = FilePath + ".tmp";
            try
            {
                string folder = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

                File.WriteAllText(temp, text ?? string.Empty);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
