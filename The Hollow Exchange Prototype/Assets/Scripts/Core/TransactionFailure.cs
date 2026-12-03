namespace HollowExchange.Core
{
    /// <summary>Why a gold, inventory or purchase request was rejected.</summary>
    public enum TransactionFailure
    {
        None = 0,
        InvalidItem = 1,
        InvalidAmount = 2,
        InsufficientGold = 3,
        InsufficientItems = 4,
        NotForSale = 5
    }
}
