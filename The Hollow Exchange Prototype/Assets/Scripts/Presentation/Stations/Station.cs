using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// A shop station. It is usable only in the game states StationAvailability allows. In Phase 13 using it only
    /// returns a placeholder message; Phases 14 to 16 give each station its panel. Highlighting tints its renderer.
    /// </summary>
    public sealed class Station : MonoBehaviour, IInteractable
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] StationKind kind;
        [SerializeField] string displayName = "Station";
        [SerializeField] string prompt = "Use";
        [SerializeField, TextArea] string placeholderMessage = "Coming in a later phase.";
        [SerializeField] GameManager game;
        [SerializeField] Renderer highlightRenderer;
        [SerializeField] Color highlightTint = new Color(1f, 0.92f, 0.5f);
        [SerializeField] Vector3 interactionOffset;

        MaterialPropertyBlock block;
        Color baseColor = Color.white;
        IStationAction action;

        public StationKind Kind => kind;
        public string DisplayName => displayName;
        public bool IsHighlighted { get; private set; }

        public Vector3 InteractionPoint => transform.position + interactionOffset;

        public bool IsInteractable => game != null && game.StateMachine != null &&
                                      StationAvailability.IsAvailable(kind, game.StateMachine.Current) &&
                                      (action == null || action.CanUse);

        public string Prompt => prompt;

        /// <summary>Sets up a station built in code (the shop scene builder).</summary>
        public void Configure(StationKind stationKind, string name, string action, string message, GameManager manager,
            Renderer target, Vector3 offset)
        {
            kind = stationKind;
            displayName = name;
            prompt = action;
            placeholderMessage = message;
            game = manager;
            highlightRenderer = target;
            interactionOffset = offset;
        }

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (highlightRenderer == null) highlightRenderer = GetComponentInChildren<Renderer>();
            if (highlightRenderer != null && highlightRenderer.sharedMaterial != null &&
                highlightRenderer.sharedMaterial.HasProperty(BaseColor))
                baseColor = highlightRenderer.sharedMaterial.GetColor(BaseColor);
            block = new MaterialPropertyBlock();
            action = GetComponent<IStationAction>();
        }

        /// <summary>Runs the station's action, or returns its placeholder message if it has none yet.</summary>
        public string Interact() => action != null ? action.Use() : displayName + ": " + placeholderMessage;

        public void SetHighlighted(bool highlighted)
        {
            IsHighlighted = highlighted;
            if (highlightRenderer == null) return;
            highlightRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColor, highlighted ? Color.Lerp(baseColor, highlightTint, 0.6f) : baseColor);
            highlightRenderer.SetPropertyBlock(block);
        }
    }
}
