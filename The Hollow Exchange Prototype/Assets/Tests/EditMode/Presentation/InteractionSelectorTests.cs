using NUnit.Framework;
using UnityEngine;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>Phase 13: choosing the interactable the player would use.</summary>
    public sealed class InteractionSelectorTests
    {
        sealed class Fake : IInteractable
        {
            public Fake(string name, Vector3 point, bool enabled = true)
            {
                Name = name;
                InteractionPoint = point;
                IsInteractable = enabled;
            }

            public string Name { get; }
            public Vector3 InteractionPoint { get; }
            public bool IsInteractable { get; set; }
            public string Prompt => "Use " + Name;
            public string Interact() => Name;
            public void SetHighlighted(bool highlighted) { }
        }

        [Test]
        public void Nearest_InRange_IsChosen()
        {
            var far = new Fake("far", new Vector3(1.8f, 0f, 0f));
            var near = new Fake("near", new Vector3(0f, 0f, 1f));

            Assert.AreSame(near, InteractionSelector.Select(Vector3.zero, new IInteractable[] { far, near }, 2f));
        }

        [Test]
        public void NoneInRange_GivesNull()
        {
            var away = new Fake("away", new Vector3(3f, 0f, 0f));

            Assert.IsNull(InteractionSelector.Select(Vector3.zero, new IInteractable[] { away }, 2f));
            Assert.IsNull(InteractionSelector.Select(Vector3.zero, new IInteractable[0], 2f));
            Assert.IsNull(InteractionSelector.Select(Vector3.zero, null, 2f));
        }

        [Test]
        public void Range_IsInclusive()
        {
            var edge = new Fake("edge", new Vector3(0f, 0f, 2f));

            Assert.AreSame(edge, InteractionSelector.Select(Vector3.zero, new IInteractable[] { edge }, 2f));
        }

        [Test]
        public void Tie_FirstInListOrderWins()
        {
            var first = new Fake("first", new Vector3(1f, 0f, 0f));
            var second = new Fake("second", new Vector3(-1f, 0f, 0f));

            Assert.AreSame(first, InteractionSelector.Select(Vector3.zero, new IInteractable[] { first, second }, 2f));
            Assert.AreSame(second, InteractionSelector.Select(Vector3.zero, new IInteractable[] { second, first }, 2f));
        }

        [Test]
        public void Disabled_IsSkippedEvenWhenNearer()
        {
            var disabled = new Fake("disabled", new Vector3(0.5f, 0f, 0f), enabled: false);
            var enabled = new Fake("enabled", new Vector3(1.5f, 0f, 0f));

            Assert.AreSame(enabled, InteractionSelector.Select(Vector3.zero, new IInteractable[] { disabled, enabled }, 2f));
        }

        [Test]
        public void Height_IsIgnored()
        {
            var window = new Fake("window", new Vector3(0f, 5f, 1f));

            Assert.AreSame(window, InteractionSelector.Select(Vector3.zero, new IInteractable[] { window }, 2f));
        }

        [Test]
        public void NullCandidates_AreSkipped()
        {
            var near = new Fake("near", new Vector3(1f, 0f, 0f));

            Assert.AreSame(near, InteractionSelector.Select(Vector3.zero, new IInteractable[] { null, near }, 2f));
        }
    }
}
