using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// Reusable mesh buffers for the scenario mesh builders (GM-18, GM-19). UV0 is the surface UV; UV2 (Unity's
    /// mesh.uv2, TEXCOORD1) is (lane 0–15 or −1, height fraction 0..1); UV3 (mesh.uv3, TEXCOORD2) holds barycentric
    /// coordinates for wire edges.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices;
        public readonly List<Vector3> Normals;
        public readonly List<Vector2> Uv0;
        public readonly List<Vector2> Uv2;
        public readonly List<Vector3> Uv3;
        public readonly List<int> Triangles;

        public MeshData(int vertexCapacity = 256)
        {
            Vertices = new List<Vector3>(vertexCapacity);
            Normals = new List<Vector3>(vertexCapacity);
            Uv0 = new List<Vector2>(vertexCapacity);
            Uv2 = new List<Vector2>(vertexCapacity);
            Uv3 = new List<Vector3>(vertexCapacity);
            Triangles = new List<int>(vertexCapacity * 3);
        }

        public int VertexCount => Vertices.Count;
        public int TriangleCount => Triangles.Count / 3;

        public void Clear()
        {
            Vertices.Clear();
            Normals.Clear();
            Uv0.Clear();
            Uv2.Clear();
            Uv3.Clear();
            Triangles.Clear();
        }

        /// <summary>Adds a vertex with no lane (UV2 = (−1, 0)) and no barycentric data. Returns its index.</summary>
        public int AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            Vertices.Add(position);
            Normals.Add(normal);
            Uv0.Add(uv);
            Uv2.Add(new Vector2(-1f, 0f));
            Uv3.Add(Vector3.zero);
            return Vertices.Count - 1;
        }

        /// <summary>
        /// Adds a triangle wound to face <paramref name="facing"/>: Unity treats a triangle as front-facing when
        /// Cross(b − a, c − a) points toward the viewer.
        /// </summary>
        public void AddTriangleFacing(int a, int b, int c, Vector3 facing)
        {
            Vector3 pa = Vertices[a];
            if (Vector3.Dot(Vector3.Cross(Vertices[b] - pa, Vertices[c] - pa), facing) < 0f)
            {
                int swap = b;
                b = c;
                c = swap;
            }

            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        /// <summary>Appends <paramref name="other"/> transformed by <paramref name="matrix"/> (combining meshes).</summary>
        public void Append(MeshData other, Matrix4x4 matrix)
        {
            int offset = Vertices.Count;
            for (int i = 0; i < other.VertexCount; i++)
            {
                Vertices.Add(matrix.MultiplyPoint3x4(other.Vertices[i]));
                Normals.Add(matrix.MultiplyVector(other.Normals[i]).normalized);
                Uv0.Add(other.Uv0[i]);
                Uv2.Add(other.Uv2[i]);
                Uv3.Add(other.Uv3[i]);
            }

            foreach (int index in other.Triangles) Triangles.Add(index + offset);
        }

        /// <summary>Flips every triangle and normal (inside-out meshes such as the sky sphere).</summary>
        public void Invert()
        {
            for (int t = 0; t < Triangles.Count; t += 3)
            {
                int swap = Triangles[t + 1];
                Triangles[t + 1] = Triangles[t + 2];
                Triangles[t + 2] = swap;
            }

            for (int i = 0; i < Normals.Count; i++) Normals[i] = -Normals[i];
        }

        public void ApplyTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = Vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Uv0);
            mesh.SetUVs(1, Uv2);
            mesh.SetUVs(2, Uv3);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            ApplyTo(mesh);
            return mesh;
        }
    }
}
