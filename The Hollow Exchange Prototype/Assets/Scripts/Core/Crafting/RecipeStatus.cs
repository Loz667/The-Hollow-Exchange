namespace HollowExchange.Core
{
    /// <summary>Whether a recipe can be crafted right now. Locked takes priority over MissingIngredients.</summary>
    public enum RecipeStatus
    {
        /// <summary>Unlocked, and the inventory holds every ingredient.</summary>
        Available,

        /// <summary>Its UnlockInsight has not been unlocked this run.</summary>
        Locked,

        /// <summary>Unlocked, but the inventory is short of at least one ingredient.</summary>
        MissingIngredients
    }
}
