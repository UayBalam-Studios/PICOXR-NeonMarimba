using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// One mallet's contact ring (GM-11b): a flat NM_Glow ring quad under the Instrument, placed and tinted each frame by
    /// InstrumentController from <see cref="ContactRingModel"/>, in the bar's note colour. A reused property block; no
    /// allocations.
    /// </summary>
    public sealed class ContactRingView : MonoBehaviour
    {
        static readonly int TintId = Shader.PropertyToID("_Tint");

        [SerializeField] MarimbaVisualConfig _visual;
        [SerializeField] MeshRenderer _renderer;

        MaterialPropertyBlock _block;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _renderer.enabled = false;
            transform.localScale = Vector3.one * _visual.ContactRingSize;
        }

        public void Show(in ContactRing ring, Color color)
        {
            if (!ring.Visible || ring.Strength <= 0.001f)
            {
                Hide();
                return;
            }

            transform.localPosition = ring.Position;
            _block.SetColor(TintId, color * (ring.Strength * _visual.ContactRingIntensity));
            _renderer.SetPropertyBlock(_block);
            if (!_renderer.enabled) _renderer.enabled = true;
        }

        public void Hide()
        {
            if (_renderer.enabled) _renderer.enabled = false;
        }
    }
}
