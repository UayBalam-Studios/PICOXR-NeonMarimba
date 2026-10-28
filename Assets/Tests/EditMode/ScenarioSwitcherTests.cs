using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    public class ScenarioSwitcherTests
    {
        static readonly List<ScenarioId> All = new List<ScenarioId>
        {
            ScenarioId.SynthHorizon, ScenarioId.Abyss, ScenarioId.CrystalCavern, ScenarioId.Selva, ScenarioId.Celestial,
        };

        FakeScenarioLoader _fake;
        ScenarioSwitcher _switcher;

        [SetUp]
        public void SetUp()
        {
            _fake = new FakeScenarioLoader();
            _switcher = new ScenarioSwitcher(All, id => $"Scenario_{id}", _fake, _fake, 0.25f, 0.35f);
        }

        [Test]
        public void Next_WrapsToFirst()
        {
            _switcher.Boot(ScenarioId.Celestial);
            Assert.IsTrue(_switcher.Next());
            Assert.AreEqual(ScenarioId.SynthHorizon, _switcher.Current);
        }

        [Test]
        public void Prev_WrapsToLast()
        {
            _switcher.Boot(ScenarioId.SynthHorizon);
            Assert.IsTrue(_switcher.Previous());
            Assert.AreEqual(ScenarioId.Celestial, _switcher.Current);

            // Only the scenarios in this build take part in the wrap.
            var three = new ScenarioSwitcher(new List<ScenarioId> { ScenarioId.SynthHorizon, ScenarioId.Abyss, ScenarioId.CrystalCavern },
                id => $"Scenario_{id}", _fake, _fake, 0.25f, 0.35f);
            three.Boot(ScenarioId.SynthHorizon);
            three.Previous();
            Assert.AreEqual(ScenarioId.CrystalCavern, three.Current);
        }

        [Test]
        public void TwoShippingWorlds_WrapBetweenSelvaAndPakal()
        {
            var shipping = new ScenarioSwitcher(new List<ScenarioId> { ScenarioId.Selva, ScenarioId.Pakal }, id => $"Scenario_{id}", _fake, _fake,
                0.25f, 0.35f);
            shipping.Boot(ScenarioId.Selva);
            Assert.IsTrue(shipping.Next());
            Assert.AreEqual(ScenarioId.Pakal, shipping.Current);
            Assert.IsTrue(shipping.Next());
            Assert.AreEqual(ScenarioId.Selva, shipping.Current, "Next wraps back");
            Assert.IsTrue(shipping.Previous());
            Assert.AreEqual(ScenarioId.Pakal, shipping.Current, "and so does Previous");
        }

        [Test]
        public void SwitchWhileBusy_Ignored()
        {
            _switcher.Boot(ScenarioId.SynthHorizon);
            _fake.Manual = true;

            Assert.IsTrue(_switcher.SwitchTo(ScenarioId.Abyss));
            Assert.IsTrue(_switcher.IsBusy);
            Assert.IsFalse(_switcher.SwitchTo(ScenarioId.CrystalCavern), "ignored while fading out");
            Assert.IsFalse(_switcher.Next());

            _fake.CompletePending();
            Assert.IsFalse(_switcher.IsBusy);
            Assert.AreEqual(ScenarioId.Abyss, _switcher.Current);
        }

        [Test]
        public void SwitchToCurrent_NoReload()
        {
            _switcher.Boot(ScenarioId.Abyss);
            _fake.Calls.Clear();

            Assert.IsFalse(_switcher.SwitchTo(ScenarioId.Abyss));
            Assert.IsEmpty(_fake.Calls);
        }

        [Test]
        public void Sequence_FadeUnloadLoadApplyFade()
        {
            _switcher.Boot(ScenarioId.SynthHorizon);
            CollectionAssert.AreEqual(new[] { "Load Scenario_SynthHorizon", "Apply SynthHorizon", "FadeIn", "Title SynthHorizon" }, _fake.Calls,
                "boot: no fade-out, no unload");

            _fake.Calls.Clear();
            _switcher.SwitchTo(ScenarioId.CrystalCavern);
            CollectionAssert.AreEqual(new[]
            {
                "FadeOut", "Unload Scenario_SynthHorizon", "Load Scenario_CrystalCavern", "Apply CrystalCavern", "FadeIn", "Title CrystalCavern",
            }, _fake.Calls);
            Assert.AreEqual(SwitchPhase.Idle, _switcher.Phase);
        }

        [Test]
        public void Visited_Recorded()
        {
            _switcher.Boot(ScenarioId.SynthHorizon);
            _switcher.SwitchTo(ScenarioId.CrystalCavern);
            _switcher.SwitchTo(ScenarioId.Celestial);

            int expected = (1 << (int)ScenarioId.SynthHorizon) | (1 << (int)ScenarioId.CrystalCavern) | (1 << (int)ScenarioId.Celestial);
            Assert.AreEqual(expected, _switcher.VisitedMask);
        }
    }

    public class HoldButtonTests
    {
        const float Dt = 1f / 90f;

        [Test]
        public void Hold0_4s_FiresOnce()
        {
            var button = new HoldButton(0.4f);
            int fired = 0;
            for (int frame = 0; frame < 90; frame++)
            {
                if (button.Update(true, Dt))
                {
                    fired++;
                    Assert.AreEqual(0.4f, (frame + 1) * Dt, Dt, "fires when the hold reaches 0.4 s");
                }
            }

            Assert.AreEqual(1, fired, "holding longer doesn't refire");
            button.Update(false, Dt);
            for (int frame = 0; frame < 40; frame++) fired += button.Update(true, Dt) ? 1 : 0;
            Assert.AreEqual(2, fired, "re-armed by the release");
        }

        [Test]
        public void ReleaseEarly_NoFire()
        {
            var button = new HoldButton(0.4f);
            for (int frame = 0; frame < 30; frame++) Assert.IsFalse(button.Update(true, Dt)); // 0.33 s
            Assert.IsFalse(button.Update(false, Dt));
            for (int frame = 0; frame < 30; frame++) Assert.IsFalse(button.Update(true, Dt), "the hold starts over");
        }
    }
}
