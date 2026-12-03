using UnityEngine;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Supplies the ScriptableObject instances the seed builder fills in. The editor menu supplies real
    /// project assets (reusing existing ones, so references and GUIDs survive a rebuild); tests supply
    /// in-memory instances.
    /// </summary>
    public interface ISeedAssetSource
    {
        /// <summary>Returns the object for this folder and name, creating it if it does not exist yet.</summary>
        T Obtain<T>(string folder, string name) where T : ScriptableObject;
    }
}
