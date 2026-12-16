using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>An ingredient laid out on the work surface. Clicking it in the bench view puts it back.</summary>
    public sealed class BenchTrayItem : MonoBehaviour
    {
        public IngredientDefinition Ingredient { get; set; }
    }
}
