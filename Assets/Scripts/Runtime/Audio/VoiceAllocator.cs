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

        /// <summary>Fading out (dead stroke or StopAll), then freed.</summary>
        Fading,

        /// <summary>
        /// Reserved for a note that starts at its StartTime (a loop note scheduled on the DSP clock, GM-26): it counts
        /// toward its note's limit from now, and a dead stroke or StopAll doesn't fade it.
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
    /// Voice allocation and stealing (GM-09) over a fixed pool: at most MaxVoicesPerNote per note (the oldest of that
    /// note is stolen first); otherwise a free voice; otherwise the voice with the lowest estimated level,
    /// gain × exp(−6.908 × elapsed / T60Fundamental(midi)). A scheduled voice counts from the moment it's reserved and
    /// isn't stolen first (it starts later than its note's sounding voices, at full level). Allocates nothing after
    /// construction.
    /// </summary>
    public sealed class VoiceAllocator
    {
        // ln(1000): a T60 decay is −60 dB, a factor of 1000.
        const float Ln1000 = 6.908f;

        readonly VoiceRecord[] _voices;
        readonly int _maxPerNote;

        public VoiceAllocator(int voiceCount, int maxVoicesPerNote)
        {
            _voices = new VoiceRecord[voiceCount];
            _maxPerNote = Mathf.Max(1, maxVoicesPerNote);
        }

        public int VoiceCount => _voices.Length;

        public VoiceRecord this[int voice] => _voices[voice];

        /// <summary>Picks the voice for a new note and records it as Playing. Returns the voice index.</summary>
        public int Allocate(int midi, float gain, float time)
        {
            int voice = PickVoice(midi, time);
            _voices[voice] = new VoiceRecord { Midi = midi, StartTime = time, Gain = gain, State = VoiceState.Playing };
            return voice;
        }

        /// <summary>
        /// Reserves a voice for a note that starts at <paramref name="startTime"/> (in the same clock as Allocate's time) and
        /// records it as Scheduled until <see cref="MarkStarted"/>. Returns the voice index.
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

        int PickVoice(int midi, float time)
        {
            // 1. Too many voices of this note: steal its oldest.
            int sameNote = 0;
            int oldestOfNote = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].State == VoiceState.Free || _voices[i].Midi != midi) continue;

                sameNote++;
                if (oldestOfNote < 0 || _voices[i].StartTime < _voices[oldestOfNote].StartTime) oldestOfNote = i;
            }

            if (sameNote >= _maxPerNote) return oldestOfNote;

            // 2. A free voice.
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].State == VoiceState.Free) return i;
            }

            // 3. The quietest voice.
            int quietest = 0;
            float lowest = float.MaxValue;
            for (int i = 0; i < _voices.Length; i++)
            {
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
