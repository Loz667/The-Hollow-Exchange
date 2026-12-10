using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// A label evidence and items can carry (e.g. Chemical, Resonance, Blue, Reactive).
    /// Tags are assets, not enum values or strings, so new tags need no code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Tag")]
    public sealed class TagDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;

        public string Description => description;

        internal void Setup(string id, string displayName, string text = "")
        {
            SetIdentity(id, displayName);
            description = text;
        }
    }
}
