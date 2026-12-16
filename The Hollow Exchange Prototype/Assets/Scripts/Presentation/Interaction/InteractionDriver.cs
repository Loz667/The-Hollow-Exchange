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
        [SerializeField] float messageSeconds = 7f;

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
            if (ShopPanel.TakesInteract) return;
            if (current == null || !current.IsInteractable) return;
            message = current.Interact();
            messageUntil = Time.time + messageSeconds;
        }

        void OnGUI()
        {
            if (ShopPanel.AnyOpen) return;
            var matrix = ShopGui.Begin();
            var style = new GUIStyle(GUI.skin.box) { fontSize = ShopGui.BodySize, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            const float promptWidth = 520f;
            const float messageWidth = 1100f;

            if (current != null)
                GUI.Box(new Rect((ShopGui.Width - promptWidth) * 0.5f, ShopGui.Height - 90f, promptWidth, 50f), "E: " + current.Prompt, style);

            if (Time.time < messageUntil && !string.IsNullOrEmpty(message))
            {
                float height = style.CalcHeight(new GUIContent(message), messageWidth) + 16f;
                GUI.Box(new Rect((ShopGui.Width - messageWidth) * 0.5f, ShopGui.Height - 110f - height, messageWidth, height), message, style);
            }
            ShopGui.End(matrix);
        }
    }
}
