using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>Shows tonight's crafted item on the bench while it waits to be sent: a slowly turning cube coloured by its tags, with its name above.</summary>
    public sealed class CraftedItemDisplay : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] GameManager game;
        [SerializeField] Transform item;
        [SerializeField] float labelHeight = 0.5f;

        CraftedItem shown;
        Renderer itemRenderer;
        MaterialPropertyBlock block;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            block = new MaterialPropertyBlock();
            if (item == null) return;
            itemRenderer = item.GetComponent<Renderer>();
            item.gameObject.SetActive(false);
        }

        void Update()
        {
            if (item == null) return;
            var crafted = game != null && game.Session != null ? game.Session.CraftedItem : null;
            if (crafted != shown)
            {
                shown = crafted;
                if (crafted != null && itemRenderer != null)
                {
                    itemRenderer.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, ItemColour.Mix(crafted.OutputTags, TagDefinition.DefaultColor));
                    itemRenderer.SetPropertyBlock(block);
                }
            }
            item.gameObject.SetActive(crafted != null);
            if (crafted != null) item.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
        }

        void OnGUI()
        {
            if (shown == null || item == null || !item.gameObject.activeSelf || Camera.main == null) return;
            var matrix = ShopGui.Begin();
            ShopGui.WorldLabel(Camera.main, item.position + Vector3.up * labelHeight, shown.Recipe.DisplayName,
                ShopGui.SceneLabel(ShopGui.BodySize, Color.white));
            ShopGui.End(matrix);
        }
    }
}
