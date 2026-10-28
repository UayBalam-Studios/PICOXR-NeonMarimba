using System.Linq;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;
using UnityEditor;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PRD v2.1: the build holds Bootstrap, Selva Lacandona and Tumba de Pakal; world select and switching are on, and the
    /// first run plays straight into Selva (GM-19, GM-25).
    /// </summary>
    public class ShippingTests
    {
        const string CatalogPath = "Assets/Config/ScenarioCatalog.asset";

        [Test]
        public void BuildScenes_BootstrapSelvaAndPakal()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            CollectionAssert.AreEqual(new[] { ScenarioId.Selva, ScenarioId.Pakal },
                catalog.Scenarios.Where(d => d.Shipping).Select(d => d.Id).ToArray());
            Assert.AreEqual("Selva Lacandona", catalog.Get(ScenarioId.Selva).DisplayName);
            Assert.AreEqual("Tumba de Pakal", catalog.Get(ScenarioId.Pakal).DisplayName);
            Assert.AreEqual(2, catalog.ShippingCount);
            Assert.AreEqual(System.Enum.GetValues(typeof(ScenarioId)).Length, catalog.Count, "one definition per world");

            CollectionAssert.AreEqual(
                new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/Scenario_Selva.unity", "Assets/Scenes/Scenario_Pakal.unity" },
                EditorBuildSettings.scenes.Select(s => s.path).ToArray());
            Assert.IsTrue(EditorBuildSettings.scenes.All(s => s.enabled));
        }

        [Test]
        public void ShippingWorlds_HaveTheirLookAndEyebrow()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            Assert.IsInstanceOf<SelvaConfig>(catalog.Get(ScenarioId.Selva).World);
            Assert.IsInstanceOf<PakalConfig>(catalog.Get(ScenarioId.Pakal).World);
            foreach (ScenarioDefinition definition in catalog.Scenarios.Where(d => d.Shipping))
            {
                Assert.IsTrue(definition.TryGetLook(out _), $"{definition.Id}: its fog and key light");
                StringAssert.StartsWith(definition.DisplayName, definition.Eyebrow, $"{definition.Id}: the pause eyebrow names the world");
                Assert.IsNotEmpty(definition.Description, $"{definition.Id}: its card's line");
                Assert.AreEqual(2, definition.CardTags.Length, $"{definition.Id}: its card's chips");
            }
        }

        [Test]
        public void GameFlow_TwoShipping_FirstRunPlaysWithoutSelect()
        {
            using var configs = new TestConfigs();
            var settings = new SettingsModel(null, configs.Rules);
            var flow = new GameFlow(settings, new ProgressService(null), offersWorldSelect: true);

            flow.AcceptSafety(false);
            settings.PlayHeight = 0.9f;
            Assert.IsTrue(flow.CompleteHeightSetup());

            Assert.AreEqual(FlowState.Play, flow.State, "the first run plays straight into its boot world");
            Assert.IsTrue(flow.OffersWorldSelect, "both worlds: Pause › Choose a world and B/Y");
        }
    }
}
