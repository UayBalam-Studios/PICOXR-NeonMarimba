using System.Collections.Generic;
using UayBalam.NeonMarimba.Looper;

namespace UayBalam.NeonMarimba.Tests.Fakes
{
    /// <summary>A DSP clock the test sets.</summary>
    public sealed class FakeDspClock : IDspClock
    {
        public double Now { get; set; }
    }

    /// <summary>Records the looper's scheduled notes, cancellations, visuals and clicks.</summary>
    public sealed class RecordingLoopSink : ILoopSink, IClickSink
    {
        public readonly List<(int Midi, double Time)> Scheduled = new List<(int, double)>();
        public readonly List<(int Handle, double Time)> Cancelled = new List<(int, double)>();
        public readonly List<int> Due = new List<int>();
        public readonly List<(double Time, bool Accent)> Clicks = new List<(double, bool)>();
        public int ClickCancels;

        public int ScheduleNote(int midi, float velocity01, double dspTime)
        {
            Scheduled.Add((midi, dspTime));
            return Scheduled.Count - 1;
        }

        public void CancelNote(int handle, double dspTime) => Cancelled.Add((handle, dspTime));

        public void NoteDue(int midi, float velocity01) => Due.Add(midi);

        public void ScheduleClick(double dspTime, bool accent) => Clicks.Add((dspTime, accent));

        public void CancelClicks() => ClickCancels++;
    }

    /// <summary>A sink that only counts, for allocation tests.</summary>
    public sealed class CountingLoopSink : ILoopSink, IClickSink
    {
        public int Scheduled, Due, Clicks;

        public int ScheduleNote(int midi, float velocity01, double dspTime) => Scheduled++;

        public void CancelNote(int handle, double dspTime)
        {
        }

        public void NoteDue(int midi, float velocity01) => Due++;

        public void ScheduleClick(double dspTime, bool accent) => Clicks++;

        public void CancelClicks()
        {
        }
    }
}
