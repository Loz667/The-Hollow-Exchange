namespace HollowExchange.Core
{
    /// <summary>Why the Crafter refused to craft.</summary>
    public enum CraftFailure
    {
        None = 0,

        /// <summary>No recipe was given, or it is not in this run's recipe roster.</summary>
        InvalidRecipe = 1,

        /// <summary>The recipe's UnlockInsight has not been unlocked this run.</summary>
        Locked = 2,

        /// <summary>The selected ingredients are not exactly the recipe's ingredients and counts.</summary>
        WrongIngredients = 3,

        /// <summary>The inventory does not hold enough of the recipe's ingredients.</summary>
        MissingIngredients = 4
    }
}
