using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>One sound of the drum kit (GM-34): its clip, its level, and the world's bands a hit of it raises.</summary>
    [Serializable]
    public sealed class DrumSound
    {
        public DrumVoice Voice;
        public AudioClip Clip;
        [Tooltip("Its level in the kit (× the hit's velocity × Level × Master × Metronome).")]
        [Range(0f, 1f)] public float Gain = 1f;
        [Tooltip("How much a hit raises each of the six bands (low, lowmid, mid, presence, brilliance, click), × WorldScale.")]
        public float[] Bands = new float[6];

        public DrumSound()
        {
        }

        public DrumSound(DrumVoice voice, float gain, float low, float lowMid, float mid, float presence, float brilliance, float click)
        {
            Voice = voice;
            Gain = gain;
            Bands = new[] { low, lowMid, mid, presence, brilliance, click };
        }
    }

    /// <summary>
    /// The drum loops (GM-34): the grooves in the console's order (after Click), the kit's sounds in
    /// <see cref="DrumVoice"/> order, and how gently a hit moves the world.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Drum Config", fileName = "DrumConfig")]
    public sealed class DrumConfig : ScriptableObject
    {
        [Tooltip("The grooves, in the console's order after Click (UI-08).")]
        public DrumGroove[] Grooves = Array.Empty<DrumGroove>();

        [Tooltip("The kit, one per DrumVoice in its order.")]
        public DrumSound[] Sounds = DefaultSounds();

        [Tooltip("The whole kit's level, under the Metronome slider (AUD-04).")]
        [Range(0f, 1f)] public float Level = 0.8f;

        [Header("The world (gently)")]
        [Tooltip("A hit raises the bands by its velocity × its sound's Bands × this: well under a note's.")]
        [Range(0f, 1f)] public float WorldScale = 0.4f;
        [Tooltip("A hit raises the onset channel by its velocity × this (a note raises it to 1).")]
        [Range(0f, 1f)] public float WorldOnset = 0.25f;

        /// <summary>The kit as specified (the sounds' clips are wired by the setup).</summary>
        public static DrumSound[] DefaultSounds() => new[]
        {
            new DrumSound(DrumVoice.Kick, 1f, 1f, 0.3f, 0f, 0f, 0f, 0f),
            new DrumSound(DrumVoice.Snare, 0.8f, 0f, 0.4f, 0f, 0.6f, 0.3f, 0f),
            new DrumSound(DrumVoice.Rim, 0.7f, 0f, 0f, 0f, 0.5f, 0.5f, 0f),
            new DrumSound(DrumVoice.Hat, 0.55f, 0f, 0f, 0f, 0f, 0.2f, 0.7f),
            new DrumSound(DrumVoice.Shaker, 0.6f, 0f, 0f, 0f, 0f, 0.3f, 0.5f),
            new DrumSound(DrumVoice.Scrape, 0.7f, 0f, 0f, 0f, 0.3f, 0.6f, 0f),
            new DrumSound(DrumVoice.ScrapeShort, 0.65f, 0f, 0f, 0f, 0.2f, 0.4f, 0f),
            new DrumSound(DrumVoice.Conga, 0.8f, 0.4f, 0.7f, 0.3f, 0f, 0f, 0f),
        };

        /// <summary>The sound of <paramref name="voice"/>, or null if the kit doesn't have it.</summary>
        public DrumSound Sound(DrumVoice voice)
        {
            int index = (int)voice;
            return index >= 0 && index < Sounds.Length ? Sounds[index] : null;
        }
    }
}
