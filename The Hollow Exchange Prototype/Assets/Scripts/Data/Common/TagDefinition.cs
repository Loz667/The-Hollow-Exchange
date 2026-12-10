using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// A label evidence and items can carry (e.g. Chemical, Resonance, Blue, Reactive).
    /// Tags are assets, not enum values or strings, so new tags need no code changes.
    /// The colour is presentation only: crafted items are tinted by their tags' colours.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Tag")]
    public sealed class TagDefinition : DefinitionBase
    {
        /// <summary>The colour a tag has until one is chosen.</summary>
        public static readonly Color DefaultColor = new Color(0.6f, 0.6f, 0.6f);

        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private Color color = DefaultColor;

        public string Description => description;

        public Color Color => color;

        internal void Setup(string id, string displayName, string text = "")
        {
            SetIdentity(id, displayName);
            description = text;
        }

        internal void SetColor(Color value) => color = value;
    }
}
