using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The crafting bench: opening it starts crafting (Investigating to Crafting). Lists every recipe with its
    /// status, what is missing and what that costs tonight, with a Craft button; shows the item once crafted.
    /// </summary>
    public sealed class BenchPanel : ShopPanel
    {
        ShopFlow flow;

        protected override string Title => "Crafting bench";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
        }

        public override bool CanOpen => flow != null && flow.CanUseBench;

        protected override void OnOpened() => Message = flow.OpenBench();

        protected override void DrawContents()
        {
            var session = Session;
            Text("Gold: " + session.Economy.Gold + "    You have: " + ShopText.Amounts(session.Inventory.GetAll()));

            Heading("Recipes");
            foreach (var availability in session.Crafter.GetAvailableRecipes())
            {
                var recipe = availability.Recipe;
                string line = recipe.DisplayName + ": " + ShopText.Amounts(recipe.RequiredIngredients) + " - " + availability.Status;
                if (availability.Status == RecipeStatus.Locked && availability.MissingInsight != null)
                    line += " (needs the " + availability.MissingInsight.DisplayName + " insight)";
                else if (availability.Missing.Count > 0)
                {
                    var cost = session.Crafter.PreviewCost(recipe);
                    line += " (missing " + ShopText.Amounts(availability.Missing) +
                            (cost.CanBuyMissing ? ", " + cost.CostToBuy + " gold at the shelf)" : ", not all stocked tonight)");
                }

                GUILayout.BeginHorizontal();
                Text(line);
                GUI.enabled = availability.Status == RecipeStatus.Available && session.CraftedItem == null &&
                              session.CurrentState == GameState.Crafting;
                if (GUILayout.Button("Craft", GUILayout.Width(70f))) Message = flow.Craft(recipe);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }

            var item = session.CraftedItem;
            if (item == null) return;
            Heading("On the bench");
            Text(item.Recipe.DisplayName + " (" + ShopText.Stats(item) + "). Take the patron to the door to send them.");
        }

        protected override void DrawButtons()
        {
            if (!GUILayout.Button("Back to the clues")) return;
            Message = flow.LeaveBench();
            Close();
        }
    }
}
