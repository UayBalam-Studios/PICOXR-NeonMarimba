using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Tests.Fakes
{
    /// <summary>Fresh config instances (their C# defaults) for tests; Dispose destroys them.</summary>
    public sealed class TestConfigs : IDisposable
    {
        public readonly InstrumentConfig Instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
        public readonly StrikeConfig Strike = ScriptableObject.CreateInstance<StrikeConfig>();
        public readonly PlacementConfig Placement = ScriptableObject.CreateInstance<PlacementConfig>();
        public readonly ReactiveConfig Reactive = ScriptableObject.CreateInstance<ReactiveConfig>();
        public readonly AudioConfig Audio = ScriptableObject.CreateInstance<AudioConfig>();
        public readonly FeedbackConfig Feedback = ScriptableObject.CreateInstance<FeedbackConfig>();
        public readonly ComfortConfig Comfort = ScriptableObject.CreateInstance<ComfortConfig>();
        public readonly LooperConfig Looper = ScriptableObject.CreateInstance<LooperConfig>();

        public SettingsRules Rules => new SettingsRules(Instrument, Strike, Placement, Reactive, Audio, Feedback, Comfort, Looper);

        public void Dispose()
        {
            Object.DestroyImmediate(Instrument);
            Object.DestroyImmediate(Strike);
            Object.DestroyImmediate(Placement);
            Object.DestroyImmediate(Reactive);
            Object.DestroyImmediate(Audio);
            Object.DestroyImmediate(Feedback);
            Object.DestroyImmediate(Comfort);
            Object.DestroyImmediate(Looper);
        }
    }
}
