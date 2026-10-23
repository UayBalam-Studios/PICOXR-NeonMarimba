using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>One bar of the Options preview: its note and its rect (canvas units from the area's top-left, y down).</summary>
    public readonly struct PreviewBar
    {
        public readonly int Midi;
        public readonly bool Accidental;
        public readonly Rect Rect;

        public PreviewBar(int midi, bool accidental, Rect rect)
        {
            Midi = midi;
            Accidental = accidental;
            Rect = rect;
        }
    }

    /// <summary>
    /// The Options › Practice preview of the whole marimba (UI-06), plain C#, drawn like the real instrument from the
    /// player's side: every bar of the chosen size, low on the left; naturals along the bottom, accidentals along the top
    /// between them; bars shorten toward the high end like real graduated bars. The same formula draws the mockup.
    /// </summary>
    public static class MarimbaPreviewLayout
    {
        /// <summary>Bars of the largest size (Concert), for preallocating views.</summary>
        public const int MaxBars = 61;

        /// <summary>Gap between neighbouring naturals (canvas units).</summary>
        public const float Gap = 3f;

        /// <summary>Naturals at least this wide carry their names (Compact and Standard; Concert shows colours only).</summary>
        public const float MinLabelWidth = 22f;

        /// <summary>Accidental width as a fraction of a natural's.</summary>
        public const float AccidentalWidth = 0.72f;

        // Bar heights as fractions of the area's height, at the low and high ends; the rows never overlap (0.6 + 0.36 < 1).
        const float NaturalLow = 0.6f;
        const float NaturalHigh = 0.42f;
        const float AccidentalLow = 0.36f;
        const float AccidentalHigh = 0.24f;

        /// <summary>Fills <paramref name="into"/> with the bars of <paramref name="range"/>, low to high; returns how many.</summary>
        public static int Build(RangePreset range, Vector2 area, PreviewBar[] into)
        {
            int low = range.LowMidi();
            int high = range.HighMidi();
            int naturals = 0;
            for (int midi = low; midi <= high; midi++)
            {
                if (!NoteMath.IsAccidental(midi)) naturals++;
            }

            float pitch = area.x / naturals;
            float width = pitch - Gap;
            float accidentalWidth = width * AccidentalWidth;
            int count = 0;
            int natural = -1;
            for (int midi = low; midi <= high; midi++)
            {
                if (!NoteMath.IsAccidental(midi))
                {
                    natural++;
                    float k = naturals > 1 ? natural / (naturals - 1f) : 0f;
                    float height = area.y * Mathf.Lerp(NaturalLow, NaturalHigh, k);
                    into[count++] = new PreviewBar(midi, false, new Rect(natural * pitch, area.y - height, width, height));
                }
                else
                {
                    // Between the natural below it and the next one.
                    float k = naturals > 1 ? natural / (naturals - 1f) : 0f;
                    float height = area.y * Mathf.Lerp(AccidentalLow, AccidentalHigh, k);
                    float x = (natural + 1) * pitch - Gap * 0.5f - accidentalWidth * 0.5f;
                    into[count++] = new PreviewBar(midi, true, new Rect(x, 0f, accidentalWidth, height));
                }
            }

            return count;
        }

        /// <summary>Puts a bar's rect (top-left anchored in the preview area) at <paramref name="rect"/>.</summary>
        public static void Place(RectTransform bar, Rect rect)
        {
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0f, 1f);
            bar.anchoredPosition = new Vector2(rect.x, -rect.y);
            bar.sizeDelta = rect.size;
        }
    }
}
