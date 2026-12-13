using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// How a new run starts once the profile's unlocks and recognition are applied. Pass StartingGold to RunState,
    /// BoonPool to BoonService, PatronPool to PatronService and RecognisedInsights to KnowledgeLedger. Immutable.
    /// </summary>
    public sealed class RunStartOptions
    {
        readonly BoonDefinition[] boonPool;
        readonly PatronTemplate[] patronPool;
        readonly InsightDefinition[] recognisedInsights;

        internal RunStartOptions(int startingGold, BoonDefinition[] boonPool, PatronTemplate[] patronPool,
            InsightDefinition[] recognisedInsights)
        {
            StartingGold = startingGold;
            this.boonPool = boonPool;
            this.patronPool = patronPool;
            this.recognisedInsights = recognisedInsights;
        }

        /// <summary>The run's StartingGold plus every purchased StartingGold unlock.</summary>
        public int StartingGold { get; }

        /// <summary>InitialBoonPool plus the boons of purchased AddBoonToPool unlocks (each once).</summary>
        public IReadOnlyList<BoonDefinition> BoonPool => boonPool;

        /// <summary>InitialPatronPool plus the patrons of purchased AddPatronToPool unlocks (each once).</summary>
        public IReadOnlyList<PatronTemplate> PatronPool => patronPool;

        /// <summary>The run's insights whose Ids the profile recognises.</summary>
        public IReadOnlyList<InsightDefinition> RecognisedInsights => recognisedInsights;
    }
}
