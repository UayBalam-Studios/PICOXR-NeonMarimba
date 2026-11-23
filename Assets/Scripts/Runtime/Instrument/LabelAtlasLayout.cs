using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>What the bar labels show (GM-28).</summary>
    public enum NoteLabelMode
    {
        Off,
        Letters,
        Solfege,
    }

    /// <summary>
    /// The baked note-label atlas (GM-28): 1024 × 512 px, 8 × 4 cells of 128 px, row 0 at the top. Cells 0–11 hold
    /// the letter names C … B, cells 12–23 the solfège names Do … Ti, by pitch class, and cell 24 "Si", B's solfège name
    /// in Spanish and Chinese (UI-18). Shared by the editor's LabelAtlasBaker and <see cref="BarLabelMeshBuilder"/>.
    /// </summary>
    public static class LabelAtlasLayout
    {
        public const int Width = 1024;
        public const int Height = 512;
        public const int Columns = 8;
        public const int Rows = 4;
        public const int CellPixels = 128;
        public const int LabelCount = 25;

        /// <summary>The cell of "Si".</summary>
        public const int SiCell = 24;

        /// <summary>Cap height of the baked glyphs as a fraction of the cell height.</summary>
        public const float CapHeightFraction = 0.44f;

        /// <summary>The widest label may use this fraction of the cell width.</summary>
        public const float MaxWidthFraction = 0.94f;

        /// <param name="si">B's solfège name is "Si" (Spanish and Chinese).</param>
        public static int CellIndex(NoteLabelMode mode, int pitchClass, bool si = false)
        {
            int pc = NoteMath.PitchClass(pitchClass);
            if (mode != NoteLabelMode.Solfege) return pc;

            return si && pc == 11 ? SiCell : 12 + pc;
        }

        public static string Text(int cell) => cell == SiCell ? "Si" : cell < 12 ? NoteMath.LetterName(cell) : NoteMath.SolfegeName(cell - 12);

        /// <summary>The cell's UV rectangle (origin bottom-left).</summary>
        public static Rect CellUv(int cell)
        {
            int column = cell % Columns;
            int row = cell / Columns;
            return new Rect(column / (float)Columns, 1f - (row + 1) / (float)Rows, 1f / Columns, 1f / Rows);
        }

        /// <summary>The cell's pixel rectangle (origin bottom-left, as Texture2D pixels are addressed).</summary>
        public static RectInt CellPixelRect(int cell)
        {
            int column = cell % Columns;
            int row = cell / Columns;
            return new RectInt(column * CellPixels, Height - (row + 1) * CellPixels, CellPixels, CellPixels);
        }
    }
}
