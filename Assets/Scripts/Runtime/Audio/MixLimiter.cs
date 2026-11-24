namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// The mix's peak limiter (AUD-08), plain C#: a zero-latency brickwall on interleaved samples, linked across
    /// channels. Its envelope follows each frame's loudest channel instantly and falls back with a one-pole release of
    /// ReleaseSeconds; while the envelope is above the ceiling every channel is scaled by ceiling / envelope, so no
    /// sample leaves above the ceiling, and below it the samples pass untouched. Many notes ringing together then turn
    /// down a little instead of clipping the output. Runs on the audio thread: no Unity API, no allocations.
    /// </summary>
    public sealed class MixLimiter
    {
        // Below this the envelope is silence (keeps the release out of denormals).
        const float Floor = 1e-9f;

        float _ceiling = 1f;
        float _release;
        float _envelope;

        public MixLimiter(float ceilingDb, float releaseSeconds, int sampleRate) => Configure(ceilingDb, releaseSeconds, sampleRate);

        /// <summary>The ceiling as a linear amplitude.</summary>
        public float Ceiling => _ceiling;

        /// <summary>The gain on the last frame processed: 1 when the limiter isn't turning the mix down.</summary>
        public float Gain => _envelope > _ceiling ? _ceiling / _envelope : 1f;

        public void Configure(float ceilingDb, float releaseSeconds, int sampleRate)
        {
            _ceiling = AudioGain.DbToLinear(ceilingDb);
            _release = releaseSeconds > 0f && sampleRate > 0 ? (float)System.Math.Exp(-1.0 / (releaseSeconds * sampleRate)) : 0f;
        }

        /// <summary>Forgets the envelope (the next sample starts from silence).</summary>
        public void Reset() => _envelope = 0f;

        /// <summary>Limits <paramref name="data"/> in place: interleaved frames of <paramref name="channels"/> samples.</summary>
        public void Process(float[] data, int channels)
        {
            if (data == null || channels <= 0) return;

            float envelope = _envelope;
            float ceiling = _ceiling;
            float release = _release;
            int length = data.Length - data.Length % channels;
            for (int frame = 0; frame < length; frame += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++)
                {
                    float sample = data[frame + c];
                    float magnitude = sample < 0f ? -sample : sample;
                    if (magnitude > peak) peak = magnitude;
                }

                float decayed = envelope * release;
                envelope = peak > decayed ? peak : decayed;
                if (envelope < Floor) envelope = 0f;
                if (envelope <= ceiling) continue;

                float gain = ceiling / envelope;
                for (int c = 0; c < channels; c++) data[frame + c] *= gain;
            }

            _envelope = envelope;
        }
    }
}
