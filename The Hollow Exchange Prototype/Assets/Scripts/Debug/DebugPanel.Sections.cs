using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.DebugHarness
{
    // The part of the debug panel that draws the buttons for each game state.
    public partial class DebugPanel
    {
        void DrawStatePanel()
        {
            switch (session.StateMachine.Current)
            {
                case GameState.Boot: GUILayout.Label("Booting..."); break;
                case GameState.ShopIdle: DrawShopIdle(); break;
                case GameState.CustomerArrived: DrawCustomerArrived(); break;
                case GameState.Investigating: DrawInvestigating(); break;
                case GameState.Crafting: DrawCrafting(); break;
                case GameState.Delivery: DrawDelivery(); break;
                case GameState.RavenReport: DrawRavenReport(); break;
                case GameState.NightSummary: DrawNightSummary(); break;
            }
        }

        void DrawShopIdle()
        {
            var next = commissions.NextCommission;
            GUILayout.Label(next != null
                ? "Next customer: " + next.CustomerName + " (" + next.DisplayName + ")"
                : "No customers are waiting.");

            GUI.enabled = commissions.CanCallNextCustomer;
            if (GUILayout.Button("Call next customer")) Run(commissions.CallNextCustomer);
            GUI.enabled = true;
        }

        void DrawCustomerArrived()
        {
            var commission = session.CurrentCommission;
            if (commission != null)
            {
                GUILayout.Label(commission.CustomerName + " says:");
                GUILayout.Label(commission.ProblemText);
            }
            if (GUILayout.Button("Accept commission")) Run(commissions.Accept);
        }

        void DrawInvestigating()
        {
            var commission = session.CurrentCommission;

            GUILayout.Label("Evidence you can find here (stands in for inspection and dialogue):");
            if (commission != null)
            {
                foreach (var evidence in commission.AvailableEvidence)
                {
                    if (evidence == null) continue;
                    var e = evidence;
                    var status = session.Knowledge.GetStatus(e);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label(e.DisplayName + (e.IsOptional ? " (optional)" : "") + " - " + status, GUILayout.Width(360));
                    if (status == EvidenceStatus.Unknown && GUILayout.Button("Collect"))
                        Queue(() => session.Knowledge.CollectEvidence(e, EvidenceStatus.Confirmed));
                    if (status == EvidenceStatus.Unknown && GUILayout.Button("Suspect"))
                        Queue(() => session.Knowledge.CollectEvidence(e, EvidenceStatus.Suspected));
                    if (status == EvidenceStatus.Suspected && GUILayout.Button("Confirm"))
                        Queue(() => session.Knowledge.CollectEvidence(e, EvidenceStatus.Confirmed));
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(6);
            GUILayout.Label("Link evidence (tick two or more, then link):");
            foreach (var evidence in session.Knowledge.GetEvidence())
            {
                bool selected = selectedForLink.Contains(evidence);
                bool now = GUILayout.Toggle(selected, evidence.DisplayName + " (" + session.Knowledge.GetStatus(evidence) + ")");
                if (now && !selected) selectedForLink.Add(evidence);
                else if (!now && selected) selectedForLink.Remove(evidence);
            }

            GUI.enabled = selectedForLink.Count >= 2;
            if (GUILayout.Button("Link selected (" + selectedForLink.Count + ")"))
            {
                var chosen = new List<EvidenceDefinition>(selectedForLink);
                Queue(() =>
                {
                    var result = session.Knowledge.LinkEvidence(chosen);
                    lastMessage = result.Message;
                    selectedForLink.Clear();
                });
            }
            GUI.enabled = true;

            GUILayout.Space(6);
            if (GUILayout.Button("Done investigating: go to crafting")) Run(commissions.BeginCrafting);
        }

        void DrawCrafting()
        {
            GUILayout.Label("Supplier:");
            foreach (var ingredient in session.Supplier.Catalogue)
            {
                var item = ingredient;
                GUILayout.BeginHorizontal();
                GUILayout.Label(item.DisplayName + " - " + session.Supplier.GetUnitPrice(item) + " gold - owned "
                    + session.Inventory.Count(item), GUILayout.Width(360));
                if (GUILayout.Button("Buy 1"))
                    Queue(() =>
                    {
                        var result = session.Supplier.Buy(item, 1);
                        lastMessage = result.Success ? string.Empty : result.Message;
                    });
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.Label("Recipes:");
            foreach (var availability in session.Crafting.GetAvailableRecipes())
            {
                var recipe = availability.Recipe;
                GUILayout.BeginHorizontal();
                GUILayout.Label(recipe.DisplayName + " [" + availability.Status + "] cost " + availability.Cost
                    + DescribeBlocker(availability), GUILayout.Width(520));
                GUI.enabled = availability.Status == RecipeStatus.Available;
                if (GUILayout.Button("Craft"))
                    Queue(() => lastMessage = session.Crafting.Craft(recipe).Message);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            if (GUILayout.Button("Back to investigating")) Run(commissions.ReturnToInvestigation);

            GUI.enabled = commissions.CanDeliver;
            if (GUILayout.Button("Deliver the crafted item")) Run(commissions.Deliver);
            GUI.enabled = true;
        }

        static string DescribeBlocker(RecipeAvailability availability)
        {
            if (availability.Status == RecipeStatus.Locked && availability.MissingInsight != null)
                return " - needs insight: " + availability.MissingInsight.DisplayName;

            if (availability.Status == RecipeStatus.MissingIngredients && availability.MissingIngredients.Count > 0)
            {
                var parts = new List<string>();
                foreach (var missing in availability.MissingIngredients)
                    parts.Add(missing.Count + "x " + missing.Ingredient.DisplayName);
                return " - missing: " + string.Join(", ", parts);
            }
            return string.Empty;
        }

        void DrawDelivery()
        {
            GUILayout.Label("The item has been handed over. The raven will bring word in the morning.");
            if (GUILayout.Button("Wait for the raven")) Run(commissions.ReceiveRavenReport);
        }

        void DrawRavenReport()
        {
            GUILayout.Label(DebugSummary.DescribeReport(commissions.LastReport));
            if (GUILayout.Button("Complete the commission")) Run(commissions.Complete);
        }

        void DrawNightSummary()
        {
            GUILayout.Label("Completed commissions: " + commissions.Completed.Count);
            if (commissions.IsRunComplete)
            {
                GUILayout.Label("Run complete. That was the final night.");
                return;
            }
            if (GUILayout.Button("Start the next night")) Run(commissions.StartNextNight);
        }
    }
}
