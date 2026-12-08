using System.Linq;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// Base for all content definitions. Every definition has a stable string Id (used in save files)
    /// and a player-facing DisplayName.
    /// </summary>
    public abstract class DefinitionBase : ScriptableObject
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = string.Empty;

        /// <summary>Stable identifier. Unique within each definition type. Never change it once saves exist.</summary>
        public string Id => id;

        public string DisplayName => displayName;

        internal void SetIdentity(string newId, string newDisplayName)
        {
            id = newId;
            displayName = newDisplayName;
        }

        public virtual void Validate(ValidationReport report)
        {
            if (string.IsNullOrWhiteSpace(id)) report.Error(this, "Id is empty.");
            else if (id.Any(char.IsWhiteSpace)) report.Error(this, "Id '" + id + "' contains whitespace.");

            if (string.IsNullOrWhiteSpace(displayName)) report.Warning(this, "DisplayName is empty.");
        }
    }
}
