using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fellowship.VerticalSlice.Tests
{
    public sealed class MaraEntrySceneTests
    {
        [Test]
        public void FirstBuildSceneContainsTheWiredMaraConversation()
        {
            var entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled);
            Assert.That(entry, Is.Not.Null, "Enable the slice's opening scene in Build Profiles.");
            Assert.That(entry.path, Is.EqualTo("Assets/Scenes/MaraInvestigationTest.unity"));
            var scene = EditorSceneManager.OpenPreviewScene(entry.path);
            try
            {
                var behaviours = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                Assert.That(behaviours.Any(component => component == null), Is.False, "The opening scene has a missing script.");
                var conversation = behaviours.Single(component => component.GetType().Name == "MaraConversation");
                foreach (var type in new[] { "FellowshipSliceController", "ShieldInspection" })
                {
                    var consumer = behaviours.Single(component => component.GetType().Name == type);
                    Assert.That(Reference(consumer, "conversation"), Is.EqualTo(conversation), type);
                }

                var dialogue = Reference(conversation, "dialogueText");
                Assert.That(dialogue, Is.Not.Null);
                Assert.That(Reference(dialogue, "m_fontAsset"), Is.Not.Null, "The dialogue font must ship with the scene.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Object Reference(Object owner, string field)
        {
            using (var serialized = new SerializedObject(owner))
                return serialized.FindProperty(field).objectReferenceValue;
        }
    }
}
