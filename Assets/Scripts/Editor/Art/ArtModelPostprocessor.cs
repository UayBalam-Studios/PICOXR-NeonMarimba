using System;
using UnityEditor;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the Blender exports under Assets/Art/Models (PRD 5.7): meters at scale 1 with the axis
    /// conversion baked, the mesh only (no materials, cameras, lights or animation), Blender's normals, Mikk tangents for
    /// the normal maps, not readable at runtime, and Blender's own lightmap UVs (UV1) instead of generated ones. The
    /// marimba kit's modules (GM-11b) are readable: InstrumentMeshBuilder assembles them per size at runtime, and their
    /// vertex colour carries the emission mask.
    /// </summary>
    public sealed class ArtModelPostprocessor : AssetPostprocessor
    {
        public const string ModelsFolder = "Assets/Art/Models/";
        public const string MarimbaFolder = ModelsFolder + "Marimba/";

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
            importer.isReadable = assetPath.StartsWith(MarimbaFolder, StringComparison.Ordinal);
            importer.generateSecondaryUV = false;
        }
    }
}
