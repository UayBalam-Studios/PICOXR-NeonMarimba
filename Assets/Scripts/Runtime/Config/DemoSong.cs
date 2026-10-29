using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// A demo song (GM-31): its notes in beats at a tempo, written by the Editor's DemoSongBuilder (the arrangement lives in
    /// code there; this asset is its output). Notes are in time order.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Demo Song", fileName = "DemoSong")]
    public sealed class DemoSong : ScriptableObject
    {
        public string Title = "La Cucaracha";
        [Tooltip("Who the music is by: shown in the docs and the store's credits.")]
        public string Credit = "Traditional (Mexico); arranged for marimba by Uay Balam Studios";
        public float Bpm = 132f;
        public DemoNote[] Notes = Array.Empty<DemoNote>();

        public double SecondsPerBeat => 60.0 / Mathf.Max(1f, Bpm);

        /// <summary>The time of note <paramref name="index"/> from the song's start, in seconds.</summary>
        public double TimeOf(int index) => Notes[index].Beat * SecondsPerBeat;

        /// <summary>The song's length: its last note's time (the marimba rings on after it).</summary>
        public double LengthSeconds => Notes.Length > 0 ? TimeOf(Notes.Length - 1) : 0.0;
    }

    /// <summary>One struck note: when (beats from the start), which (MIDI) and how hard (0..1).</summary>
    [Serializable]
    public struct DemoNote
    {
        public float Beat;
        public int Midi;
        public float Velocity;

        public DemoNote(float beat, int midi, float velocity)
        {
            Beat = beat;
            Midi = midi;
            Velocity = velocity;
        }
    }
}
