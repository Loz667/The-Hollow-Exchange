using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.DebugHarness;

namespace HollowExchange.Tests
{
    /// <summary>Smoke tests: the four assemblies exist and reference each other correctly.</summary>
    public class AssemblyWiringTests
    {
        [Test]
        public void DataTypesLiveInDataAssembly()
        {
            Assert.AreEqual("HollowExchange.Data", typeof(DefinitionBase).Assembly.GetName().Name);
        }

        [Test]
        public void CoreTypesLiveInCoreAssembly()
        {
            Assert.AreEqual("HollowExchange.Core", typeof(GameManager).Assembly.GetName().Name);
        }

        [Test]
        public void DebugTypesLiveInDebugAssembly()
        {
            Assert.AreEqual(DebugHarnessAssembly.Name, typeof(DebugHarnessAssembly).Assembly.GetName().Name);
        }

        [Test]
        public void GameManagerCanBeAddedToAGameObject()
        {
            var go = new GameObject("TestGameManager");
            try
            {
                Assert.IsNotNull(go.AddComponent<GameManager>());
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
