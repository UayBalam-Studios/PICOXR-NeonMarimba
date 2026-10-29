using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Pakal
{
    /// <summary>
    /// The Ascension Surge's column of light (GM-30): shown while the Surge plays (its brightness is NM_Glow's Surge drive),
    /// it climbs from the stairway's foot to the landing over PakalConfig.AscentSeconds of reactive time
    /// (<see cref="AscentModel"/>), and starts again at the foot with the next Surge.
    /// </summary>
    public sealed class StairAscent : SurgeSetPiece
    {
        [SerializeField] PakalConfig _config;
        [SerializeField] Vector3 _foot;
        [SerializeField] Vector3 _top;

        float _start = -1f;

        protected override void Update()
        {
            base.Update();
            if (Globals != null && Globals.Surge.Envelope <= 0.001f) _start = -1f;
        }

        protected override void OnEnvelope(float envelope)
        {
            float now = Globals.ReactiveTime;
            if (_start < 0f) _start = now;
            transform.localPosition = AscentModel.Position(_foot, _top, now - _start, _config.AscentSeconds);
        }
    }
}
