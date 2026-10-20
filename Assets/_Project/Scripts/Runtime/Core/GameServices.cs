namespace UayBalam.NeonMarimba.Core
{
    /// <summary>Holds the single global <see cref="ServiceRegistry"/> (TECH-04). GameBootstrap fills it.</summary>
    public static class GameServices
    {
        public static ServiceRegistry Registry { get; private set; } = new ServiceRegistry();

        /// <summary>Starts a fresh registry (GameBootstrap on boot; tests).</summary>
        public static ServiceRegistry Reset()
        {
            Registry = new ServiceRegistry();
            return Registry;
        }
    }
}
