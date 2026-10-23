using System;
using UnityEditor;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the Blender exports under Assets/Art/Models (PRD 5.7): meters at scale 1 with the axis
    /// conversion baked, the mesh only (no materials, cameras, lights or animation), Blender's normals, Mikk tangents for
    /// the normal maps, not readable at runtime, and Blender's own lightmap UVs (UV1) instead of generated ones.
    /// </summary>
    public sealed class ArtModelPostprocessor : AssetPostprocessor
    {
        public const string ModelsFolder = "Assets/Art/Models/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsFolder, StringComparison.Ordinal)) return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.generateSecondaryUV = false;
        }
    }
}
