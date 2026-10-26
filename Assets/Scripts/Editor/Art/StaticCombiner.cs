using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Merges repeated static props into one mesh per batch (PRD PERF-03, Phase 10): the SRP Batcher takes precedence
    /// over GPU instancing and the player never leaves the deck, so the Editor merges placed copies into a few
    /// lightmapped meshes instead. Each copy's vertices go to the batch's space; its lightmap UVs (UV1, Blender's 0..1
    /// pack per asset) into its own cell of a <see cref="LightmapGrid"/>, so the merged UV1 never overlaps; its channel
    /// into TEXCOORD3.x (NM_Lit _NM_VCHANNEL, NM_Impostor). Vertex colours (emission-slot weights, wind) carry over.
    /// Audio motion (NM_Lit _NM_REACT) goes to UV2 = (weight, phase): see <see cref="Motion"/>. Mirrored copies keep their
    /// winding and tangent handedness.
    /// </summary>
    public static class StaticCombiner
    {
        /// <summary>Where a copy's audio-motion weights (UV2.x) come from.</summary>
        public enum Motion
        {
            /// <summary>None: the copy stays still.</summary>
            None,
            /// <summary>The source mesh's own UV2 (Blender's "Motion" layer: speaker cones, canopy panels).</summary>
            Source,
            /// <summary>Its height in the source mesh, squared: the tips move, the base stays (plants, stalks).</summary>
            Height,
            /// <summary>The whole copy (a lantern's pod).</summary>
            Whole,
        }

        public readonly struct Instance
        {
            public readonly Mesh Mesh;
            public readonly Matrix4x4 Transform;
            public readonly int Channel;
            public readonly int Note;
            public readonly Motion MotionWeights;
            public readonly float Phase;

            /// <summary>
            /// A placed copy; <paramref name="note"/> (a MIDI note, TEXCOORD3.y) lights it by that note's bar;
            /// <paramref name="motion"/> and <paramref name="phase"/> (0..1, added to UV2.y) set its audio motion.
            /// </summary>
            public Instance(Mesh mesh, Matrix4x4 transform, int channel = -1, int note = 0, Motion motion = Motion.None, float phase = 0f)
            {
                Mesh = mesh;
                Transform = transform;
                Channel = channel;
                Note = note;
                MotionWeights = motion;
                Phase = phase;
            }
        }

        /// <summary>
        /// A copy's UV2 for a vertex at <paramref name="position"/> of a source mesh spanning <paramref name="bounds"/>;
        /// <paramref name="source"/> is the source mesh's own UV2 there.
        /// </summary>
        public static Vector2 MotionUv(Instance instance, Vector3 position, Bounds bounds, Vector2 source)
        {
            switch (instance.MotionWeights)
            {
                case Motion.Source:
                    return new Vector2(source.x, Mathf.Repeat(source.y + instance.Phase, 1f));
                case Motion.Height:
                    float h = bounds.size.y > 1e-4f ? Mathf.Clamp01((position.y - bounds.min.y) / bounds.size.y) : 0f;
                    return new Vector2(h * h, instance.Phase);
                case Motion.Whole:
                    return new Vector2(1f, instance.Phase);
                default:
                    return Vector2.zero;
            }
        }

        /// <summary>One merged mesh: the instances in their order, in the space of a renderer placed at <paramref name="pivot"/>.</summary>
        public static Mesh Combine(string name, IReadOnlyList<Instance> instances, Vector3 pivot)
        {
            int side = LightmapGrid.Side(instances.Count);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var uv3 = new List<Vector2>();
            var colors = new List<Color>();
            var sourceUv2 = new List<Vector2>();
            bool anyMotion = false;
            var triangles = new List<int>();
            var sourceUv0 = new List<Vector2>();
            var sourceUv1 = new List<Vector2>();
            var sourceColors = new List<Color>();

            for (int index = 0; index < instances.Count; index++)
            {
                Instance instance = instances[index];
                Mesh mesh = instance.Mesh;
                Matrix4x4 transform = Matrix4x4.Translate(-pivot) * instance.Transform;
                Matrix4x4 normalMatrix = transform.inverse.transpose;
                bool mirrored = transform.determinant < 0f;
                int offset = vertices.Count;

                Vector3[] positions = mesh.vertices;
                Vector3[] sourceNormals = mesh.normals;
                Vector4[] sourceTangents = mesh.tangents;
                mesh.GetUVs(0, sourceUv0);
                mesh.GetUVs(1, sourceUv1);
                mesh.GetColors(sourceColors);
                mesh.GetUVs(2, sourceUv2);
                anyMotion |= instance.MotionWeights != Motion.None;
                Bounds bounds = mesh.bounds;
                for (int v = 0; v < positions.Length; v++)
                {
                    vertices.Add(transform.MultiplyPoint3x4(positions[v]));
                    normals.Add(v < sourceNormals.Length ? normalMatrix.MultiplyVector(sourceNormals[v]).normalized : Vector3.up);
                    Vector4 t = v < sourceTangents.Length ? sourceTangents[v] : new Vector4(1f, 0f, 0f, 1f);
                    Vector3 tangent = transform.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                    tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, mirrored ? -t.w : t.w));
                    uv0.Add(v < sourceUv0.Count ? sourceUv0[v] : Vector2.zero);
                    uv1.Add(LightmapGrid.Place(index, side, v < sourceUv1.Count ? sourceUv1[v] : Vector2.zero));
                    uv2.Add(MotionUv(instance, positions[v], bounds, v < sourceUv2.Count ? sourceUv2[v] : Vector2.zero));
                    uv3.Add(new Vector2(instance.Channel, instance.Note));
                    colors.Add(v < sourceColors.Count ? sourceColors[v] : Color.white);
                }

                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int[] indices = mesh.GetTriangles(s);
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        triangles.Add(offset + indices[i]);
                        triangles.Add(offset + indices[mirrored ? i + 2 : i + 1]);
                        triangles.Add(offset + indices[mirrored ? i + 1 : i + 2]);
                    }
                }
            }

            var combined = new Mesh { name = name };
            combined.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            combined.SetVertices(vertices);
            combined.SetNormals(normals);
            combined.SetTangents(tangents);
            combined.SetUVs(0, uv0);
            combined.SetUVs(1, uv1);
            if (anyMotion) combined.SetUVs(2, uv2);
            combined.SetUVs(3, uv3);
            combined.SetColors(colors);
            combined.SetTriangles(triangles, 0);
            combined.RecalculateBounds();
            return combined;
        }
    }

    /// <summary>
    /// Lightmap cells for merged meshes: copy i of n gets its own square of a ⌈√n⌉ × ⌈√n⌉ grid, inset by a padding so
    /// neighbouring copies don't bleed into each other in the bake.
    /// </summary>
    public static class LightmapGrid
    {
        /// <summary>The inset on each side, as a fraction of a cell.</summary>
        public const float Padding = 0.03f;

        public static int Side(int count) => Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count)));

        /// <summary>A copy's lightmap UV: its own 0..1 UV squeezed into cell <paramref name="index"/>.</summary>
        public static Vector2 Place(int index, int side, Vector2 uv)
        {
            Rect cell = Cell(index, side);
            return new Vector2(cell.xMin + uv.x * cell.width, cell.yMin + uv.y * cell.height);
        }

        /// <summary>Cell <paramref name="index"/>'s inner rect (padding removed), row by row from the bottom left.</summary>
        public static Rect Cell(int index, int side)
        {
            float size = 1f / side;
            float inset = size * Padding;
            return new Rect((index % side) * size + inset, (index / side) * size + inset, size - 2f * inset, size - 2f * inset);
        }
    }
}
