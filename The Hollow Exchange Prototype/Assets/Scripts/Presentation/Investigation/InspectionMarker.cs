using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// A small glowing cube on the patron's gear standing for one inspection clue. It glows while the clue can be
    /// found and goes dark once it is in the notebook. Created by GearDisplay.
    /// </summary>
    public sealed class InspectionMarker : MonoBehaviour, IInteractable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissiveColor");

        static readonly Color Glow = new Color(0.4f, 0.95f, 1f);
        static readonly Color Dark = new Color(0.15f, 0.15f, 0.18f);
        static readonly Color Highlight = new Color(1f, 0.95f, 0.5f);

        EvidenceDefinition evidence;
        ShopInvestigation investigation;
        Renderer cubeRenderer;
        MaterialPropertyBlock block;
        bool highlighted;

        public EvidenceDefinition Evidence => evidence;

        public void Init(EvidenceDefinition clue, ShopInvestigation shopInvestigation)
        {
            evidence = clue;
            investigation = shopInvestigation;
            cubeRenderer = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            Refresh();
        }

        public Vector3 InteractionPoint => transform.position;

        public bool IsInteractable => investigation != null && investigation.IsInspectable(evidence);

        public string Prompt => "Inspect the gear";

        public string Interact() => investigation.Inspect(evidence);

        public void SetHighlighted(bool value)
        {
            highlighted = value;
            Refresh();
        }

        void Update() => Refresh();

        void Refresh()
        {
            if (cubeRenderer == null) return;
            Color color = highlighted ? Highlight : IsInteractable ? Glow : Dark;
            cubeRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionId, IsInteractable || highlighted ? color * 2f : Color.black);
            cubeRenderer.SetPropertyBlock(block);
        }
    }
}
