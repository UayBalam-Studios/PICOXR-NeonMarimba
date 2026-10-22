using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Base Surge set piece (GM-17, GM-19): its renderers are enabled only while the Surge envelope is above zero.
    /// Brightness itself comes from _NM_State.z in the shaders. Subclasses override <see cref="OnEnvelope"/> for
    /// transform-driven extras.
    /// </summary>
    public class SurgeSetPiece : MonoBehaviour
    {
        [SerializeField] Renderer[] _renderers = System.Array.Empty<Renderer>();

        ReactiveGlobals _globals;
        bool _visible = true;

        protected ReactiveGlobals Globals => _globals;

        protected virtual void Start()
        {
            GameServices.Registry.TryGet(out _globals);
            SetVisible(false);
        }

        protected virtual void Update()
        {
            if (_globals == null) return;

            float envelope = _globals.Surge.Envelope;
            bool visible = envelope > 0.001f;
            if (visible != _visible) SetVisible(visible);
            if (visible) OnEnvelope(envelope);
        }

        /// <summary>Called each frame the Surge is visible, with its envelope (0..1).</summary>
        protected virtual void OnEnvelope(float envelope)
        {
        }

        void SetVisible(bool visible)
        {
            _visible = visible;
            foreach (Renderer r in _renderers) r.enabled = visible;
        }
    }
}
