using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>The colour of a crafted item: the average of its tags' colours, or a fallback when it has none. Plain C#.</summary>
    public static class ItemColour
    {
        public static Color Mix(IReadOnlyList<TagDefinition> tags, Color fallback)
        {
            if (tags == null) return fallback;
            float r = 0f, g = 0f, b = 0f;
            int count = 0;
            foreach (var tag in tags)
            {
                if (tag == null) continue;
                r += tag.Color.r;
                g += tag.Color.g;
                b += tag.Color.b;
                count++;
            }
            return count == 0 ? fallback : new Color(r / count, g / count, b / count);
        }
    }
}
