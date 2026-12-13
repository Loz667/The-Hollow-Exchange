using System;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The shop's steps after the investigation: buying, the bench, sending, the report, the boon and the night's
    /// end. Plain C#: it calls RunSession steps and services only (no rules of its own) and turns each result into
    /// a one-line message. The session is read through a provider because runs are replaced.
    /// </summary>
    public sealed class ShopFlow
    {
        public const string NoRun = "No run is in progress.";
        public const string SupplierClosed = "The supplier only trades while a patron is in the shop.";
        public const string NothingToSend = "Craft an item at the bench before sending the patron.";

        readonly Func<RunSession> sessionProvider;

        public ShopFlow(Func<RunSession> sessionProvider)
        {
            this.sessionProvider = sessionProvider ?? throw new ArgumentNullException(nameof(sessionProvider));
        }

        RunSession Session => sessionProvider();

        bool InState(GameState state) => Session != null && Session.CurrentState == state;

        // ---------- supplier ----------

        /// <summary>True while the supplier trades (Investigating or Crafting).</summary>
        public bool IsShopping => InState(GameState.Investigating) || InState(GameState.Crafting);

        /// <summary>Buys one of an ingredient from tonight's stock.</summary>
        public string Buy(IngredientDefinition ingredient)
        {
            if (Session == null) return NoRun;
            if (!IsShopping) return SupplierClosed;
            Session.Supplier.TryGetPrice(ingredient, out int price);
            var result = Session.Supplier.Buy(ingredient, 1);
            return result.Success ? "Bought 1 " + ingredient.DisplayName + " for " + price + " gold." : result.Message;
        }

        // ---------- bench ----------

        /// <summary>True while the bench can be used (Investigating moves to Crafting when it opens).</summary>
        public bool CanUseBench => IsShopping;

        /// <summary>Starts crafting if the shop is still investigating. Returns an empty string if already crafting.</summary>
        public string OpenBench()
        {
            if (Session == null) return NoRun;
            if (InState(GameState.Crafting)) return string.Empty;
            return Session.GoToCrafting().Message;
        }

        /// <summary>Goes back to the clues (Crafting to Investigating).</summary>
        public string LeaveBench() => Session == null ? NoRun : Session.BackToInvestigating().Message;

        public string Craft(RecipeDefinition recipe) => Session == null ? NoRun : Session.Craft(recipe).Message;

        // ---------- door ----------

        /// <summary>True once tonight's item is crafted and the patron can be sent.</summary>
        public bool CanSend => InState(GameState.Crafting) && Session.CraftedItem != null;

        /// <summary>Sends the patron into the Hollow with tonight's item (moves to RavenReport).</summary>
        public string Send()
        {
            if (Session == null) return NoRun;
            if (!CanSend) return NothingToSend;
            string patron = Session.Encounter.Patron.Template.DisplayName;
            string item = Session.CraftedItem.Recipe.DisplayName;
            var result = Session.Send();
            return result.Success ? patron + " heads into the Hollow with the " + item + "." : result.Message;
        }

        // ---------- raven ----------

        /// <summary>Tonight's report while it is being read or the boon is being chosen, otherwise null.</summary>
        public RavenReport Report =>
            InState(GameState.RavenReport) || InState(GameState.BoonPick) ? Session.Descent.LastReport : null;

        public bool IsReadingReport => InState(GameState.RavenReport);

        /// <summary>Moves from the report to the boon choice.</summary>
        public string ContinueFromReport() => Session == null ? NoRun : Session.GoToBoonPick().Message;

        // ---------- boon and night end ----------

        public bool IsChoosingBoon => InState(GameState.BoonPick);

        /// <summary>Takes an offered boon, then ends the night. A refused pick changes nothing.</summary>
        public string PickBoon(BoonDefinition boon)
        {
            if (Session == null) return NoRun;
            var pick = Session.Boons.Pick(boon);
            if (!pick.Success) return pick.Message;
            var end = Session.EndNight();
            return end.Success ? pick.Message : pick.Message + " " + end.Message;
        }

        /// <summary>Ends the night without taking a boon.</summary>
        public string SkipBoon() => Session == null ? NoRun : Session.EndNight().Message;

        public bool IsNightOver => InState(GameState.NightEnd);

        /// <summary>Starts the next night, or moves to the run's end if the run is over.</summary>
        public string Continue()
        {
            if (Session == null) return NoRun;
            return Session.IsRunOver ? Session.FinishRun().Message : Session.NextNight().Message;
        }
    }
}
