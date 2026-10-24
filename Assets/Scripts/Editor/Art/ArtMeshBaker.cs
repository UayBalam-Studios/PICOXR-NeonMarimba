using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Turns an imported Blender model into the mesh asset the scenes use (PRD 5.7): Assets/Art/Meshes/&lt;Area&gt;/
    /// &lt;Asset&gt;.asset, updated in place so its GUID and references survive a rebuild. Unity owns the reactive channel
    /// data: <c>addChannels</c> writes it (UV2.x = bar index for the marimba bars, Phase 9). <see cref="CheckContract"/>
    /// is what the EditMode contract tests check every baked mesh against.
    /// </summary>
    public static class ArtMeshBaker
    {
        public const string ModelsFolder = "Assets/Art/Models";
        public const string MeshesFolder = "Assets/Art/Meshes";

        public static string ModelPath(string area, string asset) => $"{ModelsFolder}/{area}/{asset}.fbx";

        public static string MeshPath(string area, string asset) => $"{MeshesFolder}/{area}/{asset}.asset";

        /// <summary>
        /// Bakes the model's first mesh to <c>Meshes/&lt;Area&gt;/&lt;bakedName ?? asset&gt;.asset</c> (one model can be
        /// baked into several meshes with different channels); throws if the model hasn't been exported by the Blender build.
        /// </summary>
        public static Mesh Bake(string area, string asset, Action<Mesh> addChannels = null, string bakedName = null)
        {
            string modelPath = ModelPath(area, asset);
            Mesh source = null;
            foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (item is Mesh mesh)
                {
                    source = mesh;
                    break;
                }
            }

            if (source == null)
            {
                throw new InvalidOperationException(
                    $"[Art] No mesh in {modelPath}. Build the art first: see docs/ART_PIPELINE.md (Commands).");
            }

            Mesh baked = Object.Instantiate(source);
            baked.name = bakedName ?? asset;
            addChannels?.Invoke(baked);
            if (baked.isReadable) baked.RecalculateBounds(); // unreadable copies keep the import's bounds (Editor only)

            string path = MeshPath(area, bakedName ?? asset);
            SetupUtils.EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(baked, path);
                return baked;
            }

            EditorUtility.CopySerialized(baked, existing);
            Object.DestroyImmediate(baked);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>The mesh contract: within its triangle budget, with normals, tangents and UV0, and UV1 (lightmap) for static meshes.</summary>
        public static List<string> CheckContract(Mesh mesh, int triangleBudget, bool isStatic)
        {
            var problems = new List<string>();
            if (mesh == null)
            {
                problems.Add("missing");
                return problems;
            }

            long triangles = 0;
            for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
            if (triangles == 0) problems.Add("no triangles");
            if (triangles > triangleBudget) problems.Add($"{triangles} triangles > budget {triangleBudget}");
            if (!mesh.HasVertexAttribute(VertexAttribute.Normal)) problems.Add("no normals");
            if (!mesh.HasVertexAttribute(VertexAttribute.Tangent)) problems.Add("no tangents");
            if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0)) problems.Add("no UV0");
            if (isStatic && !mesh.HasVertexAttribute(VertexAttribute.TexCoord1)) problems.Add("no UV1 (lightmap)");
            return problems;
        }
    }
}
