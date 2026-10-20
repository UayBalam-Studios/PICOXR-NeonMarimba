using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>One mallet in controller space (GM-04).</summary>
    public sealed class MalletModel
    {
        readonly StrikeConfig _config;
        float _angleDegrees;
        Vector3 _direction;

        public MalletModel(StrikeConfig config)
        {
            _config = config;
            AngleDegrees = config.MalletAngleDefault;
        }

        /// <summary>Shaft pitch in degrees; positive pitches the head down.</summary>
        public float AngleDegrees
        {
            get => _angleDegrees;
            set
            {
                _angleDegrees = value;
                _direction = Quaternion.Euler(value, 0f, 0f) * Vector3.forward;
            }
        }

        public Vector3 ShaftOrigin => _config.GripLocalOffset;

        public Vector3 Direction => _direction;

        public Vector3 HeadCenter => ShaftOrigin + _direction * _config.ShaftLength;

        /// <summary>The poke point (XR-13): head center + direction × HeadRadius.</summary>
        public Vector3 Tip => HeadCenter + _direction * _config.HeadRadius;

        public float HeadRadius => _config.HeadRadius;
    }
}
