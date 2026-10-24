using System.Linq;
using NUnit.Framework;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;
using UnityEditor;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>PRD v2.0: the build holds Bootstrap and Selva Lacandona only, and boots straight into it (GM-19, GM-25).</summary>
    public class ShippingTests
    {
        const string CatalogPath = "Assets/Config/ScenarioCatalog.asset";

        [Test]
        public void BuildScenes_BootstrapAndSelvaOnly()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            CollectionAssert.AreEqual(new[] { ScenarioId.Selva }, catalog.Scenarios.Where(d => d.Shipping).Select(d => d.Id).ToArray());
            Assert.AreEqual("Selva Lacandona", catalog.Get(ScenarioId.Selva).DisplayName);
            Assert.AreEqual(1, catalog.ShippingCount);

            CollectionAssert.AreEqual(new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/Scenario_Selva.unity" },
                EditorBuildSettings.scenes.Select(s => s.path).ToArray());
            Assert.IsTrue(EditorBuildSettings.scenes.All(s => s.enabled));
        }

        [Test]
        public void GameFlow_OneShipping_NoSelect()
        {
            using var configs = new TestConfigs();
            var settings = new SettingsModel(null, configs.Rules);
            var flow = new GameFlow(settings, new ProgressService(null), offersWorldSelect: false);

            flow.AcceptSafety(false);
            settings.PlayHeight = 0.9f;
            Assert.IsTrue(flow.CompleteHeightSetup());

            Assert.AreEqual(FlowState.Play, flow.State);
            Assert.IsFalse(flow.OffersWorldSelect);
            Assert.IsFalse(flow.SelectPending, "with one shipping world the first height setup goes straight to play");
        }
    }
}
