using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// The world's light pools as NM_Lit's _NM_POOLS globals (GM-30, 5.5): each pool's position and range, and its linear
    /// colour × gain with its safe channel; unused slots off (channel −1). The shader reads the channels itself, so the
    /// globals change only when a world loads or unloads.
    /// </summary>
    public static class LightPools
    {
        public const int Capacity = 4;

        /// <summary>Fills <paramref name="positions"/> and <paramref name="colors"/> (each <see cref="Capacity"/> long) from the pools.</summary>
        public static void Fill(LightPool[] pools, Vector4[] positions, Vector4[] colors) => Fill(pools, Vector3.zero, positions, colors);

        /// <summary>As <see cref="Fill(LightPool[], Vector4[], Vector4[])"/>, the pools (in their world's frame) placed from the
        /// world's root at <paramref name="origin"/>.</summary>
        public static void Fill(LightPool[] pools, Vector3 origin, Vector4[] positions, Vector4[] colors)
        {
            int count = pools != null ? Mathf.Min(pools.Length, Capacity) : 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (i >= count)
                {
                    positions[i] = Vector4.zero;
                    colors[i] = new Vector4(0f, 0f, 0f, -1f);
                    continue;
                }

                LightPool pool = pools[i];
                Color linear = pool.Color.linear * pool.Gain;
                positions[i] = new Vector4(pool.Position.x + origin.x, pool.Position.y + origin.y, pool.Position.z + origin.z, pool.Range);
                colors[i] = new Vector4(linear.r, linear.g, linear.b, pool.SafeChannel);
            }
        }

        /// <summary>Every slot off.</summary>
        public static void Clear(Vector4[] positions, Vector4[] colors) => Fill(null, positions, colors);
    }
}
