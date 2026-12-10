using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Picks the interactable the player would use: the nearest enabled one within range, measured on the
    /// floor plane (height ignored), range inclusive. On a tie the first in list order wins. Plain C#.
    /// </summary>
    public static class InteractionSelector
    {
        /// <summary>The chosen interactable, or null when none is enabled and in range.</summary>
        public static IInteractable Select(Vector3 from, IEnumerable<IInteractable> candidates, float range)
        {
            if (candidates == null || range < 0f) return null;

            IInteractable best = null;
            float bestDistance = float.MaxValue;
            float maxSquared = range * range;
            foreach (var candidate in candidates)
            {
                if (candidate == null || !candidate.IsInteractable) continue;
                float squared = FlatDistanceSquared(from, candidate.InteractionPoint);
                if (squared > maxSquared || squared >= bestDistance) continue;
                best = candidate;
                bestDistance = squared;
            }
            return best;
        }

        public static float FlatDistanceSquared(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}
