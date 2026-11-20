using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    public class ScenarioSwitcherTests
    {
        static readonly List<ScenarioId> All = new List<ScenarioId> { ScenarioId.Selva, ScenarioId.Pakal, ScenarioId.Kiosco };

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
            _switcher.Boot(ScenarioId.Kiosco);
            Assert.IsTrue(_switcher.Next());
            Assert.AreEqual(ScenarioId.Selva, _switcher.Current);
        }

        [Test]
        public void Prev_WrapsToLast()
        {
            _switcher.Boot(ScenarioId.Selva);
            Assert.IsTrue(_switcher.Previous());
            Assert.AreEqual(ScenarioId.Kiosco, _switcher.Current);
        }

        [Test]
        public void ThreeShippingWorlds_CycleSelvaPakalKiosco()
        {
            _switcher.Boot(ScenarioId.Selva);
            Assert.IsTrue(_switcher.Next());
            Assert.AreEqual(ScenarioId.Pakal, _switcher.Current);
            Assert.IsTrue(_switcher.Next());
            Assert.AreEqual(ScenarioId.Kiosco, _switcher.Current);
            Assert.IsTrue(_switcher.Next());
            Assert.AreEqual(ScenarioId.Selva, _switcher.Current, "Next wraps back");
            Assert.IsTrue(_switcher.Previous());
            Assert.AreEqual(ScenarioId.Kiosco, _switcher.Current, "and so does Previous");
        }

        [Test]
        public void SwitchWhileBusy_Ignored()
        {
            _switcher.Boot(ScenarioId.Selva);
            _fake.Manual = true;

            Assert.IsTrue(_switcher.SwitchTo(ScenarioId.Pakal));
            Assert.IsTrue(_switcher.IsBusy);
            Assert.IsFalse(_switcher.SwitchTo(ScenarioId.Selva), "ignored while fading out");
            Assert.IsFalse(_switcher.Next());

            _fake.CompletePending();
            Assert.IsFalse(_switcher.IsBusy);
            Assert.AreEqual(ScenarioId.Pakal, _switcher.Current);
        }

        [Test]
        public void SwitchToCurrent_NoReload()
        {
            _switcher.Boot(ScenarioId.Pakal);
            _fake.Calls.Clear();

            Assert.IsFalse(_switcher.SwitchTo(ScenarioId.Pakal));
            Assert.IsEmpty(_fake.Calls);
        }

        [Test]
        public void Sequence_FadeUnloadLoadApplyFade()
        {
            _switcher.Boot(ScenarioId.Selva);
            CollectionAssert.AreEqual(new[] { "Load Scenario_Selva", "Apply Selva", "FadeIn", "Title Selva" }, _fake.Calls,
                "boot: no fade-out, no unload");

            _fake.Calls.Clear();
            _switcher.SwitchTo(ScenarioId.Pakal);
            CollectionAssert.AreEqual(new[]
            {
                "FadeOut", "Unload Scenario_Selva", "Load Scenario_Pakal", "Apply Pakal", "FadeIn", "Title Pakal",
            }, _fake.Calls);
            Assert.AreEqual(SwitchPhase.Idle, _switcher.Phase);
        }

        [Test]
        public void Visited_Recorded()
        {
            _switcher.Boot(ScenarioId.Selva);
            _switcher.SwitchTo(ScenarioId.Pakal);

            int expected = (1 << (int)ScenarioId.Selva) | (1 << (int)ScenarioId.Pakal);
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
