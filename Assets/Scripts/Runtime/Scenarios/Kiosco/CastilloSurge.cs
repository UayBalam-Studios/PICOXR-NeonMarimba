using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Kiosco
{
    /// <summary>
    /// The castillo's Surge (GM-35, a <see cref="SurgeSetPiece"/>): the wheels turn slowly always and, when a Surge starts,
    /// light from the bottom tier up and spin fast; the crown lights, spins and flies up, and bursts in a ring of light
    /// (<see cref="CastilloModel"/>). The sparks, the burst and the Surge's extra globos are its renderers, shown only while
    /// the Surge plays. Glows go through a property block (no per-frame allocations). On reactive time, so it holds still
    /// while paused. The standing castillos (the visual-quality pass) turn with it: their wheels as the front-right one's
    /// (wheel k of each as wheel k), their crowns with its crown's spin (they don't fly), their fire one glow each.
    /// </summary>
    public sealed class CastilloSurge : SurgeSetPiece
    {
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        [SerializeField] KioscoConfig _config;
        [SerializeField] Transform[] _wheels = System.Array.Empty<Transform>();
        [SerializeField] Renderer[] _wheelRenderers = System.Array.Empty<Renderer>();
        [SerializeField] Transform _crown;
        [SerializeField] Renderer _crownRenderer;
        [SerializeField] Transform _burst;
        [SerializeField] Renderer _burstRenderer;
        [SerializeField] Transform[] _otherWheels = System.Array.Empty<Transform>();   // each standing castillo's five, in turn
        [SerializeField] Transform[] _otherCrowns = System.Array.Empty<Transform>();
        [SerializeField] Renderer[] _otherFire = System.Array.Empty<Renderer>();

        MaterialPropertyBlock _block;
        Quaternion[] _wheelBase;
        float[] _wheelAngle;
        Vector3 _crownBase;
        float _crownAngle;
        Quaternion[] _otherWheelBase;
        float[] _otherWheelAngle;
        Quaternion[] _otherCrownBase;
        float _start = -1f;
        float _last = -1f;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _wheelBase = new Quaternion[_wheels.Length];
            _wheelAngle = new float[_wheels.Length];
            for (int k = 0; k < _wheels.Length; k++) _wheelBase[k] = _wheels[k].localRotation;
            if (_crown != null) _crownBase = _crown.localPosition;
            _otherWheelBase = new Quaternion[_otherWheels.Length];
            _otherWheelAngle = new float[_otherWheels.Length];
            for (int j = 0; j < _otherWheels.Length; j++) _otherWheelBase[j] = _otherWheels[j].localRotation;
            _otherCrownBase = new Quaternion[_otherCrowns.Length];
            for (int i = 0; i < _otherCrowns.Length; i++) _otherCrownBase[i] = _otherCrowns[i].localRotation;
        }

        protected override void Update()
        {
            base.Update();
            if (Globals == null || _config == null) return;

            float now = Globals.ReactiveTime;
            float dt = _last < 0f ? 0f : Mathf.Max(0f, now - _last);
            _last = now;
            bool surging = Globals.Surge.Envelope > 0.001f;
            if (!surging) _start = -1f;
            else if (_start < 0f) _start = now;
            float seconds = _start < 0f || now - _start > CastilloModel.Length(_config) ? -1f : now - _start;

            for (int k = 0; k < _wheels.Length; k++)
            {
                _wheelAngle[k] = Mathf.Repeat(_wheelAngle[k] + dt * CastilloModel.WheelSpin(_config, k, seconds) * Mathf.Rad2Deg, 360f);
                _wheels[k].localRotation = _wheelBase[k] * Quaternion.AngleAxis(_wheelAngle[k], Vector3.forward);
                if (k < _wheelRenderers.Length) SetGlow(_wheelRenderers[k], CastilloModel.WheelGlow(_config, k, seconds));
            }

            if (_crown != null)
            {
                _crownAngle = Mathf.Repeat(_crownAngle + dt * CastilloModel.CrownSpin(_config, seconds) * Mathf.Rad2Deg, 360f);
                _crown.localPosition = _crownBase + Vector3.up * CastilloModel.CrownHeight(_config, seconds);
                _crown.localRotation = Quaternion.AngleAxis(_crownAngle, Vector3.up);
                SetGlow(_crownRenderer, CastilloModel.CrownGlow(_config, seconds));
            }

            int perCastillo = Mathf.Max(1, _wheels.Length);
            for (int j = 0; j < _otherWheels.Length; j++)
            {
                int k = j % perCastillo;
                _otherWheelAngle[j] = Mathf.Repeat(_otherWheelAngle[j] + dt * CastilloModel.WheelSpin(_config, k, seconds) * Mathf.Rad2Deg, 360f);
                _otherWheels[j].localRotation = _otherWheelBase[j] * Quaternion.AngleAxis(_otherWheelAngle[j], Vector3.forward);
            }

            for (int i = 0; i < _otherCrowns.Length; i++)
                _otherCrowns[i].localRotation = _otherCrownBase[i] * Quaternion.AngleAxis(_crownAngle, Vector3.up);
            float otherGlow = CastilloModel.OthersGlow(_config, seconds);
            for (int i = 0; i < _otherFire.Length; i++) SetGlow(_otherFire[i], otherGlow);

            if (_burst != null)
            {
                _burst.localScale = Vector3.one * CastilloModel.BurstSize(_config, seconds);
                SetGlow(_burstRenderer, CastilloModel.BurstGlow(_config, seconds));
            }
        }

        void SetGlow(Renderer target, float intensity)
        {
            if (target == null) return;
            target.GetPropertyBlock(_block);
            _block.SetFloat(IntensityId, intensity);
            target.SetPropertyBlock(_block);
        }
    }
}
