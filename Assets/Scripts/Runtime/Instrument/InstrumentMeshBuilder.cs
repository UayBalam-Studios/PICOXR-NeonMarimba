using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Reusable mesh buffers. UV0 carries edge-distance data per face, (u, v, faceWidth, faceHeight) in meters, so
    /// NM_Bars can draw edge lines; UV2 (TEXCOORD1) is (bar index, 0), with −1 for frame parts.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices;
        public readonly List<Vector3> Normals;
        public readonly List<Vector4> Uv0;
        public readonly List<Vector2> Uv2;
        public readonly List<int> Triangles;

        public MeshData(int vertexCapacity = 1024)
        {
            Vertices = new List<Vector3>(vertexCapacity);
            Normals = new List<Vector3>(vertexCapacity);
            Uv0 = new List<Vector4>(vertexCapacity);
            Uv2 = new List<Vector2>(vertexCapacity);
            Triangles = new List<int>(vertexCapacity * 2);
        }

        public int TriangleCount => Triangles.Count / 3;

        public void Clear()
        {
            Vertices.Clear();
            Normals.Clear();
            Uv0.Clear();
            Uv2.Clear();
            Triangles.Clear();
        }

        /// <summary>Copies the buffers into <paramref name="mesh"/> (no managed allocations).</summary>
        public void ApplyTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Uv0);
            mesh.SetUVs(1, Uv2);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
        }
    }

    /// <summary>
    /// Builds the instrument meshes in instrument space (GM-02, GM-11): bars as boxes; resonators as capped cylinders
    /// under each bar, clipped above the tracking floor; a front rail, a back rail along the accidentals' back ends
    /// and 4 legs to the floor. Plain C#; writes into reusable <see cref="MeshData"/>.
    /// </summary>
    public sealed class InstrumentMeshBuilder
    {
        // Faces that should never draw an edge line along one axis use a face size far larger than any distance.
        const float NoEdge = 1000f;

        readonly InstrumentConfig _config;

        public InstrumentMeshBuilder(InstrumentConfig config)
        {
            _config = config;
        }

        public void BuildBars(InstrumentLayout layout, MeshData into)
        {
            into.Clear();
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                var min = new Vector3(bar.X - bar.Width * 0.5f, bar.TopY - _config.BarThickness, bar.FrontZ);
                var max = new Vector3(bar.X + bar.Width * 0.5f, bar.TopY, bar.BackZ);
                AddBox(into, (min + max) * 0.5f, Vector3.right, Vector3.up, Vector3.forward, (max - min) * 0.5f, bar.Index);
            }
        }

        /// <param name="floorY">The tracking floor's height in instrument space (−PlayHeight).</param>
        public void BuildResonatorsAndFrame(InstrumentLayout layout, float floorY, MeshData into)
        {
            into.Clear();
            BuildResonators(layout, floorY, into);
            BuildFrame(layout, floorY, into);
        }

        void BuildResonators(InstrumentLayout layout, float floorY, MeshData into)
        {
            float minBottom = floorY + _config.ResonatorFloorClearance;
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                float t = NoteMath.RegisterT(bar.Midi);
                float top = bar.TopY - _config.ResonatorTopOffset;
                float length = Mathf.Lerp(_config.ResonatorLengthLow, _config.ResonatorLengthHigh, t);
                float bottom = Mathf.Max(top - length, minBottom);
                if (top - bottom <= 0.001f) continue;

                float radius = bar.Width * _config.ResonatorRadiusScale;
                AddCylinder(into, new Vector3(bar.X, 0f, bar.CenterLocal.z), radius, bottom, top, _config.ResonatorSides, bar.Index);
            }
        }

        void BuildFrame(InstrumentLayout layout, float floorY, MeshData into)
        {
            BarSpec lowest = layout[0];
            BarSpec highest = layout[layout.BarCount - 1];
            float left = lowest.X - lowest.Width * 0.5f - _config.FrameRailOverhang * 0.5f;
            float right = highest.X + highest.Width * 0.5f + _config.FrameRailOverhang * 0.5f;
            float size = _config.FrameRailSize;
            float half = size * 0.5f;

            // Front rail: straight, along z = FrameRailInset.
            float frontZ = _config.FrameRailInset;
            AddRail(into, new Vector3(left, _config.FrameRailY, frontZ), new Vector3(right, _config.FrameRailY, frontZ), half);

            // Back rail: along the accidentals' BackZ − inset, extrapolated to the rail ends.
            float backLeftZ = frontZ;
            float backRightZ = frontZ;
            if (TryAccidentalBackLine(layout, out float zAtLeft, out float slope))
            {
                float firstX = FirstAccidentalX(layout);
                backLeftZ = zAtLeft + (left - firstX) * slope - _config.FrameRailInset;
                backRightZ = zAtLeft + (right - firstX) * slope - _config.FrameRailInset;
            }

            AddRail(into, new Vector3(left, _config.FrameRailY, backLeftZ), new Vector3(right, _config.FrameRailY, backRightZ), half);

            // Legs at the four rail ends, from under the rails down to the floor.
            float legTop = _config.FrameRailY - half;
            if (legTop - floorY <= 0.001f) return;

            float legHalf = _config.FrameLegSize * 0.5f;
            float legCenterY = (legTop + floorY) * 0.5f;
            var legHalfExtents = new Vector3(legHalf, (legTop - floorY) * 0.5f, legHalf);
            AddBox(into, new Vector3(left + legHalf, legCenterY, frontZ), Vector3.right, Vector3.up, Vector3.forward, legHalfExtents, -1);
            AddBox(into, new Vector3(right - legHalf, legCenterY, frontZ), Vector3.right, Vector3.up, Vector3.forward, legHalfExtents, -1);
            AddBox(into, new Vector3(left + legHalf, legCenterY, backLeftZ), Vector3.right, Vector3.up, Vector3.forward, legHalfExtents, -1);
            AddBox(into, new Vector3(right - legHalf, legCenterY, backRightZ), Vector3.right, Vector3.up, Vector3.forward, legHalfExtents, -1);
        }

        static float FirstAccidentalX(InstrumentLayout layout)
        {
            for (int i = 0; i < layout.BarCount; i++)
            {
                if (layout[i].Row == BarRow.Accidental) return layout[i].X;
            }

            return 0f;
        }

        /// <summary>The line through the lowest and highest accidentals' back ends: z at the first one, and dz/dx.</summary>
        static bool TryAccidentalBackLine(InstrumentLayout layout, out float zAtFirst, out float slope)
        {
            int first = -1;
            int last = -1;
            for (int i = 0; i < layout.BarCount; i++)
            {
                if (layout[i].Row != BarRow.Accidental) continue;
                if (first < 0) first = i;
                last = i;
            }

            zAtFirst = 0f;
            slope = 0f;
            if (first < 0) return false;

            zAtFirst = layout[first].BackZ;
            float dx = layout[last].X - layout[first].X;
            slope = dx > 0.0001f ? (layout[last].BackZ - layout[first].BackZ) / dx : 0f;
            return true;
        }

        static void AddRail(MeshData into, Vector3 from, Vector3 to, float halfSize)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            Vector3 axisX = along / length;
            Vector3 axisZ = Vector3.Cross(axisX, Vector3.up); // horizontal, perpendicular to the rail
            AddBox(into, (from + to) * 0.5f, axisX, Vector3.up, axisZ, new Vector3(length * 0.5f, halfSize, halfSize), -1);
        }

        // ---------------------------------------------------------------- mallets (GM-11)

        /// <summary>PH_MalletShaft: a capped cylinder along +Z from the grip (z = 0) to the head center (z = length).</summary>
        public static void BuildMalletShaft(float radius, float length, int sides, MeshData into)
        {
            into.Clear();
            int start = into.Vertices.Count;
            AddCylinder(into, Vector3.zero, radius, 0f, length, sides, -1);

            // The cylinder is built along +Y; turn it to +Z (y → z, z → −y).
            for (int i = start; i < into.Vertices.Count; i++)
            {
                into.Vertices[i] = YToZ(into.Vertices[i]);
                into.Normals[i] = YToZ(into.Normals[i]);
            }

            // The turn is a proper rotation, so winding is preserved.
        }

        static Vector3 YToZ(Vector3 v) => new Vector3(v.x, -v.z, v.y);

        /// <summary>PH_MalletHead: a UV sphere centered at the origin.</summary>
        public static void BuildMalletHead(float radius, int segments, int rings, MeshData into)
        {
            into.Clear();
            for (int r = 0; r <= rings; r++)
            {
                float polar = Mathf.PI * r / rings;
                for (int s = 0; s <= segments; s++)
                {
                    float azimuth = 2f * Mathf.PI * s / segments;
                    var normal = new Vector3(Mathf.Sin(polar) * Mathf.Cos(azimuth), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(azimuth));
                    into.Vertices.Add(normal * radius);
                    into.Normals.Add(normal);
                    into.Uv0.Add(new Vector4(NoEdge * 0.5f, NoEdge * 0.5f, NoEdge, NoEdge));
                    into.Uv2.Add(new Vector2(-1f, 0f));
                }
            }

            int stride = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride + 1;
                    int d = a + stride;
                    AddTriangleFacing(into, a, b, c, into.Normals[a] + into.Normals[c]);
                    AddTriangleFacing(into, a, c, d, into.Normals[a] + into.Normals[c]);
                }
            }
        }

        // ---------------------------------------------------------------- primitives

        /// <summary>An oriented box: 6 flat faces, 4 unshared vertices each.</summary>
        static void AddBox(MeshData into, Vector3 center, Vector3 axisX, Vector3 axisY, Vector3 axisZ, Vector3 half, int index)
        {
            Vector3 x = axisX * half.x;
            Vector3 y = axisY * half.y;
            Vector3 z = axisZ * half.z;
            float w = half.x * 2f;
            float h = half.y * 2f;
            float d = half.z * 2f;

            AddQuad(into, center + y - x - z, center + y + x - z, center + y + x + z, center + y - x + z, axisY, w, d, index);   // top
            AddQuad(into, center - y - x - z, center - y + x - z, center - y + x + z, center - y - x + z, -axisY, w, d, index);  // bottom
            AddQuad(into, center - z - x - y, center - z + x - y, center - z + x + y, center - z - x + y, -axisZ, w, h, index);  // front
            AddQuad(into, center + z - x - y, center + z + x - y, center + z + x + y, center + z - x + y, axisZ, w, h, index);   // back
            AddQuad(into, center - x - z - y, center - x + z - y, center - x + z + y, center - x - z + y, -axisX, d, h, index);  // left
            AddQuad(into, center + x - z - y, center + x + z - y, center + x + z + y, center + x - z + y, axisX, d, h, index);   // right
        }

        /// <summary>A flat quad a→b→c→d; UV0 runs (0,0) at a to (w,h) at c. Winding is chosen to face <paramref name="normal"/>.</summary>
        static void AddQuad(MeshData into, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float w, float h, int index)
        {
            int i = into.Vertices.Count;
            into.Vertices.Add(a);
            into.Vertices.Add(b);
            into.Vertices.Add(c);
            into.Vertices.Add(d);
            for (int k = 0; k < 4; k++)
            {
                into.Normals.Add(normal);
                into.Uv2.Add(new Vector2(index, 0f));
            }

            into.Uv0.Add(new Vector4(0f, 0f, w, h));
            into.Uv0.Add(new Vector4(w, 0f, w, h));
            into.Uv0.Add(new Vector4(w, h, w, h));
            into.Uv0.Add(new Vector4(0f, h, w, h));

            AddTriangleFacing(into, i, i + 1, i + 2, normal);
            AddTriangleFacing(into, i, i + 2, i + 3, normal);
        }

        /// <summary>
        /// A capped cylinder along +Y from <paramref name="bottom"/> to <paramref name="top"/>. Edge lines appear only at
        /// the rims: the side's u size and the caps' u and v sizes are <see cref="NoEdge"/>.
        /// </summary>
        static void AddCylinder(MeshData into, Vector3 axisPoint, float radius, float bottom, float top, int sides, int index)
        {
            float height = top - bottom;
            var uv2 = new Vector2(index, 0f);

            // Side: smooth normals, one quad per side.
            for (int s = 0; s < sides; s++)
            {
                Vector3 n0 = Radial(s, sides);
                Vector3 n1 = Radial(s + 1, sides);
                int i = into.Vertices.Count;
                into.Vertices.Add(axisPoint + n0 * radius + Vector3.up * bottom);
                into.Vertices.Add(axisPoint + n1 * radius + Vector3.up * bottom);
                into.Vertices.Add(axisPoint + n1 * radius + Vector3.up * top);
                into.Vertices.Add(axisPoint + n0 * radius + Vector3.up * top);
                into.Normals.Add(n0);
                into.Normals.Add(n1);
                into.Normals.Add(n1);
                into.Normals.Add(n0);
                into.Uv0.Add(new Vector4(NoEdge * 0.5f, 0f, NoEdge, height));
                into.Uv0.Add(new Vector4(NoEdge * 0.5f, 0f, NoEdge, height));
                into.Uv0.Add(new Vector4(NoEdge * 0.5f, height, NoEdge, height));
                into.Uv0.Add(new Vector4(NoEdge * 0.5f, height, NoEdge, height));
                for (int k = 0; k < 4; k++) into.Uv2.Add(uv2);

                Vector3 outward = n0 + n1;
                AddTriangleFacing(into, i, i + 1, i + 2, outward);
                AddTriangleFacing(into, i, i + 2, i + 3, outward);
            }

            AddCap(into, axisPoint, radius, bottom, Vector3.down, sides, uv2);
            AddCap(into, axisPoint, radius, top, Vector3.up, sides, uv2);
        }

        /// <summary>A fan cap; v = distance from the rim, so the edge line is the rim.</summary>
        static void AddCap(MeshData into, Vector3 axisPoint, float radius, float y, Vector3 normal, int sides, Vector2 uv2)
        {
            int center = into.Vertices.Count;
            into.Vertices.Add(axisPoint + Vector3.up * y);
            into.Normals.Add(normal);
            into.Uv0.Add(new Vector4(NoEdge * 0.5f, radius, NoEdge, NoEdge));
            into.Uv2.Add(uv2);

            for (int s = 0; s <= sides; s++)
            {
                into.Vertices.Add(axisPoint + Radial(s, sides) * radius + Vector3.up * y);
                into.Normals.Add(normal);
                into.Uv0.Add(new Vector4(NoEdge * 0.5f, 0f, NoEdge, NoEdge));
                into.Uv2.Add(uv2);
            }

            for (int s = 0; s < sides; s++)
            {
                AddTriangleFacing(into, center, center + 1 + s, center + 2 + s, normal);
            }
        }

        static Vector3 Radial(int step, int sides)
        {
            float angle = 2f * Mathf.PI * step / sides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        /// <summary>
        /// Adds a triangle wound to face <paramref name="facing"/>. Unity treats a triangle as front-facing when
        /// Cross(b − a, c − a) points toward the viewer.
        /// </summary>
        static void AddTriangleFacing(MeshData into, int a, int b, int c, Vector3 facing)
        {
            Vector3 pa = into.Vertices[a];
            Vector3 cross = Vector3.Cross(into.Vertices[b] - pa, into.Vertices[c] - pa);
            if (Vector3.Dot(cross, facing) < 0f)
            {
                int swap = b;
                b = c;
                c = swap;
            }

            into.Triangles.Add(a);
            into.Triangles.Add(b);
            into.Triangles.Add(c);
        }
    }
}
