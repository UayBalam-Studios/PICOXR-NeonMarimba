using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// The demo song's settings (GM-31): the song, when the attract mode starts it, and how it's scheduled.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Demo Config", fileName = "DemoConfig")]
    public sealed class DemoConfig : ScriptableObject
    {
        public DemoSong Song;
        [Tooltip("Attract mode: the demo starts by itself after this long in Play without the player striking a bar (s).")]
        public float AttractIdleSeconds = 30f;
        [Tooltip("From the start (the menu item or the attract mode) to the first note (s).")]
        public float LeadInSeconds = 1f;
        [Tooltip("Notes are scheduled on the DSP clock this far ahead of when they sound (s), as the looper's are.")]
        public double LookaheadSeconds = 0.12;
    }
}
