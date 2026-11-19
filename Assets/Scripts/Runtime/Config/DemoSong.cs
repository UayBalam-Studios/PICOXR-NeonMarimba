using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>How hard a song's lesson is (UI-13's level chip).</summary>
    public enum SongLevel
    {
        Easy,
        Medium,
        Hard,
    }

    /// <summary>
    /// A song (GM-31, GM-32): its notes in beats at a tempo, written by the Editor's DemoSongBuilder from a
    /// SongArrangement (the arrangement lives in code there; this asset is its output). Notes are in time order. Its
    /// lesson tune (<see cref="Melody"/>) is the melody alone, one note at a time, split into phrases at
    /// <see cref="PhraseStarts"/>; a lesson plays a phrase at <see cref="LessonBpm"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Demo Song", fileName = "DemoSong")]
    public sealed class DemoSong : ScriptableObject
    {
        public string Title = "La Cucaracha";
        [Tooltip("Who the music is by: shown in the docs and the store's credits.")]
        public string Credit = "Traditional (Mexico); arranged for marimba by Uay Balam Studios";
        [Tooltip("The Songs panel's line under the title (UI-13).")]
        public string Line = "Traditional · Mexican folk song";
        public SongLevel Level = SongLevel.Easy;
        [Tooltip("The meter chip (UI-13): 4/4, 3/4, 6/8.")]
        public string Meter = "4/4";
        [Tooltip("Beats per minute; a beat is a quarter note, or a dotted quarter in 6/8.")]
        public float Bpm = 132f;
        public DemoNote[] Notes = Array.Empty<DemoNote>();

        [Header("Lesson (GM-32)")]
        [Tooltip("The tune alone, one note at a time, in beats at Bpm, from its pickup.")]
        public DemoNote[] Melody = Array.Empty<DemoNote>();
        [Tooltip("Index into Melody of each phrase's first note, in order; the first is 0.")]
        public int[] PhraseStarts = Array.Empty<int>();
        [Tooltip("The tempo a lesson plays each phrase at before the player's turn.")]
        public float LessonBpm = 96f;

        public double SecondsPerBeat => 60.0 / Mathf.Max(1f, Bpm);

        /// <summary>The time of note <paramref name="index"/> from the song's start, in seconds.</summary>
        public double TimeOf(int index) => Notes[index].Beat * SecondsPerBeat;

        /// <summary>The song's length: its last note's time (the marimba rings on after it).</summary>
        public double LengthSeconds => Notes.Length > 0 ? TimeOf(Notes.Length - 1) : 0.0;

        public int PhraseCount => PhraseStarts.Length;

        /// <summary>Melody index of phrase <paramref name="phrase"/>'s first note.</summary>
        public int PhraseFirst(int phrase) => PhraseStarts[phrase];

        /// <summary>How many notes phrase <paramref name="phrase"/> holds.</summary>
        public int PhraseLength(int phrase) =>
            (phrase + 1 < PhraseStarts.Length ? PhraseStarts[phrase + 1] : Melody.Length) - PhraseStarts[phrase];

        /// <summary>The lowest and highest notes of the lesson tune.</summary>
        public void MelodyRange(out int low, out int high) => RangeOf(Melody, out low, out high);

        /// <summary>The lowest and highest notes of the whole arrangement (what Listen plays).</summary>
        public void NotesRange(out int low, out int high) => RangeOf(Notes, out low, out high);

        static void RangeOf(DemoNote[] notes, out int low, out int high)
        {
            low = int.MaxValue;
            high = int.MinValue;
            for (int i = 0; i < notes.Length; i++)
            {
                low = Mathf.Min(low, notes[i].Midi);
                high = Mathf.Max(high, notes[i].Midi);
            }
        }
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
