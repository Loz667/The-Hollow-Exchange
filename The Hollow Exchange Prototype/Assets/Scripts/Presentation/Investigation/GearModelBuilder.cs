using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>A place on the gear's surface where a clue can sit: a local position and the outward normal.</summary>
    public readonly struct GearSpot
    {
        public GearSpot(Vector3 position, Vector3 normal)
        {
            Position = position;
            Normal = normal.normalized;
        }

        public Vector3 Position { get; }
        public Vector3 Normal { get; }
    }

    /// <summary>
    /// Builds a greybox model of a patron's gear from primitives under a parent, chosen by the gear's name (shield,
    /// satchel, lantern, boots, gloves, breastplate; anything else is a plain pack). The model faces -Z (towards the
    /// shopkeeper). It gets one box collider (so clues on the far side are hidden behind it) and returns the spots
    /// where clues can sit: the front face first, then the back, then the sides. Presentation only.
    /// </summary>
    public static class GearModelBuilder
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Builds the model and returns its clue spots, front first.</summary>
        public static List<GearSpot> Build(Transform parent, string gearName, Material metal, Material leather)
        {
            string name = (gearName ?? string.Empty).ToLowerInvariant();
            Vector3 size;
            if (name.Contains("shield")) size = Shield(parent, metal, leather);
            else if (name.Contains("lantern")) size = Lantern(parent, metal, leather);
            else if (name.Contains("boot")) size = Pair(parent, leather, metal, new Vector3(0.16f, 0.26f, 0.3f));
            else if (name.Contains("glove") || name.Contains("gauntlet")) size = Pair(parent, leather, metal, new Vector3(0.17f, 0.24f, 0.07f));
            else if (name.Contains("breastplate") || name.Contains("armour") || name.Contains("armor")) size = Breastplate(parent, metal, leather);
            else if (name.Contains("pick") || name.Contains("axe") || name.Contains("hammer"))
            {
                size = Pick(parent, metal, leather);
                // A pick is mostly air: clues sit on the head and the haft, not on its bounding box.
                var collider = parent.gameObject.AddComponent<BoxCollider>();
                collider.size = size;
                return Spots(size, new[] { new Vector2(-0.17f, 0.22f), new Vector2(0f, -0.1f), new Vector2(0.17f, 0.22f), new Vector2(0f, 0.08f), new Vector2(0f, -0.22f) }, 0.05f);
            }
            else size = Satchel(parent, leather, metal);

            var box = parent.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            var h = size * 0.5f;
            float x = h.x * 0.5f, y = h.y * 0.45f;
            return Spots(size, new[] { new Vector2(-x, y), new Vector2(x, -y), new Vector2(x, y), new Vector2(-x, -y), Vector2.zero }, h.z);
        }

        // ---------- shapes (each returns the size of its bounding box) ----------

        static Vector3 Shield(Transform parent, Material metal, Material leather)
        {
            var face = Part(PrimitiveType.Cylinder, "Shield Face", parent, Vector3.zero, new Vector3(0.62f, 0.03f, 0.62f),
                new Vector3(90f, 0f, 0f), metal, new Color(0.5f, 0.52f, 0.56f));
            Part(PrimitiveType.Cylinder, "Rim", face, new Vector3(0f, -0.2f, 0f), new Vector3(1.04f, 0.6f, 1.04f), Vector3.zero,
                metal, new Color(0.35f, 0.35f, 0.38f));
            Part(PrimitiveType.Sphere, "Boss", parent, new Vector3(0f, 0f, -0.03f), new Vector3(0.12f, 0.12f, 0.06f), Vector3.zero,
                metal, new Color(0.62f, 0.6f, 0.52f));
            Part(PrimitiveType.Cube, "Grip Strap", parent, new Vector3(0f, 0f, 0.045f), new Vector3(0.34f, 0.05f, 0.03f), Vector3.zero,
                leather, new Color(0.42f, 0.27f, 0.15f));
            return new Vector3(0.62f, 0.62f, 0.07f);
        }

        static Vector3 Lantern(Transform parent, Material metal, Material leather)
        {
            Part(PrimitiveType.Cylinder, "Body", parent, Vector3.zero, new Vector3(0.24f, 0.17f, 0.24f), Vector3.zero,
                metal, new Color(0.55f, 0.5f, 0.4f));
            Part(PrimitiveType.Cylinder, "Cap", parent, new Vector3(0f, 0.19f, 0f), new Vector3(0.28f, 0.03f, 0.28f), Vector3.zero,
                metal, new Color(0.3f, 0.3f, 0.32f));
            Part(PrimitiveType.Cylinder, "Base", parent, new Vector3(0f, -0.19f, 0f), new Vector3(0.28f, 0.03f, 0.28f), Vector3.zero,
                metal, new Color(0.3f, 0.3f, 0.32f));
            Part(PrimitiveType.Cube, "Harness", parent, new Vector3(0f, 0f, 0.13f), new Vector3(0.3f, 0.06f, 0.02f), Vector3.zero,
                leather, new Color(0.4f, 0.26f, 0.14f));
            Part(PrimitiveType.Cube, "Handle", parent, new Vector3(0f, 0.27f, 0f), new Vector3(0.18f, 0.02f, 0.02f), Vector3.zero,
                metal, new Color(0.3f, 0.3f, 0.32f));
            return new Vector3(0.28f, 0.44f, 0.28f);
        }

        static Vector3 Pair(Transform parent, Material leather, Material metal, Vector3 each)
        {
            float gap = each.x * 0.65f;
            foreach (float side in new[] { -1f, 1f })
            {
                var piece = Part(PrimitiveType.Cube, side < 0f ? "Left" : "Right", parent, new Vector3(side * gap, 0f, 0f), each,
                    Vector3.zero, leather, new Color(0.38f, 0.25f, 0.14f));
                Part(PrimitiveType.Cube, "Buckle", piece, new Vector3(0f, 0.3f, -0.52f), new Vector3(0.5f, 0.1f, 0.06f), Vector3.zero,
                    metal, new Color(0.6f, 0.58f, 0.5f));
            }
            return new Vector3(gap * 2f + each.x, each.y, each.z);
        }

        static Vector3 Breastplate(Transform parent, Material metal, Material leather)
        {
            Part(PrimitiveType.Cube, "Plate", parent, Vector3.zero, new Vector3(0.46f, 0.52f, 0.12f), Vector3.zero,
                metal, new Color(0.52f, 0.54f, 0.58f));
            Part(PrimitiveType.Cube, "Ridge", parent, new Vector3(0f, 0f, -0.065f), new Vector3(0.04f, 0.46f, 0.02f), Vector3.zero,
                metal, new Color(0.42f, 0.43f, 0.46f));
            foreach (float side in new[] { -1f, 1f })
                Part(PrimitiveType.Cube, "Shoulder Strap", parent, new Vector3(side * 0.15f, 0.29f, 0.02f), new Vector3(0.07f, 0.08f, 0.14f),
                    Vector3.zero, leather, new Color(0.4f, 0.26f, 0.14f));
            return new Vector3(0.46f, 0.6f, 0.14f);
        }

        static Vector3 Pick(Transform parent, Material metal, Material leather)
        {
            Part(PrimitiveType.Cube, "Haft", parent, new Vector3(0f, -0.04f, 0f), new Vector3(0.06f, 0.56f, 0.06f), Vector3.zero,
                leather, new Color(0.45f, 0.32f, 0.18f));
            Part(PrimitiveType.Cube, "Grip Wrap", parent, new Vector3(0f, -0.24f, 0f), new Vector3(0.075f, 0.14f, 0.075f), Vector3.zero,
                leather, new Color(0.3f, 0.19f, 0.1f));
            Part(PrimitiveType.Cube, "Head", parent, new Vector3(0f, 0.22f, 0f), new Vector3(0.52f, 0.08f, 0.09f), Vector3.zero,
                metal, new Color(0.45f, 0.46f, 0.5f));
            return new Vector3(0.52f, 0.6f, 0.1f);
        }

        static Vector3 Satchel(Transform parent, Material leather, Material metal)
        {
            Part(PrimitiveType.Cube, "Bag", parent, Vector3.zero, new Vector3(0.46f, 0.34f, 0.16f), Vector3.zero,
                leather, new Color(0.45f, 0.3f, 0.17f));
            Part(PrimitiveType.Cube, "Flap", parent, new Vector3(0f, 0.08f, -0.085f), new Vector3(0.44f, 0.2f, 0.015f), Vector3.zero,
                leather, new Color(0.37f, 0.24f, 0.13f));
            Part(PrimitiveType.Cube, "Clasp", parent, new Vector3(0f, -0.01f, -0.095f), new Vector3(0.05f, 0.04f, 0.01f), Vector3.zero,
                metal, new Color(0.65f, 0.6f, 0.45f));
            Part(PrimitiveType.Cube, "Strap", parent, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.05f, 0.03f), Vector3.zero,
                leather, new Color(0.33f, 0.21f, 0.12f));
            return new Vector3(0.5f, 0.44f, 0.2f);
        }

        // ---------- spots ----------

        /// <summary>
        /// Spots at the given points on the front face (at depth -faceDepth), the same points mirrored on the back
        /// (+faceDepth), then the two sides and the top of the bounding box.
        /// </summary>
        static List<GearSpot> Spots(Vector3 size, Vector2[] facePoints, float faceDepth)
        {
            var h = size * 0.5f;
            var spots = new List<GearSpot>();
            foreach (var p in facePoints) spots.Add(new GearSpot(new Vector3(p.x, p.y, -faceDepth), Vector3.back));
            foreach (var p in facePoints) spots.Add(new GearSpot(new Vector3(-p.x, p.y, faceDepth), Vector3.forward));
            spots.Add(new GearSpot(new Vector3(-h.x, 0f, 0f), Vector3.left));
            spots.Add(new GearSpot(new Vector3(h.x, 0f, 0f), Vector3.right));
            spots.Add(new GearSpot(new Vector3(0f, h.y, 0f), Vector3.up));
            return spots;
        }

        /// <summary>
        /// Picks a spot for each of count clues: alternating front and back (so some clues are only seen by turning the
        /// gear over), then the sides and top.
        /// </summary>
        public static List<GearSpot> Assign(List<GearSpot> spots, int count)
        {
            var front = spots.FindAll(s => s.Normal == Vector3.back);
            var back = spots.FindAll(s => s.Normal == Vector3.forward);
            var rest = spots.FindAll(s => s.Normal != Vector3.back && s.Normal != Vector3.forward);
            var chosen = new List<GearSpot>();
            int f = 0, b = 0, r = 0;
            for (int i = 0; i < count; i++)
            {
                bool wantFront = i % 2 == 0;
                if (wantFront && f < front.Count) chosen.Add(front[f++]);
                else if (!wantFront && b < back.Count) chosen.Add(back[b++]);
                else if (r < rest.Count) chosen.Add(rest[r++]);
                else if (f < front.Count) chosen.Add(front[f++]);
                else if (b < back.Count) chosen.Add(back[b++]);
                else chosen.Add(front[i % front.Count]);
            }
            return chosen;
        }

        // ---------- parts ----------

        internal static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale,
            Vector3 euler, Material material, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (material != null) renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(block);
            return go.transform;
        }
    }
}
