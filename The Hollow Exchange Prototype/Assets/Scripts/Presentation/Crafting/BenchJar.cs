using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>A jar or bin of one ingredient on the bench's back edge. Clicking it in the bench view lays one out.</summary>
    public sealed class BenchJar : MonoBehaviour
    {
        public IngredientDefinition Ingredient { get; set; }

        /// <summary>The coloured contents, scaled to how much the shop holds.</summary>
        public Transform Contents { get; set; }

        /// <summary>Where the label is drawn.</summary>
        public Vector3 LabelPoint => transform.position + Vector3.up * 0.17f;
    }
}
