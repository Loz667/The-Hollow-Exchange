using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>The supplier shelf: tonight's stock with prices, your gold and inventory, and Buy buttons (ShopFlow.Buy).</summary>
    public sealed class SupplierPanel : ShopPanel
    {
        ShopFlow flow;

        protected override string Title => "Supplier";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
        }

        public override bool CanOpen => flow != null && flow.IsShopping;

        protected override void DrawContents()
        {
            var session = Session;
            Text("Gold: " + session.Economy.Gold + "    You have: " + ShopText.Amounts(session.Inventory.GetAll()));
            Heading("Tonight's stock");
            foreach (var offer in session.Supplier.Offers)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(offer.Ingredient.DisplayName + " - " + offer.UnitPrice + " gold (" + offer.PriceMultiplierPercent + "%)");
                GUI.enabled = session.Economy.CanAfford(offer.UnitPrice);
                if (GUILayout.Button("Buy 1", GUILayout.Width(80f))) Message = flow.Buy(offer.Ingredient);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }
    }
}
