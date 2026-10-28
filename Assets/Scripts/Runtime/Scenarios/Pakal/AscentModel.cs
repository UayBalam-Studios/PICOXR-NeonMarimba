using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Pakal
{
    /// <summary>
    /// The Ascension Surge's column of light (GM-30) in plain C#: it climbs the stairway from its foot to the landing over
    /// <c>seconds</c>, easing in and out, and stays at the top while the Surge fades.
    /// </summary>
    public static class AscentModel
    {
        public static float Progress(float elapsed, float seconds) => Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, seconds));

        public static Vector3 Position(Vector3 foot, Vector3 top, float elapsed, float seconds) =>
            Vector3.Lerp(foot, top, Progress(elapsed, seconds));
    }
}
