namespace UayBalam.NeonMarimba.XR
{
    /// <summary>Picks the display refresh rate to request (XR-12, PRD v1.1).</summary>
    public static class RefreshRateChooser
    {
        /// <summary>
        /// The requested rate if supported; otherwise the supported rate closest to it that is ≥ <paramref name="minimum"/>.
        /// Returns 0 when nothing qualifies (keep the system default).
        /// </summary>
        public static float Choose(float[] supported, float requested, float minimum)
        {
            if (supported == null) return 0f;

            float best = 0f;
            float bestDistance = float.MaxValue;
            foreach (float rate in supported)
            {
                if (rate < minimum - 0.5f) continue;
                if (System.Math.Abs(rate - requested) < 0.5f) return rate;

                float distance = System.Math.Abs(rate - requested);
                if (distance < bestDistance)
                {
                    best = rate;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
