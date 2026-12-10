using System;
using System.Collections.Generic;
using System.Text;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Simulates a patron's descent. Pure: the report depends only on the inputs and the random draws.
    ///
    /// Rooms: [generic hazard, cause HazardRoom, second generic hazard, cause DeepHazardRoom]. Missing hazards are
    /// skipped. Per room: Threshold = BaseThreshold + DepthThresholdIncrease x patronIndex; Value = item stat +
    /// knowledge bonus (cause rooms only, only if the cause is diagnosed: run KnowledgeBonus + modifier) + variance.
    /// Pass if Value >= Threshold, otherwise the patron loses 1 Resolve; at 0 Resolve the patron dies and the
    /// descent stops.
    ///
    /// Draws, in order: the first generic hazard (NextInt over the pool), the second (NextInt over the rest of the
    /// pool, so it differs unless the pool has one hazard), then one variance draw
    /// NextInt(-RoomVariance, RoomVariance + 1) for each room entered, in room order.
    /// </summary>
    public static class DescentSimulator
    {
        public static RavenReport Simulate(RunDefinition run, PatronTemplate patron, CauseDefinition cause,
            CraftedItem item, IEnumerable<InsightDefinition> knownInsights, RunModifiers modifiers, int patronIndex,
            IRandomSource random)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (patron == null) throw new ArgumentNullException(nameof(patron));
            if (cause == null) throw new ArgumentNullException(nameof(cause));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (modifiers == null) throw new ArgumentNullException(nameof(modifiers));
            if (random == null) throw new ArgumentNullException(nameof(random));

            bool diagnosed = IsDiagnosed(cause, knownInsights);
            int bonus = diagnosed ? run.KnowledgeBonus + modifiers.KnowledgeBonus : 0;
            int depth = run.DepthThresholdIncrease * Math.Max(0, patronIndex);
            int startingResolve = patron.StartingResolve + modifiers.PatronResolve;

            var plan = PlanRooms(run, cause, random);
            var rooms = new List<RoomResult>();
            int resolve = startingResolve;
            int failures = 0;
            bool died = false;

            foreach (var (hazard, isCauseRoom) in plan)
            {
                int variance = random.NextInt(-run.RoomVariance, run.RoomVariance + 1);
                int roomBonus = isCauseRoom ? bonus : 0;
                int threshold = hazard.BaseThreshold + depth;
                bool passed = item.GetStat(hazard.RequiredStat) + roomBonus + variance >= threshold;
                if (!passed)
                {
                    failures++;
                    resolve = Math.Max(0, resolve - 1);
                }

                rooms.Add(new RoomResult(hazard, isCauseRoom, item.GetStat(hazard.RequiredStat), roomBonus, variance,
                    threshold, resolve));
                if (!passed && resolve == 0)
                {
                    died = true;
                    break;
                }
            }

            var outcome = died ? PatronOutcome.Died : failures == 0 ? PatronOutcome.Triumph : PatronOutcome.Survived;
            bool discovery = outcome == PatronOutcome.Triumph && cause.DiscoveryRequiresTag != null &&
                             cause.DiscoveryEvidence != null && item.HasTag(cause.DiscoveryRequiresTag);

            var clues = new List<EvidenceDefinition>();
            if (outcome != PatronOutcome.Triumph && cause.FailureClue != null) clues.Add(cause.FailureClue);
            if (discovery) clues.Add(cause.DiscoveryEvidence);

            var roomArray = rooms.ToArray();
            return new RavenReport(patron, cause, item, patronIndex, diagnosed, startingResolve, outcome, roomArray,
                GoldFor(run, patron, outcome), RenownFor(run, outcome, discovery), discovery, clues.ToArray(),
                Summarise(patron, outcome, roomArray, discovery));
        }

        /// <summary>BaseReward x fraction, rounded with halves up. Never below 0.</summary>
        internal static int SurvivedReward(int baseReward, float fraction)
        {
            decimal exact = Math.Max(0, baseReward) * (decimal)Math.Max(0f, fraction);
            return (int)Math.Round(exact, MidpointRounding.AwayFromZero);
        }

        static List<(HazardDefinition hazard, bool isCauseRoom)> PlanRooms(RunDefinition run, CauseDefinition cause,
            IRandomSource random)
        {
            var pool = new List<HazardDefinition>();
            foreach (var hazard in run.GenericHazards)
                if (hazard != null) pool.Add(hazard);

            HazardDefinition first = null, second = null;
            if (pool.Count > 0)
            {
                int firstIndex = random.NextInt(0, pool.Count);
                first = pool[firstIndex];
                if (pool.Count > 1) pool.RemoveAt(firstIndex);
                second = pool[random.NextInt(0, pool.Count)];
            }

            var plan = new List<(HazardDefinition, bool)>();
            if (first != null) plan.Add((first, false));
            if (cause.HazardRoom != null) plan.Add((cause.HazardRoom, true));
            if (second != null) plan.Add((second, false));
            if (cause.DeepHazardRoom != null) plan.Add((cause.DeepHazardRoom, true));
            return plan;
        }

        static bool IsDiagnosed(CauseDefinition cause, IEnumerable<InsightDefinition> knownInsights)
        {
            if (cause.DiagnosisInsight == null || knownInsights == null) return false;
            foreach (var insight in knownInsights)
                if (insight == cause.DiagnosisInsight) return true;
            return false;
        }

        static int GoldFor(RunDefinition run, PatronTemplate patron, PatronOutcome outcome)
        {
            switch (outcome)
            {
                case PatronOutcome.Triumph: return Math.Max(0, patron.BaseReward) + Math.Max(0, run.TriumphBonusReward);
                case PatronOutcome.Survived: return SurvivedReward(patron.BaseReward, run.SurvivedRewardFraction);
                default: return 0;
            }
        }

        static int RenownFor(RunDefinition run, PatronOutcome outcome, bool discovery)
        {
            int renown = 0;
            if (outcome != PatronOutcome.Died) renown += run.RenownPerPatronSurvived;
            if (outcome == PatronOutcome.Triumph) renown += run.RenownPerTriumph;
            if (discovery) renown += run.RenownPerDiscovery;
            return renown;
        }

        static string Summarise(PatronTemplate patron, PatronOutcome outcome, RoomResult[] rooms, bool discovery)
        {
            var text = new StringBuilder();
            switch (outcome)
            {
                case PatronOutcome.Triumph:
                    text.Append(patron.DisplayName).Append(" triumphed: every room was passed.");
                    break;
                case PatronOutcome.Survived:
                    text.Append(patron.DisplayName).Append(" survived with ").Append(rooms[rooms.Length - 1].ResolveAfter)
                        .Append(" Resolve left.");
                    break;
                default:
                    text.Append(patron.DisplayName).Append(" died in ").Append(rooms[rooms.Length - 1].RoomName).Append('.');
                    break;
            }

            foreach (var room in rooms)
            {
                if (room.Passed) continue;
                text.AppendLine();
                text.Append("Failed ").Append(room.RoomName).Append(": ").Append(StatText.Of(room.Stat)).Append(' ')
                    .Append(room.Value).Append(" vs ").Append(room.Threshold).Append('.');
            }

            if (discovery) text.AppendLine().Append("A discovery was made.");
            return text.ToString();
        }
    }
}
