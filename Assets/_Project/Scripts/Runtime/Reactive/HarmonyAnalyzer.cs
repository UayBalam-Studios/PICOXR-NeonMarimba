using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    public enum ChordQuality
    {
        Major,
        Minor,
    }

    /// <summary>
    /// Chord detection (GM-14): a decaying pitch-class histogram matched against major and minor triad templates every
    /// HarmonyEvalInterval. Ties prefer Major, then the lower root. Allocates nothing after construction.
    /// </summary>
    public sealed class HarmonyAnalyzer
    {
        static readonly float Sqrt3 = Mathf.Sqrt(3f);

        readonly ReactiveConfig _config;
        readonly float[] _histogram = new float[12];
        float _sinceEvaluation;

        public HarmonyAnalyzer(ReactiveConfig config)
        {
            _config = config;
        }

        public int Root { get; private set; }
        public ChordQuality Quality { get; private set; }

        /// <summary>0..1; 0 while the histogram holds less than HarmonyMinEnergy.</summary>
        public float Confidence { get; private set; }

        public float this[int pitchClass] => _histogram[pitchClass];

        public void AddNote(int pitchClass, float velocity01)
        {
            _histogram[((pitchClass % 12) + 12) % 12] += velocity01;
        }

        /// <summary>Decays the histogram and evaluates once per elapsed HarmonyEvalInterval.</summary>
        public void Tick(float dt)
        {
            float decay = Mathf.Exp(-dt / _config.HarmonyTau);
            for (int i = 0; i < 12; i++) _histogram[i] *= decay;

            _sinceEvaluation += dt;
            if (_sinceEvaluation < _config.HarmonyEvalInterval) return;

            _sinceEvaluation %= Mathf.Max(0.0001f, _config.HarmonyEvalInterval);
            Evaluate();
        }

        /// <summary>score = Σᵢ h[i] · T_q[(i − r) mod 12] / (‖h‖ · √3) over every root and quality.</summary>
        public void Evaluate()
        {
            float sum = 0f;
            float squares = 0f;
            for (int i = 0; i < 12; i++)
            {
                sum += _histogram[i];
                squares += _histogram[i] * _histogram[i];
            }

            if (sum < _config.HarmonyMinEnergy || squares <= 0f)
            {
                Confidence = 0f;
                return;
            }

            float norm = Mathf.Sqrt(squares) * Sqrt3;
            float best = -1f;
            int bestRoot = 0;
            var bestQuality = ChordQuality.Major;

            // Major before minor and roots in ascending order, with a strict comparison: ties keep the earlier one.
            for (int q = 0; q < 2; q++)
            {
                int third = q == 0 ? 4 : 3;
                for (int root = 0; root < 12; root++)
                {
                    float score = (_histogram[root] + _histogram[(root + third) % 12] + _histogram[(root + 7) % 12]) / norm;
                    if (score > best + 1e-6f)
                    {
                        best = score;
                        bestRoot = root;
                        bestQuality = (ChordQuality)q;
                    }
                }
            }

            Root = bestRoot;
            Quality = bestQuality;
            Confidence = Mathf.Clamp01(best);
        }

        public void Clear()
        {
            System.Array.Clear(_histogram, 0, 12);
            Confidence = 0f;
            _sinceEvaluation = 0f;
        }
    }
}
