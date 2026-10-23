using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// The reactive material table (PRD 5.7, GM-18): per reactive material, the channel it follows, whether it is a
    /// large-area element that may read only its flash-limited channel (GM-15), and its emission and albedo response.
    /// Seeded from the reference demo's 81 reactive groups and tuned in Phase 10; the setup writes it into the NM_Lit
    /// materials (<c>_Channel</c>, <c>_SafeChannel</c>, <c>_EmissionColor</c>, <c>_EmissionIdle/Peak</c>,
    /// <c>_AlbedoIdle/Peak</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Reactive Material Table", fileName = "ReactiveMaterialTable")]
    public sealed class ReactiveMaterialTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("The demo's reactive group, e.g. AR_Stela_Glyphs; the NM_Lit material of the same name uses this row.")]
            public string Name;

            [Tooltip("_NM_Channels index: 0–5 bands, 6 rms, 7 onset, 8 + pitch class; −1 for a bar note (Note).")]
            public int Channel;

            [Tooltip("MIDI note for the demo's per-note groups (marimba bars, GM-11b), else −1.")]
            public int Note;

            [Tooltip("Can subtend more than 10° in both axes (GM-15): reads only SafeChannel.")]
            public bool LargeArea;

            [Tooltip("_NM_ChannelsSafe index (0–7) for large-area materials, else −1.")]
            public int SafeChannel;

            [ColorUsage(false, true)] public Color EmissionColor;
            public float EmissionIdle;
            public float EmissionPeak;

            [Tooltip("Linear albedo multiplier at rest and at full drive.")]
            public Color AlbedoIdle;
            public Color AlbedoPeak;
        }

        public Entry[] Entries = Array.Empty<Entry>();

        public bool TryGet(string name, out Entry entry)
        {
            foreach (Entry candidate in Entries)
            {
                if (candidate.Name != name) continue;

                entry = candidate;
                return true;
            }

            entry = default;
            return false;
        }
    }
}
