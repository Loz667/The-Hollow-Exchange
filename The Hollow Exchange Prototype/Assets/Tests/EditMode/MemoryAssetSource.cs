using System.Collections.Generic;
using UnityEngine;
using HollowExchange.EditorTools;
using Object = UnityEngine.Object;

namespace HollowExchange.Tests
{
    /// <summary>In-memory stand-in for the asset database. Like the real one, asking again returns the same object.</summary>
    public sealed class MemoryAssetSource : ISeedAssetSource
    {
        readonly Dictionary<string, ScriptableObject> assets = new Dictionary<string, ScriptableObject>();

        public T Obtain<T>(string folder, string name) where T : ScriptableObject
        {
            string key = folder + "/" + name;
            if (assets.TryGetValue(key, out var existing)) return (T)existing;

            var created = ScriptableObject.CreateInstance<T>();
            assets[key] = created;
            return created;
        }

        public void DestroyAll()
        {
            foreach (var asset in assets.Values) Object.DestroyImmediate(asset);
            assets.Clear();
        }
    }
}
