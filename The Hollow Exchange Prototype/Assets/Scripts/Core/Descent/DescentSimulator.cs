using System;
using System.Collections.Generic;
using System.Text;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Simulates one descent of a patron. Pure: the report depends only on the inputs and the random draws.
    ///
    /// Rooms: [generic hazard, cause HazardRoom, second generic hazard, cause DeepHazardRoom], fixed on the first
    /// descent (missing hazards are skipped). A returning patron starts at the first room not yet passed, with the
    /// Resolve they have left. Per room: Threshold = BaseThreshold + DepthThresholdIncrease x depthIndex; Value =
    /// item stat + knowledge bonus (cause rooms only, only if the cause is diagnosed: run KnowledgeBonus + modifier)
    /// + variance. Pass if Value >= Threshold. A failed room costs 1 Resolve and stops the descent: the patron dies at
    /// 0 Resolve, otherwise turns back (Retreated). Passing every remaining room is a Triumph on the first visit and
    /// Survived after a return.
    ///
    /// Draws, in order: on the first descent only, the first generic hazard (NextInt over the pool) and the second
    /// (NextInt over the rest of the pool, so it differs unless the pool has one hazard); then one variance draw
    /// NextInt(-RoomVariance, RoomVariance + 1) for each room entered, in room order.
    /// </summary>
    public static class DescentSimulator
    {
        /// <summary>A first descent (no earlier progress).</summary>
        public static RavenReport Simulate(RunDefinition run, PatronTemplate patron, CauseDefinition cause,
            CraftedItem item, IEnumerable<InsightDefinition> knownInsights, RunModifiers modifiers, int depthIndex,
            IRandomSource random)
        {
            return Simulate(run, patron, cause, item, knownInsights, modifiers, depthIndex, null, random);
        }

        /// <param name="depthIndex">Scales the thresholds: the number of patrons the run has finished so far.</param>
        /// <param name="progress">The patron's progress from earlier descents, or null on the first descent.</param>
        public static RavenReport Simulate(RunDefinition run, PatronTemplate patron, CauseDefinition cause,
            CraftedItem item, IEnumerable<InsightDefinition> knownInsights, RunModifiers modifiers, int depthIndex,
            DescentProgress progress, IRandomSource random)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (patron == null) throw new ArgumentNullException(nameof(patron));
            if (cause == null) throw new ArgumentNullException(nameof(cause));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (modifiers == null) throw new ArgumentNullException(nameof(modifiers));
            if (random == null) throw new ArgumentNullException(nameof(random));

            bool diagnosed = IsDiagnosed(cause, knownInsights);
            int bonus = diagnosed ? run.KnowledgeBonus + modifiers.KnowledgeBonus : 0;
            int depth = run.DepthThresholdIncrease * Math.Max(0, depthIndex);
            if (progress == null) progress = PlanRooms(run, cause, patron.StartingResolve + modifiers.PatronResolve, random);

            int clearedBefore = progress.RoomsCleared;
            int cleared = clearedBefore;
            int resolve = progress.Resolve;
            HazardDefinition stoppedAt = null;
            var rooms = new List<RoomResult>();

            for (int i = clearedBefore; i < progress.TotalRooms; i++)
            {
                var hazard = progress.Rooms[i];
                bool isCauseRoom = progress.IsCauseRoom(i);
                int variance = random.NextInt(-run.RoomVariance, run.RoomVariance + 1);
                int roomBonus = isCauseRoom ? bonus : 0;
                int threshold = hazard.BaseThreshold + depth;
                bool passed = item.GetStat(hazard.RequiredStat) + roomBonus + variance >= threshold;
                if (passed) cleared++;
                else resolve = Math.Max(0, resolve - 1);

                rooms.Add(new RoomResult(hazard, isCauseRoom, item.GetStat(hazard.RequiredStat), roomBonus, variance,
                    threshold, resolve));
                if (passed) continue;
                stoppedAt = hazard;
                break;
            }

            bool clearedAll = stoppedAt == null;
            PatronOutcome outcome;
            if (clearedAll) outcome = progress.Retreats == 0 ? PatronOutcome.Triumph : PatronOutcome.Survived;
            else outcome = resolve == 0 ? PatronOutcome.Died : PatronOutcome.Retreated;

            var after = progress.After(cleared, resolve, progress.Retreats + (outcome == PatronOutcome.Retreated ? 1 : 0),
                stoppedAt);
            bool discovery = clearedAll && cause.DiscoveryRequiresTag != null && cause.DiscoveryEvidence != null &&
                             item.HasTag(cause.DiscoveryRequiresTag);

            var clues = new List<EvidenceDefinition>();
            if (!clearedAll && cause.FailureClue != null) clues.Add(cause.FailureClue);
            if (discovery) clues.Add(cause.DiscoveryEvidence);

            var roomArray = rooms.ToArray();
            return new RavenReport(patron, cause, item, depthIndex, diagnosed, progress.Resolve, outcome, roomArray,
                GoldFor(run, patron, outcome), RenownFor(run, outcome, discovery), discovery, clues.ToArray(),
                Summarise(patron, outcome, roomArray, after, discovery), clearedBefore, after);
        }

        /// <summary>BaseReward x fraction, rounded with halves up. Never below 0.</summary>
        internal static int SurvivedReward(int baseReward, float fraction)
        {
            decimal exact = Math.Max(0, baseReward) * (decimal)Math.Max(0f, fraction);
            return (int)Math.Round(exact, MidpointRounding.AwayFromZero);
        }

        static DescentProgress PlanRooms(RunDefinition run, CauseDefinition cause, int startingResolve, IRandomSource random)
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

            var rooms = new List<HazardDefinition>();
            var causeRooms = new List<bool>();
            void Add(HazardDefinition hazard, bool isCause)
            {
                if (hazard == null) return;
                rooms.Add(hazard);
                causeRooms.Add(isCause);
            }

            Add(first, false);
            Add(cause.HazardRoom, true);
            Add(second, false);
            Add(cause.DeepHazardRoom, true);
            return new DescentProgress(rooms.ToArray(), causeRooms.ToArray(), 0, Math.Max(1, startingResolve), 0, null);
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
            if (outcome == PatronOutcome.Triumph || outcome == PatronOutcome.Survived) renown += run.RenownPerPatronSurvived;
            if (outcome == PatronOutcome.Triumph) renown += run.RenownPerTriumph;
            if (discovery) renown += run.RenownPerDiscovery;
            return renown;
        }

        static string Summarise(PatronTemplate patron, PatronOutcome outcome, RoomResult[] rooms, DescentProgress after,
            bool discovery)
        {
            var text = new StringBuilder();
            string name = patron.DisplayName;
            switch (outcome)
            {
                case PatronOutcome.Triumph:
                    text.Append(name).Append(" triumphed: every room was passed.");
                    break;
                case PatronOutcome.Survived:
                    text.Append(name).Append(" made it through the rest of the Hollow with ").Append(after.Resolve)
                        .Append(" Resolve left.");
                    break;
                case PatronOutcome.Retreated:
                    text.Append(name).Append(" turned back at ").Append(after.StoppedAt.DisplayName).Append(" with ")
                        .Append(after.Resolve).Append(" Resolve left, and will return on a later night.");
                    break;
                default:
                    text.Append(name).Append(" died in ").Append(rooms[rooms.Length - 1].RoomName).Append('.');
                    break;
            }

            foreach (var room in rooms)
            {
                if (room.Passed) continue;
                text.AppendLine();
                text.Append("Failed ").Append(room.RoomName).Append(": ").Append(StatText.Of(room.Stat)).Append(' ')
                    .Append(room.Value).Append(" vs ").Append(room.Threshold).Append('.');
            }

            if (outcome == PatronOutcome.Retreated)
            {
                text.AppendLine().Append("Still ahead:");
                var remaining = after.RemainingRooms;
                for (int i = 0; i < remaining.Count; i++)
                    text.Append(i == 0 ? " " : ", ").Append(remaining[i].DisplayName).Append(" (")
                        .Append(StatText.Of(remaining[i].RequiredStat)).Append(')');
                text.Append('.');
            }

            if (discovery) text.AppendLine().Append("A discovery was made.");
            return text.ToString();
        }
    }
}
