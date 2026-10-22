using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Scenarios.Common;

namespace UayBalam.NeonMarimba.Tests.Fakes
{
    /// <summary>
    /// Records scenario loads, unloads and transition steps in order. Completes immediately, or holds every callback
    /// until <see cref="CompletePending"/> when <see cref="Manual"/> is set (to test busy-ignore).
    /// </summary>
    public sealed class FakeScenarioLoader : IScenarioLoader, IScenarioTransition
    {
        readonly Queue<Action> _pending = new Queue<Action>();

        public readonly List<string> Calls = new List<string>();

        public bool Manual { get; set; }

        public void Load(string sceneName, Action done) => Record($"Load {sceneName}", done);

        public void Unload(string sceneName, Action done) => Record($"Unload {sceneName}", done);

        public void FadeOut(float seconds, Action done) => Record("FadeOut", done);

        public void FadeIn(float seconds, Action done) => Record("FadeIn", done);

        public void Apply(ScenarioId id) => Calls.Add($"Apply {id}");

        public void ShowTitle(ScenarioId id) => Calls.Add($"Title {id}");

        /// <summary>Runs every held callback (and any they queue) until none is left.</summary>
        public void CompletePending()
        {
            while (_pending.Count > 0) _pending.Dequeue()();
        }

        void Record(string call, Action done)
        {
            Calls.Add(call);
            if (Manual) _pending.Enqueue(done);
            else done();
        }
    }
}
