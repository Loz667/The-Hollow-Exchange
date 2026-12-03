using UnityEditor;
using UnityEngine;

namespace HollowExchange.EditorTools
{
    /// <summary>Loads the asset at folder/name.asset, or creates it. Existing assets are reused so rebuilding is safe.</summary>
    public sealed class DatabaseAssetSource : ISeedAssetSource
    {
        public T Obtain<T>(string folder, string name) where T : ScriptableObject
        {
            EnsureFolder(folder);
            string path = folder + "/" + name + ".asset";

            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
