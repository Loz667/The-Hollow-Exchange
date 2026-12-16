using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// One clue modelled on the patron's gear: pits, a stain, cracks, tooth marks and so on (the evidence's
    /// ClueMark), made of small primitives on the gear's surface, with a thin box collider the inspection view's
    /// pointer ray can hit. It glows faintly when the pointer is over it, and stays as it is once found (it is damage
    /// on the gear, not a marker). Built by GearDisplay; holds no rules.
    /// </summary>
    public sealed class ClueDetail : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissiveColor");
        static readonly Color HoverGlow = new Color(1f, 0.85f, 0.4f) * 0.6f;

        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Color> colors = new List<Color>();
        MaterialPropertyBlock block;
        bool hovered;

        public EvidenceDefinition Evidence { get; private set; }

        /// <summary>Lights the detail up while the pointer is over it.</summary>
        public void SetHovered(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            Paint();
        }

        /// <summary>Builds the detail for a clue at a spot on the gear (local to parent).</summary>
        public static ClueDetail Build(Transform parent, EvidenceDefinition evidence, GearSpot spot, Material material, int seed)
        {
            var root = new GameObject("Clue: " + evidence.DisplayName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = spot.Position;
            root.transform.localRotation = Quaternion.FromToRotation(Vector3.up, spot.Normal) *
                                           Quaternion.Euler(0f, seed * 47f % 360f, 0f);

            var detail = root.AddComponent<ClueDetail>();
            detail.Evidence = evidence;
            detail.block = new MaterialPropertyBlock();

            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.012f, 0f);
            collider.size = new Vector3(0.17f, 0.024f, 0.17f);

            var random = new System.Random(seed);
            detail.Shape(evidence.Mark, TagColour(evidence), material, random);
            detail.Paint();
            return detail;
        }

        /// <summary>The first sign's colour for marks that take on what made them (stains, dust); brown otherwise.</summary>
        static Color TagColour(EvidenceDefinition evidence)
        {
            foreach (var tag in evidence.Tags)
                if (tag != null) return Color.Lerp(tag.Color, new Color(0.25f, 0.2f, 0.15f), 0.35f);
            return new Color(0.36f, 0.27f, 0.18f);
        }

        void Shape(ClueMark mark, Color tinted, Material material, System.Random random)
        {
            var dark = new Color(0.08f, 0.07f, 0.06f);
            switch (mark)
            {
                case ClueMark.Pits:
                    Scatter(PrimitiveType.Sphere, 7, 0.06f, new Vector3(0.026f, 0.008f, 0.026f), dark, material, random);
                    break;
                case ClueMark.Stain:
                    Bit(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.13f, 0.002f, 0.1f), 0f, tinted, material);
                    Bit(PrimitiveType.Cylinder, new Vector3(0.05f, 0.001f, 0.04f), new Vector3(0.06f, 0.002f, 0.05f), 0f, tinted, material);
                    break;
                case ClueMark.Cracks:
                    for (int i = 0; i < 4; i++)
                        Bit(PrimitiveType.Cube, new Vector3(-0.06f + i * 0.04f, 0.001f, (i % 2 == 0 ? 1 : -1) * 0.012f),
                            new Vector3(0.05f, 0.004f, 0.005f), i % 2 == 0 ? 35f : -35f, dark, material);
                    break;
                case ClueMark.Dust:
                    Scatter(PrimitiveType.Sphere, 14, 0.07f, new Vector3(0.012f, 0.006f, 0.012f), tinted * 1.3f, material, random);
                    break;
                case ClueMark.Scorch:
                    Bit(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.14f, 0.002f, 0.12f), 0f, new Color(0.1f, 0.06f, 0.04f), material);
                    Scatter(PrimitiveType.Sphere, 3, 0.03f, new Vector3(0.018f, 0.006f, 0.018f), new Color(0.04f, 0.04f, 0.04f), material, random);
                    break;
                case ClueMark.Frost:
                    Bit(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, 0.002f, 0.12f), 0f, new Color(0.85f, 0.93f, 1f), material);
                    Scatter(PrimitiveType.Cube, 6, 0.05f, new Vector3(0.014f, 0.012f, 0.014f), new Color(0.9f, 0.97f, 1f), material, random);
                    break;
                case ClueMark.Bites:
                    for (int i = 0; i < 6; i++)
                        Bit(PrimitiveType.Cube, new Vector3(-0.065f + i * 0.026f, 0.002f, 0f), new Vector3(0.012f, 0.006f, 0.02f), 0f, dark, material);
                    break;
                case ClueMark.Droppings:
                    Scatter(PrimitiveType.Capsule, 5, 0.05f, new Vector3(0.01f, 0.012f, 0.01f), new Color(0.12f, 0.09f, 0.06f), material, random);
                    break;
                case ClueMark.Mould:
                    Scatter(PrimitiveType.Sphere, 6, 0.06f, new Vector3(0.04f, 0.008f, 0.04f), new Color(0.38f, 0.55f, 0.3f), material, random);
                    break;
                case ClueMark.Scuff:
                    Bit(PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 0.002f, 0.035f), 15f, new Color(0.62f, 0.52f, 0.4f), material);
                    break;
                case ClueMark.Dent:
                    Bit(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.08f, 0.006f, 0.06f), 0f, new Color(0.22f, 0.22f, 0.24f), material);
                    break;
                case ClueMark.Patch:
                    Bit(PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.004f, 0.08f), 8f, new Color(0.55f, 0.42f, 0.25f), material);
                    Bit(PrimitiveType.Cube, new Vector3(0f, 0.003f, 0f), new Vector3(0.11f, 0.002f, 0.004f), 8f, dark, material);
                    break;
                case ClueMark.Stamp:
                    Bit(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.05f, 0.002f, 0.05f), 0f, new Color(0.3f, 0.26f, 0.2f), material);
                    Bit(PrimitiveType.Cube, new Vector3(0f, 0.002f, 0f), new Vector3(0.03f, 0.002f, 0.006f), 0f, dark, material);
                    break;
            }
        }

        void Scatter(PrimitiveType type, int count, float radius, Vector3 scale, Color color, Material material, System.Random random)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = Mathf.Sqrt((float)random.NextDouble()) * radius;
                float size = 0.7f + (float)random.NextDouble() * 0.6f;
                Bit(type, new Vector3(Mathf.Cos(angle) * distance, scale.y * 0.3f, Mathf.Sin(angle) * distance), scale * size,
                    (float)random.NextDouble() * 180f, color, material);
            }
        }

        void Bit(PrimitiveType type, Vector3 position, Vector3 scale, float yaw, Color color, Material material)
        {
            var part = GearModelBuilder.Part(type, "Mark", transform, position, scale, new Vector3(0f, yaw, 0f), material, color);
            renderers.Add(part.GetComponent<Renderer>());
            colors.Add(color);
        }

        void Paint()
        {
            if (block == null) return;
            for (int i = 0; i < renderers.Count; i++)
            {
                renderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, hovered ? Color.Lerp(colors[i], new Color(1f, 0.85f, 0.4f), 0.55f) : colors[i]);
                block.SetColor(EmissionId, hovered ? HoverGlow : Color.black);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
