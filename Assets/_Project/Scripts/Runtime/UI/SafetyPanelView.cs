using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The first-launch safety notice (UI-02, XR-07, XR-10): "Before you play", the play-space and flashing-light
    /// warning, "I'm ready" and "Use Calm visuals" (sets Calm, then continues). Either one marks the notice as seen.
    /// </summary>
    public sealed class SafetyPanelView : PanelView
    {
        [SerializeField] UiButton _ready;
        [SerializeField] UiButton _calm;

        GameFlow _flow;

        protected override void Awake()
        {
            base.Awake();
            _ready.onClick.AddListener(OnReady);
            _calm.onClick.AddListener(OnCalm);
        }

        void Start() => GameServices.Registry.TryGet(out _flow);

        void OnReady() => _flow?.AcceptSafety(false);

        void OnCalm() => _flow?.AcceptSafety(true);
    }
}
