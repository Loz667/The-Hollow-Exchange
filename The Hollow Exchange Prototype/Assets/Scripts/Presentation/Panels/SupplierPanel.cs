using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The vendor: the raw ingredients it always stocks, with tonight's prices, your gold and stores, and Buy buttons
    /// (ShopFlow.Buy). Refined ingredients are not sold; they are made at the bench.
    /// </summary>
    public sealed class SupplierPanel : ShopPanel
    {
        ShopFlow flow;

        protected override string Title => "Vendor";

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
            Heading("Tonight's prices");
            foreach (var offer in session.Supplier.Offers)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(offer.Ingredient.DisplayName + " - " + offer.UnitPrice + " gold (" + offer.PriceMultiplierPercent + "%)");
                GUI.enabled = session.Economy.CanAfford(offer.UnitPrice);
                if (GUILayout.Button("Buy 1", GUILayout.Width(110f))) Message = flow.Buy(offer.Ingredient);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            Note("Refined ingredients are not sold here: make them at the bench once you know how.");
        }
    }
}
