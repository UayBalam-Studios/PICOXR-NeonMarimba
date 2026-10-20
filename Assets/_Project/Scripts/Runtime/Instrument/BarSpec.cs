using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    public enum BarRow
    {
        Natural,
        Accidental,
    }

    /// <summary>
    /// One bar in instrument space (GM-02): origin at the center of the naturals' front edge line, at the naturals'
    /// top surface; +X to the player's right (higher notes), +Y up, +Z away from the player.
    /// </summary>
    public readonly struct BarSpec
    {
        /// <summary>0-based, low to high.</summary>
        public readonly int Index;
        public readonly int Midi;
        public readonly BarRow Row;

        /// <summary>Center of the bar's top face.</summary>
        public readonly Vector3 CenterLocal;
        public readonly float Width;
        public readonly float Length;
        public readonly float TopY;
        public readonly float FrontZ;
        public readonly float BackZ;

        public BarSpec(int index, int midi, BarRow row, float x, float width, float topY, float frontZ, float backZ)
        {
            Index = index;
            Midi = midi;
            Row = row;
            Width = width;
            TopY = topY;
            FrontZ = frontZ;
            BackZ = backZ;
            Length = backZ - frontZ;
            CenterLocal = new Vector3(x, topY, (frontZ + backZ) * 0.5f);
        }

        public float X => CenterLocal.x;

        /// <summary>True when (x, z) is inside the bar's top footprint widened by <paramref name="margin"/>.</summary>
        public bool ContainsXZ(float x, float z, float margin) =>
            Mathf.Abs(x - CenterLocal.x) <= Width * 0.5f + margin && z >= FrontZ - margin && z <= BackZ + margin;
    }
}
