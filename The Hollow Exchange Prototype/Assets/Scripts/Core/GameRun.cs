namespace HollowExchange.Core
{
    /// <summary>A fully wired run: the session and the commission service that drives it.</summary>
    public sealed class GameRun
    {
        public GameRun(GameSession session, CommissionService commissions)
        {
            Session = session;
            Commissions = commissions;
        }

        public GameSession Session { get; }
        public CommissionService Commissions { get; }
    }
}
