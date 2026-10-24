using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The height setup (UI-03), plain C#. The bars go where the player holds the mallets: the play height is the mean
    /// mallet-head center height minus the head radius (so the bar tops meet the heads), clamped to the GM-03 limits.
    /// Pulling a trigger places the marimba there, unless that hand's ray is on a UI target (then the pull is a UI click)
    /// or no mallet is tracked. The size cards write the range. Heights are in Camera Offset space.
    /// </summary>
    public sealed class HeightSetupModel
    {
        readonly SettingsModel _settings;
        readonly float _headRadius;
        readonly float _minHeight;
        readonly float _maxHeight;

        public HeightSetupModel(SettingsModel settings, float headRadius, float minHeight, float maxHeight)
        {
            _settings = settings;
            _headRadius = headRadius;
            _minHeight = minHeight;
            _maxHeight = maxHeight;
        }

        public RangePreset Size => _settings.Range;

        /// <summary>The play height for mallet heads whose mean center height is <paramref name="meanHeadY"/> (the ghost bars, the readout).</summary>
        public float HeightFor(float meanHeadY) => Mathf.Clamp(meanHeadY - _headRadius, _minHeight, _maxHeight);

        /// <summary>A trigger pull: sets PlayHeight and returns true when it places the marimba.</summary>
        public bool TryPlace(bool triggerPulled, bool rayOnUi, bool headsTracked, float meanHeadY)
        {
            if (!triggerPulled || rayOnUi || !headsTracked) return false;

            _settings.PlayHeight = HeightFor(meanHeadY);
            return true;
        }

        public void ChooseSize(RangePreset size) => _settings.Range = size;
    }
}
