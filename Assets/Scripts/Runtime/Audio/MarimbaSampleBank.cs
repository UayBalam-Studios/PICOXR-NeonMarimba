using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// The marimba samples (GM-09, GM-10): 61 notes (MIDI 36–96) × 3 layers, indexed (midi − 36) × 3 + layer. Filled
    /// by SetupInstrument from the generated Marimba_&lt;midi&gt;_&lt;S|M|H&gt; clips.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Audio/Marimba Sample Bank", fileName = "MarimbaSampleBank")]
    public sealed class MarimbaSampleBank : ScriptableObject
    {
        public const int LowMidi = NoteMath.LowestMidi;
        public const int HighMidi = NoteMath.HighestMidi;
        public const int LayerCount = 3;
        public const int ClipCount = (HighMidi - LowMidi + 1) * LayerCount; // 183

        public AudioClip[] Clips = new AudioClip[ClipCount];

        public static int IndexOf(int midi, SampleLayer layer) => (midi - LowMidi) * LayerCount + (int)layer;

        /// <summary>The clip for a note and layer, or null outside the bank.</summary>
        public AudioClip Get(int midi, SampleLayer layer)
        {
            if (midi < LowMidi || midi > HighMidi || Clips == null) return null;

            int index = IndexOf(midi, layer);
            return index < Clips.Length ? Clips[index] : null;
        }
    }
}
