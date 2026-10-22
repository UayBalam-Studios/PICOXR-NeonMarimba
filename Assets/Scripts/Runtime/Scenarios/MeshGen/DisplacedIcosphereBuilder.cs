using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// An icosphere around <c>center</c> whose surface is pushed in and out by seeded 3D value noise (the Crystal
    /// Cavern dome, GM-22): radius + amplitude × noise(position × frequency). Vertices below <c>flattenBelowY</c> are
    /// flattened to <c>flattenTo</c>. Inverted spheres face inward.
    /// </summary>
    public static class DisplacedIcosphereBuilder
    {
        public static void Build(MeshData into, int subdivisions, float radius, Vector3 center, float amplitude, float frequency,
            int seed, bool inverted, float flattenBelowY, float flattenTo)
        {
            var unit = new MeshData(4096);
            IcosphereBuilder.Build(unit, subdivisions, 1f, inverted);

            int start = into.VertexCount;
            for (int i = 0; i < unit.VertexCount; i++)
            {
                Vector3 direction = unit.Vertices[i];
                float displaced = radius + amplitude * ValueNoise.Sample(direction * radius * frequency, seed);
                Vector3 position = center + direction * displaced;
                if (position.y < flattenBelowY) position.y = flattenTo;
                into.AddVertex(position, unit.Normals[i], unit.Uv0[i]);
            }

            foreach (int index in unit.Triangles) into.Triangles.Add(start + index);
        }
    }
}
