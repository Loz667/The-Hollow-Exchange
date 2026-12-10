using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>Something the player can walk up to and use. Adding a station means adding a component that implements this.</summary>
    public interface IInteractable
    {
        /// <summary>Where the player must be close to, in world space. Only the horizontal distance counts.</summary>
        Vector3 InteractionPoint { get; }

        /// <summary>False when it cannot be used right now (for example in the wrong game state).</summary>
        bool IsInteractable { get; }

        /// <summary>The action, for the prompt, such as "Talk to patron".</summary>
        string Prompt { get; }

        /// <summary>Uses it and returns a one-line message for the player.</summary>
        string Interact();

        /// <summary>Shows or hides the highlight of the selected interactable.</summary>
        void SetHighlighted(bool highlighted);
    }
}
