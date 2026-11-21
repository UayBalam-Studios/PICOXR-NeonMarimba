using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>PRD v2.2 (GM-18): each world brings its own fog and key light, read from its config on every switch.</summary>
    public class WorldLookTests
    {
        [Test]
        public void SelvaAndPakal_ReadTheirConfigs()
        {
            var selva = ScriptableObject.CreateInstance<SelvaConfig>();
            var pakal = ScriptableObject.CreateInstance<PakalConfig>();
            try
            {
                Assert.IsTrue(WorldLook.TryRead(selva, out WorldLook selvaLook));
                Assert.AreEqual(selva.FogColor, selvaLook.FogColor);
                Assert.AreEqual(selva.FogDensity, selvaLook.FogDensity);
                Assert.AreEqual(selva.KeyLightPosition, selvaLook.KeyLightPosition);

                Assert.IsTrue(WorldLook.TryRead(pakal, out WorldLook pakalLook));
                Assert.AreEqual(0.028f, pakalLook.FogDensity, 1e-6f, "the standalone's crypt fog");
                Assert.AreEqual(new Vector3(0.4f, 3.2f, -2.2f), pakalLook.KeyLightPosition, "the standalone's key, z flipped");
                Assert.AreNotEqual(selvaLook.FogColor, pakalLook.FogColor);

                Assert.IsFalse(WorldLook.TryRead(null, out _));
            }
            finally
            {
                Object.DestroyImmediate(selva);
                Object.DestroyImmediate(pakal);
            }
        }

        [Test]
        public void Kiosco_ReadsItsConfig_AndCarriesPools()
        {
            var kiosco = ScriptableObject.CreateInstance<KioscoConfig>();
            try
            {
                Assert.IsTrue(WorldLook.TryRead(kiosco, out WorldLook look));
                Assert.AreEqual(0.008f, look.FogDensity, 1e-6f, "the thin highland haze (the Kiosco realism feature; the standalone's was 0.011)");
                Assert.AreEqual(new Vector3(0f, 4.2f, 0.2f), look.KeyLightPosition, "the chandelier over the marimba, z flipped");
                Assert.IsInstanceOf<ILightPoolSource>(kiosco, "the plaza's channel-driven lights become pools");
                LightPool[] pools = ((ILightPoolSource)kiosco).Pools;
                Assert.LessOrEqual(pools.Length, LightPools.Capacity);
                foreach (LightPool pool in pools) Assert.That(pool.SafeChannel, Is.InRange(0, 7), $"{pool.Name}: a flash-limited channel (GM-15)");
                Assert.AreEqual(14, kiosco.PointLights.Length, "plaza.js's eleven lights and a light for each standing castillo");
            }
            finally
            {
                Object.DestroyImmediate(kiosco);
            }
        }

        [Test]
        public void EveryShippingWorld_ConfigIsALookSource()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<ScenarioCatalog>("Assets/Config/ScenarioCatalog.asset");
            foreach (ScenarioDefinition definition in catalog.Scenarios)
            {
                if (definition == null || !definition.Shipping) continue;
                Assert.IsInstanceOf<IWorldLookSource>(definition.World, $"{definition.Id}: its config gives its fog and key light");
            }
        }

        [Test]
        public void Writer_FogAndKeyLight_FollowTheLook()
        {
            var look = new WorldLook(new Color(0.2f, 0.4f, 0.6f), 0.03f, 0.5f, new Vector3(0f, 3f, -4f), 0.8f);
            Vector4 fog = ReactiveGlobalsWriter.Fog(look, Color.black);
            Color expected = Color.Lerp(look.FogColor, Color.black, 0.5f).linear;
            Assert.AreEqual(expected.r, fog.x, 1e-5f);
            Assert.AreEqual(expected.b, fog.z, 1e-5f);
            Assert.AreEqual(0.03f, fog.w, 1e-6f, "w is the exponential density");

            Vector4 key = ReactiveGlobalsWriter.KeyLight(look);
            Assert.AreEqual(1f, new Vector3(key.x, key.y, key.z).magnitude, 1e-5f, "a unit direction");
            Assert.AreEqual(-0.8f, key.z, 1e-5f);
            Assert.AreEqual(0.8f, key.w, 1e-6f, "w is the intensity");
        }

        [Test]
        public void Definition_LooksThroughItsWorld()
        {
            var definition = ScriptableObject.CreateInstance<ScenarioDefinition>();
            var pakal = ScriptableObject.CreateInstance<PakalConfig>();
            try
            {
                Assert.IsFalse(definition.TryGetLook(out _), "no World: ReactiveGlobals falls back to its default world");
                definition.World = pakal;
                Assert.IsTrue(definition.TryGetLook(out WorldLook look));
                Assert.AreEqual(pakal.FogDensity, look.FogDensity);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(pakal);
            }
        }
    }
}
