using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>Sample layers, in bank order.</summary>
    public enum SampleLayer
    {
        Soft = 0,
        Medium = 1,
        Hard = 2,
    }

    public enum VoiceState
    {
        Free,
        Playing,

        /// <summary>Fading out (a dead stroke, StopAll, or taken back for a new note), then freed.</summary>
        Fading,

        /// <summary>
        /// Reserved for a note that starts at its StartTime (a loop note scheduled on the DSP clock, GM-26): it counts
        /// toward its note's limit and the polyphony from now, and nothing fades it (a dead stroke, StopAll or a new note).
        /// </summary>
        Scheduled,
    }

    public struct VoiceRecord
    {
        public int Midi;
        public float StartTime;
        public float Gain;
        public VoiceState State;
    }

    /// <summary>
    /// Voice allocation (GM-09, GM-09c) over a fixed pool of more voices than may sound at once, so a new note never cuts
    /// one that's still ringing: it always starts on a free voice, and a voice it takes back fades out on its own.
    /// A voice sounds while it's Playing or Scheduled. For a new note:
    /// 1. its note already sounds MaxVoicesPerNote times: the oldest of them that has started fades (the bar struck again);
    /// 2. Polyphony voices sound: the one that has started with the lowest estimated level,
    ///    gain × exp(−6.908 × elapsed / T60Fundamental(midi)), fades;
    /// 3. the note takes a free voice;
    /// 4. only with every spare still fading: the quietest fading voice is cut for it;
    /// 5. only with more scheduled notes than voices: the quietest voice of all is cut for it.
    /// The caller ramps the voices this marks Fading (VoicePool). Allocates nothing after construction.
    /// </summary>
    public sealed class VoiceAllocator
    {
        // ln(1000): a T60 decay is −60 dB, a factor of 1000.
        const float Ln1000 = 6.908f;

        readonly VoiceRecord[] _voices;
        readonly int _maxPerNote;
        readonly int _polyphony;

        /// <param name="voiceCount">Voices in the pool.</param>
        /// <param name="maxVoicesPerNote">Voices one note may sound at once.</param>
        /// <param name="polyphony">Voices that may sound at once (at most <paramref name="voiceCount"/>); the rest are spares
        /// for the voices taken back while they fade.</param>
        public VoiceAllocator(int voiceCount, int maxVoicesPerNote, int polyphony)
        {
            _voices = new VoiceRecord[Mathf.Max(1, voiceCount)];
            _maxPerNote = Mathf.Max(1, maxVoicesPerNote);
            _polyphony = Mathf.Clamp(polyphony, 1, _voices.Length);
        }

        public int VoiceCount => _voices.Length;

        public int Polyphony => _polyphony;

        public VoiceRecord this[int voice] => _voices[voice];

        /// <summary>Voices sounding now (Playing or Scheduled).</summary>
        public int SoundingCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _voices.Length; i++)
                {
                    if (IsSounding(_voices[i].State)) count++;
                }

                return count;
            }
        }

        /// <summary>
        /// Picks the voice for a new note and records it as Playing. Returns the voice index. A voice taken back for it is
        /// left Fading for the caller to ramp out.
        /// </summary>
        public int Allocate(int midi, float gain, float time)
        {
            int voice = PickVoice(midi, time);
            _voices[voice] = new VoiceRecord { Midi = midi, StartTime = time, Gain = gain, State = VoiceState.Playing };
            return voice;
        }

        /// <summary>
        /// Reserves a voice for a note that starts at <paramref name="startTime"/> (in the same clock as Allocate's time) and
        /// records it as Scheduled until <see cref="MarkStarted"/>. Returns the voice index. A voice taken back for it is
        /// left Fading; the caller starts its ramp when the note starts.
        /// </summary>
        public int AllocateScheduled(int midi, float gain, float startTime)
        {
            int voice = PickVoice(midi, startTime);
            _voices[voice] = new VoiceRecord { Midi = midi, StartTime = startTime, Gain = gain, State = VoiceState.Scheduled };
            return voice;
        }

        /// <summary>A scheduled voice has started: it's Playing from now on.</summary>
        public void MarkStarted(int voice)
        {
            if (_voices[voice].State == VoiceState.Scheduled) _voices[voice].State = VoiceState.Playing;
        }

        /// <summary>Marks every sounding voice of <paramref name="midi"/> as fading. Returns how many changed.</summary>
        public int BeginFade(int midi)
        {
            int count = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].State != VoiceState.Playing || _voices[i].Midi != midi) continue;

                _voices[i].State = VoiceState.Fading;
                count++;
            }

            return count;
        }

        /// <summary>Marks every sounding voice as fading.</summary>
        public void BeginFadeAll()
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].State == VoiceState.Playing) _voices[i].State = VoiceState.Fading;
            }
        }

        public void Release(int voice) => _voices[voice].State = VoiceState.Free;

        /// <summary>The estimated level of a voice now: gain × exp(−6.908 × elapsed / T60Fundamental(midi)).</summary>
        public float EstimatedLevel(int voice, float time)
        {
            VoiceRecord record = _voices[voice];
            if (record.State == VoiceState.Free) return 0f;

            float elapsed = Mathf.Max(0f, time - record.StartTime);
            return record.Gain * Mathf.Exp(-Ln1000 * elapsed / NoteMath.T60Fundamental(record.Midi));
        }

        /// <summary>GM-09 layer choice: x = velocity + hardness bias; Soft below Medium's threshold, Hard at or above Hard's.</summary>
        public static SampleLayer SelectLayer(float velocity01, MalletHardness hardness, StrikeConfig config)
        {
            float x = velocity01 + config.HardnessBias(hardness);
            if (x < config.LayerThresholdMedium) return SampleLayer.Soft;
            return x < config.LayerThresholdHard ? SampleLayer.Medium : SampleLayer.Hard;
        }

        static bool IsSounding(VoiceState state) => state == VoiceState.Playing || state == VoiceState.Scheduled;

        int PickVoice(int midi, float time)
        {
            // 1. Its bar struck again past the note's limit: the oldest of it that has started fades out.
            int sameNote = 0;
            int oldestOfNote = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!IsSounding(_voices[i].State) || _voices[i].Midi != midi) continue;

                sameNote++;
                if (_voices[i].State == VoiceState.Playing &&
                    (oldestOfNote < 0 || _voices[i].StartTime < _voices[oldestOfNote].StartTime)) oldestOfNote = i;
            }

            if (sameNote >= _maxPerNote && oldestOfNote >= 0) _voices[oldestOfNote].State = VoiceState.Fading;

            // 2. Polyphony voices sounding: the quietest that has started fades out.
            if (SoundingCount >= _polyphony)
            {
                int quietest = Quietest(VoiceState.Playing, time);
                if (quietest >= 0) _voices[quietest].State = VoiceState.Fading;
            }

            // 3. A free voice.
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].State == VoiceState.Free) return i;
            }

            // 4. Every spare still fading: cut the quietest fading voice.
            int fading = Quietest(VoiceState.Fading, time);
            if (fading >= 0) return fading;

            // 5. More scheduled notes than voices: cut the quietest voice of all.
            int any = 0;
            float lowest = float.MaxValue;
            for (int i = 0; i < _voices.Length; i++)
            {
                float level = EstimatedLevel(i, time);
                if (level < lowest)
                {
                    lowest = level;
                    any = i;
                }
            }

            return any;
        }

        /// <summary>The voice in <paramref name="state"/> with the lowest estimated level, or −1 if none is.</summary>
        int Quietest(VoiceState state, float time)
        {
            int quietest = -1;
            float lowest = float.MaxValue;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].State != state) continue;

                float level = EstimatedLevel(i, time);
                if (level < lowest)
                {
                    lowest = level;
                    quietest = i;
                }
            }

            return quietest;
        }
    }
}
