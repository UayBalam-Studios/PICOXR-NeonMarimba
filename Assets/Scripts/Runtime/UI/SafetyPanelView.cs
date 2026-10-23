using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The first-launch safety notice (UI-02, XR-07, XR-10; mockup "Safety notice"): "Before you play" with the flashing
    /// light warning, the play space, and the Calm visuals toggle (off by default). Continue marks the notice as seen and
    /// applies Calm if the toggle is on.
    /// </summary>
    public sealed class SafetyPanelView : PanelView
    {
        [SerializeField] UiButton _continue;
        [SerializeField] UiToggle _calm;

        GameFlow _flow;

        protected override void Awake()
        {
            base.Awake();
            _continue.onClick.AddListener(OnContinue);
        }

        void Start() => GameServices.Registry.TryGet(out _flow);

        protected override void OnShown() => _calm.SetValue(false, false);

        void OnContinue() => _flow?.AcceptSafety(_calm.Value);
    }
}
