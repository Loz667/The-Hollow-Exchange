using NUnit.Framework;
using UnityEngine;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>The shop room is closed on every side, so the player cannot walk off the floor.</summary>
    public sealed class ShopRoomTests
    {
        Transform room;
        Material material;

        [SetUp]
        public void Build()
        {
            material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            room = ShopSceneBuilder.BuildRoom(material, material);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(room.gameObject);
            Object.DestroyImmediate(material);
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        [TestCase(1f, 1f)]
        [TestCase(-1f, -1f)]
        [TestCase(-1f, 1f)]
        [TestCase(1f, -1f)]
        public void WalkingAnyWay_HitsAWall_BeforeTheFloorEnds(float x, float z)
        {
            var direction = new Vector3(x, 0f, z).normalized;
            var start = new Vector3(0f, 1f, 0f);

            Assert.IsTrue(Physics.Raycast(start, direction, out var hit, 50f), "Nothing stops the player this way.");
            Assert.LessOrEqual(Mathf.Abs(hit.point.x), 6f + 0.01f, "The wall is past the floor's edge.");
            Assert.LessOrEqual(Mathf.Abs(hit.point.z), 5f + 0.01f, "The wall is past the floor's edge.");
        }

        [Test]
        public void EdgesOnTheCameraSide_AreInvisible()
        {
            foreach (var name in new[] { "Front Edge", "Left Edge" })
            {
                var edge = room.Find(name);
                Assert.IsNotNull(edge, name);
                Assert.IsNotNull(edge.GetComponent<Collider>(), name);
                Assert.IsNull(edge.GetComponent<Renderer>(), name + " must not hide the shop from the camera.");
            }
        }
    }
}
