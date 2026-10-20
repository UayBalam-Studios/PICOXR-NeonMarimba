using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>Seeded 3D value noise in −1..1 with smooth trilinear interpolation (mesh displacement at setup time).</summary>
    public static class ValueNoise
    {
        public static float Sample(Vector3 p, int seed)
        {
            int x0 = Mathf.FloorToInt(p.x);
            int y0 = Mathf.FloorToInt(p.y);
            int z0 = Mathf.FloorToInt(p.z);
            float tx = Smooth(p.x - x0);
            float ty = Smooth(p.y - y0);
            float tz = Smooth(p.z - z0);

            float c000 = Lattice(x0, y0, z0, seed);
            float c100 = Lattice(x0 + 1, y0, z0, seed);
            float c010 = Lattice(x0, y0 + 1, z0, seed);
            float c110 = Lattice(x0 + 1, y0 + 1, z0, seed);
            float c001 = Lattice(x0, y0, z0 + 1, seed);
            float c101 = Lattice(x0 + 1, y0, z0 + 1, seed);
            float c011 = Lattice(x0, y0 + 1, z0 + 1, seed);
            float c111 = Lattice(x0 + 1, y0 + 1, z0 + 1, seed);

            float x00 = Mathf.Lerp(c000, c100, tx);
            float x10 = Mathf.Lerp(c010, c110, tx);
            float x01 = Mathf.Lerp(c001, c101, tx);
            float x11 = Mathf.Lerp(c011, c111, tx);
            return Mathf.Lerp(Mathf.Lerp(x00, x10, ty), Mathf.Lerp(x01, x11, ty), tz);
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

        static float Lattice(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + seed * 144665);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
            }
        }
    }
}
