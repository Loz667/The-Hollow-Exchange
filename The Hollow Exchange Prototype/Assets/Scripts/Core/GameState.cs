namespace HollowExchange.Core
{
    /// <summary>The stages of one night in the shop.</summary>
    public enum GameState
    {
        Boot = 0,
        ShopIdle = 1,
        CustomerArrived = 2,
        Investigating = 3,
        Crafting = 4,
        Delivery = 5,
        RavenReport = 6,
        NightSummary = 7
    }
}
