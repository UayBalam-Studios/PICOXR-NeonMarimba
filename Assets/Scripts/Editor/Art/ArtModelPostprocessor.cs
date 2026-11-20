using System;
using UnityEditor;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the Blender exports under Assets/Art/Models (PRD 5.7): meters at scale 1 with the axis
    /// conversion baked, the mesh only (no materials, cameras, lights or animation), Blender's normals, Mikk tangents for
    /// the normal maps, not readable at runtime, and Blender's own lightmap UVs (UV1) instead of generated ones. The
    /// marimba kit's modules (GM-11b) are readable: InstrumentMeshBuilder assembles them per size at runtime, and their
    /// vertex colour carries the emission mask. So are the Selva, Pakal and Kiosco kits': the setup reads every placed copy to
    /// merge them (StaticCombiner) and writes their reactive channels, and an unreadable mesh came back empty on the first
    /// setup after a domain reload. The scenes reference only the baked meshes, so the player gains nothing from this.
    /// </summary>
    public sealed class ArtModelPostprocessor : AssetPostprocessor
    {
        public const string ModelsFolder = "Assets/Art/Models/";
        public const string MarimbaFolder = ModelsFolder + "Marimba/";
        public const string SelvaFolder = ModelsFolder + "Selva/";
        public const string PakalFolder = ModelsFolder + "Pakal/";
        public const string KioscoFolder = ModelsFolder + "Kiosco/";

        /// <summary>Bumped when these settings change, so Unity reimports every model with them (1: the Selva kit readable; 2: the Kiosco kit).</summary>
        public override uint GetVersion() => 2;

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
            importer.isReadable = assetPath.StartsWith(MarimbaFolder, StringComparison.Ordinal) ||
                                  assetPath.StartsWith(SelvaFolder, StringComparison.Ordinal) ||
                                  assetPath.StartsWith(PakalFolder, StringComparison.Ordinal) ||
                                  assetPath.StartsWith(KioscoFolder, StringComparison.Ordinal);
            importer.generateSecondaryUV = false;
        }
    }
}
