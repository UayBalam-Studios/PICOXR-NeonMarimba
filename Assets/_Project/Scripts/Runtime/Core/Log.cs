using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>
    /// Logging wrapper (TECH-12). Info is compiled only into the Editor and development builds;
    /// warnings and errors always compile.
    /// </summary>
    public static class Log
    {
        const string Prefix = "[NeonMarimba] ";

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Info(string message) => Debug.Log(Prefix + message);

        public static void Warning(string message) => Debug.LogWarning(Prefix + message);

        public static void Error(string message) => Debug.LogError(Prefix + message);
    }
}
