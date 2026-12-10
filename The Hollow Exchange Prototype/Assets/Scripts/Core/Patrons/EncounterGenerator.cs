using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Builds an encounter for a patron. Pure: the result depends only on its inputs and the random draws.
    ///
    /// Draws, in order: the cause (one of the template's AllowedCauses), one 50% draw per optional evidence in cause
    /// order (NextInt(0, 2) == 0 includes it), the noise evidence (one from the pool, none if the pool is empty),
    /// then a Fisher-Yates shuffle of the list (from the last position down to 1).
    /// The list holds all core evidence, the optional evidence that was drawn and the noise, each at most once.
    /// </summary>
    public static class EncounterGenerator
    {
        /// <summary>Returns null if the template is null or has no usable cause.</summary>
        public static Encounter Generate(PatronTemplate template, int nightIndex,
            IReadOnlyList<EvidenceDefinition> noisePool, IRandomSource random)
        {
            if (template == null || random == null) return null;

            var causes = NonNull(template.AllowedCauses);
            if (causes.Count == 0) return null;
            var cause = causes[random.NextInt(0, causes.Count)];

            var found = new List<EvidenceDefinition>();
            foreach (var e in cause.CoreEvidence) AddOnce(found, e);
            foreach (var e in cause.OptionalEvidence)
                if (e != null && random.NextInt(0, 2) == 0) AddOnce(found, e);

            var noise = NonNull(noisePool);
            if (noise.Count > 0) AddOnce(found, noise[random.NextInt(0, noise.Count)]);

            for (int i = found.Count - 1; i > 0; i--)
            {
                int j = random.NextInt(0, i + 1);
                var swap = found[i];
                found[i] = found[j];
                found[j] = swap;
            }

            var entries = new EncounterEvidence[found.Count];
            for (int i = 0; i < found.Count; i++)
            {
                template.TryGetLine(found[i], out string line);
                entries[i] = new EncounterEvidence(found[i], found[i].Source == EvidenceSource.Dialogue ? line : string.Empty);
            }

            return new Encounter(new PatronInstance(template, nightIndex), cause, entries);
        }

        static List<T> NonNull<T>(IReadOnlyList<T> items) where T : class
        {
            var result = new List<T>();
            if (items != null)
                foreach (var item in items)
                    if (item != null) result.Add(item);
            return result;
        }

        static void AddOnce(List<EvidenceDefinition> list, EvidenceDefinition evidence)
        {
            if (evidence != null && !list.Contains(evidence)) list.Add(evidence);
        }
    }
}
