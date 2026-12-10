using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// On the player: each frame selects the nearest usable interactable in range (InteractionSelector), keeps it
    /// highlighted, draws its prompt ("E: Talk to patron") and uses it when Interact is pressed. The message it
    /// returns is shown for a few seconds.
    /// </summary>
    public sealed class InteractionDriver : MonoBehaviour
    {
        [SerializeField] ShopInput input;
        [SerializeField] float range = 2f;
        [SerializeField] float messageSeconds = 4f;

        readonly List<IInteractable> interactables = new List<IInteractable>();
        IInteractable current;
        string message = string.Empty;
        float messageUntil;

        /// <summary>The interactable that Interact would use now, or null.</summary>
        public IInteractable Current => current;

        /// <summary>Adds an interactable created at runtime (scene ones are found at Start).</summary>
        public void Register(IInteractable interactable)
        {
            if (interactable != null && !interactables.Contains(interactable)) interactables.Add(interactable);
        }

        /// <summary>Removes an interactable that is about to be destroyed.</summary>
        public void Unregister(IInteractable interactable)
        {
            interactables.Remove(interactable);
            if (current != interactable) return;
            current = null;
        }

        void Awake()
        {
            if (input == null) input = GetComponent<ShopInput>();
        }

        void OnEnable()
        {
            if (input != null) input.OnInteract += HandleInteract;
        }

        void OnDisable()
        {
            if (input != null) input.OnInteract -= HandleInteract;
        }

        void Start()
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.InstanceID))
                if (behaviour is IInteractable interactable) Register(interactable);
        }

        void Update()
        {
            var next = InteractionSelector.Select(transform.position, interactables, range);
            if (next == current) return;
            current?.SetHighlighted(false);
            current = next;
            current?.SetHighlighted(true);
        }

        void HandleInteract()
        {
            if (current == null || !current.IsInteractable) return;
            message = current.Interact();
            messageUntil = Time.time + messageSeconds;
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float width = 420f;
            float x = (Screen.width - width) * 0.5f;

            if (current != null)
                GUI.Box(new Rect(x, Screen.height - 70f, width, 32f), "E: " + current.Prompt, style);

            if (Time.time < messageUntil && !string.IsNullOrEmpty(message))
                GUI.Box(new Rect(x, Screen.height - 120f, width, 44f), message, style);
        }
    }
}
