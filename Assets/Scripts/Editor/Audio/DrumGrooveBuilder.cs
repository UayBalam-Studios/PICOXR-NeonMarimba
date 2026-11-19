using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Writes the drum loops (GM-34) as <c>Config/Drums/Groove_*.asset</c>, in the console's order after Click. The
    /// patterns are our own, written here in steps (a step is a sixteenth in 4/4 and 3/4, an eighth in 6/8):
    /// - Cumbia (4/4, 2 bars): the guacharaca's long scrape on each beat and two short ones after it, the kick on 1 and 3,
    ///   a rim click on 2 and 4, and the conga's "dum-dum" into the next bar.
    /// - Pop (4/4, 2 bars): eighth-note hi-hats, the snare on 2 and 4, the kick on 1, 3 and the "and" of 3 (and a push
    ///   before 3 in the second bar).
    /// - Vals (3/4, 2 bars): boom-chk-chk — the kick on 1, snare and hat on 2 and 3, a shaker between, a conga pickup.
    /// - Son (6/8, 2 bars, the beat a dotted quarter): a shaker on every eighth, the first bar accented in two (6/8), the
    ///   second in three (3/4, the sesquialtera of son and huapango), the kick on those accents and a rim click between.
    /// Deterministic: rerunning writes the same assets.
    /// </summary>
    public static class DrumGrooveBuilder
    {
        public const string Folder = "Assets/Config/Drums";

        /// <summary>The grooves' asset names, in the console's order after Click.</summary>
        public static readonly string[] Names = { "Cumbia", "Pop", "Vals", "Son" };

        public static string GroovePath(string name) => $"{Folder}/Groove_{name}.asset";

        public static DrumGroove[] Build()
        {
            SetupUtils.EnsureFolder(Folder);
            var grooves = new[]
            {
                Write("Cumbia", "Cumbia", "4/4", 4, 4, 2, Cumbia()),
                Write("Pop", "Pop", "4/4", 4, 4, 2, Pop()),
                Write("Vals", "Vals", "3/4", 3, 4, 2, Vals()),
                Write("Son", "Son", "6/8", 2, 3, 2, Son()),
            };
            AssetDatabase.SaveAssets();
            return grooves;
        }

        static DrumGroove Write(string name, string title, string meter, int beatsPerBar, int stepsPerBeat, int bars, List<DrumHit> hits)
        {
            var groove = SetupUtils.EnsureAsset<DrumGroove>(GroovePath(name));
            hits.Sort((a, b) => a.Step != b.Step ? a.Step.CompareTo(b.Step) : a.Voice.CompareTo(b.Voice));
            groove.Title = title;
            groove.Meter = meter;
            groove.BeatsPerBar = beatsPerBar;
            groove.StepsPerBeat = stepsPerBeat;
            groove.Bars = bars;
            groove.Hits = hits.ToArray();
            EditorUtility.SetDirty(groove);
            return groove;
        }

        static void Add(List<DrumHit> hits, DrumVoice voice, float velocity, params int[] steps)
        {
            foreach (int step in steps) hits.Add(new DrumHit(step, voice, velocity));
        }

        // ---------------------------------------------------------------- the patterns (16 steps a 4/4 bar)

        static List<DrumHit> Cumbia()
        {
            var hits = new List<DrumHit>();
            for (int bar = 0; bar < 2; bar++)
            {
                int o = bar * 16;
                Add(hits, DrumVoice.Scrape, 0.85f, o);
                Add(hits, DrumVoice.Scrape, 0.72f, o + 4, o + 8, o + 12);
                Add(hits, DrumVoice.ScrapeShort, 0.55f, o + 2, o + 6, o + 10, o + 14);
                Add(hits, DrumVoice.ScrapeShort, 0.42f, o + 3, o + 7, o + 11, o + 15);
                Add(hits, DrumVoice.Kick, 0.95f, o);
                Add(hits, DrumVoice.Kick, 0.85f, o + 8);
                Add(hits, DrumVoice.Rim, 0.7f, o + 4, o + 12);
                Add(hits, DrumVoice.Conga, 0.5f, o + 6);
            }

            Add(hits, DrumVoice.Conga, 0.7f, 14);
            Add(hits, DrumVoice.Conga, 0.55f, 15);
            Add(hits, DrumVoice.Kick, 0.55f, 30);
            Add(hits, DrumVoice.Conga, 0.45f, 26);
            Add(hits, DrumVoice.Conga, 0.6f, 31);
            return hits;
        }

        static List<DrumHit> Pop()
        {
            var hits = new List<DrumHit>();
            for (int bar = 0; bar < 2; bar++)
            {
                int o = bar * 16;
                Add(hits, DrumVoice.Hat, 0.6f, o, o + 4, o + 8, o + 12);
                Add(hits, DrumVoice.Hat, 0.42f, o + 2, o + 6, o + 10, o + 14);
                Add(hits, DrumVoice.Snare, 0.85f, o + 4, o + 12);
                Add(hits, DrumVoice.Kick, 0.95f, o);
                Add(hits, DrumVoice.Kick, 0.85f, o + 8);
                Add(hits, DrumVoice.Kick, 0.65f, o + 10);
            }

            Add(hits, DrumVoice.Kick, 0.55f, 23);
            return hits;
        }

        // 12 steps a 3/4 bar.
        static List<DrumHit> Vals()
        {
            var hits = new List<DrumHit>();
            for (int bar = 0; bar < 2; bar++)
            {
                int o = bar * 12;
                Add(hits, DrumVoice.Kick, bar == 0 ? 0.9f : 0.8f, o);
                Add(hits, DrumVoice.Snare, 0.45f, o + 4, o + 8);
                Add(hits, DrumVoice.Hat, 0.55f, o + 4, o + 8);
                Add(hits, DrumVoice.Shaker, 0.32f, o + 2, o + 6, o + 10);
            }

            Add(hits, DrumVoice.Conga, 0.45f, 22);
            return hits;
        }

        // 6 eighth-note steps a 6/8 bar: the first bar in two (steps 0 and 3), the second in three (6, 8 and 10).
        static List<DrumHit> Son()
        {
            var hits = new List<DrumHit>();
            Add(hits, DrumVoice.Shaker, 0.6f, 0, 3, 6, 8, 10);
            Add(hits, DrumVoice.Shaker, 0.38f, 1, 2, 4, 5, 7, 9, 11);
            Add(hits, DrumVoice.Kick, 0.9f, 0, 6);
            Add(hits, DrumVoice.Kick, 0.7f, 3);
            Add(hits, DrumVoice.Kick, 0.6f, 8, 10);
            Add(hits, DrumVoice.Rim, 0.55f, 2, 11);
            Add(hits, DrumVoice.Rim, 0.6f, 5);
            Add(hits, DrumVoice.Rim, 0.5f, 9);
            Add(hits, DrumVoice.Conga, 0.45f, 4);
            return hits;
        }
    }
}
