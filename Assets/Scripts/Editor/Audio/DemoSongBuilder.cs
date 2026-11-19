using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// The songs (GM-31, GM-32): each <see cref="SongArrangement"/> — La Cucaracha, La Golondrina, Sobre las Olas and Jarabe
    /// Tapatío, in the Songs panel's order — written into Assets/Config/Demo/Song_&lt;Name&gt;.asset with its lesson tune and
    /// phrases. GM-31's DemoSong.asset is moved to Song_LaCucaracha.asset once (its id, and so every reference, stays).
    /// Deterministic and idempotent.
    /// </summary>
    public static class DemoSongBuilder
    {
        public const string Folder = "Assets/Config/Demo";

        /// <summary>GM-31's single song, before the songs had names.</summary>
        public const string LegacySongPath = Folder + "/DemoSong.asset";

        /// <summary>The songs in the Songs panel's order.</summary>
        public static readonly SongArrangement[] Arrangements =
        {
            new LaCucarachaArrangement(),
            new LaGolondrinaArrangement(),
            new SobreLasOlasArrangement(),
            new JarabeTapatioArrangement(),
        };

        public static string SongPath(SongArrangement arrangement) => $"{Folder}/Song_{arrangement.AssetName}.asset";

        /// <summary>La Cucaracha's asset (GM-31's demo song).</summary>
        public static string SongPath() => SongPath(Arrangements[0]);

        [MenuItem("Tools/NeonMarimba/Setup/Songs - Build Songs")]
        public static DemoSong[] Build()
        {
            SetupUtils.EnsureFolder(Folder);
            string first = SongPath(Arrangements[0]);
            if (AssetDatabase.LoadAssetAtPath<DemoSong>(LegacySongPath) != null && AssetDatabase.LoadAssetAtPath<DemoSong>(first) == null)
            {
                string error = AssetDatabase.MoveAsset(LegacySongPath, first);
                if (!string.IsNullOrEmpty(error)) Debug.LogError($"[Setup] Moving {LegacySongPath}: {error}");
                else Debug.Log($"[Setup] {LegacySongPath} is now {first}.");
            }

            var songs = new DemoSong[Arrangements.Length];
            for (int i = 0; i < Arrangements.Length; i++) songs[i] = Write(Arrangements[i]);
            AssetDatabase.SaveAssets();
            return songs;
        }

        static DemoSong Write(SongArrangement arrangement)
        {
            var song = SetupUtils.EnsureAsset<DemoSong>(SongPath(arrangement));
            var melody = new List<DemoNote>();
            var phrases = new List<int>();
            arrangement.Melody(melody, phrases);

            song.Title = arrangement.Title;
            song.Credit = arrangement.Credit;
            song.Line = arrangement.Line;
            song.Level = arrangement.Level;
            song.Meter = arrangement.Meter;
            song.Bpm = arrangement.Bpm;
            song.Notes = arrangement.Arrange().ToArray();
            song.Melody = melody.ToArray();
            song.PhraseStarts = phrases.ToArray();
            song.LessonBpm = arrangement.LessonBpm;
            EditorUtility.SetDirty(song);
            return song;
        }

        /// <summary>"1:17": a song's length as the Songs panel shows it (its last note, rounded up to a second).</summary>
        public static string FormatLength(DemoSong song)
        {
            int seconds = Mathf.CeilToInt((float)song.LengthSeconds);
            return $"{seconds / 60}:{seconds % 60:00}";
        }
    }
}
