using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>NM_Lit's emission modes (Assets/Shaders/NM_Lit.shader).</summary>
    public enum EmissionMode
    {
        /// <summary>One table row, named like the material.</summary>
        Single,

        /// <summary>Up to three rows, weighted per vertex by COLOR.rgb (_NM_EMISSIVE_SLOTS).</summary>
        Slots,

        /// <summary>The channel per vertex (TEXCOORD3.x); the row gives the idle, peak and tint (_NM_VCHANNEL).</summary>
        VChannel,
    }

    /// <summary>One Selva NM_Lit material (Phase 10): its texture set, emission mode, table rows and options.</summary>
    public sealed class SelvaMaterialSpec
    {
        public string Name;
        public string TextureSet;
        public EmissionMode Mode;
        public string[] Rows = Array.Empty<string>();
        public bool Lightmapped = true;
        public bool Wind;
        public bool AlphaClip;
        public bool Ripples;
        public float FogScale = 1f;
        public Vector3 SurgeFlood;
        public float MetaEmissionScale = 1f;
    }

    /// <summary>
    /// Builds the Selva NM_Lit materials from their specs and the ReactiveMaterialTable (PRD 5.7, GM-18): the texture
    /// set's maps, the keywords, each slot's channel, safe channel (large areas, GM-15), colour, idle and peak from its
    /// row, and the row names in the material's <see cref="RowsTag"/> tag so tests can check every slot against its
    /// row. Emissive materials contribute to the lightmap bake. Idempotent.
    /// </summary>
    public static class SelvaMaterials
    {
        public const string Folder = "Assets/Art/Materials/Selva";
        public const string TexturesFolder = "Assets/Art/Textures/Selva";
        public const string RowsTag = "NMRows";
        const string LitShader = "NeonMarimba/NM_Lit";

        public static string MaterialPath(string name) => $"{Folder}/{name}.mat";

        /// <summary>The table rows a material follows: its <see cref="RowsTag"/> list, else its own name.</summary>
        public static string[] RowsOf(Material material)
        {
            string tag = material.GetTag(RowsTag, false, string.Empty);
            return string.IsNullOrEmpty(tag) ? new[] { material.name } : tag.Split(';');
        }

        public static Material Build(SelvaMaterialSpec spec, ReactiveMaterialTable table)
        {
            SetupUtils.EnsureFolder(Folder);
            Material material = SetupUtils.EnsureMaterial(MaterialPath(spec.Name), LitShader);
            foreach ((string property, string map) in new[]
                     {
                         ("_BaseMap", spec.AlphaClip ? "AlbedoA" : "Albedo"), ("_NormalMap", "Normal"), ("_ORMMap", "ORM"),
                         ("_EmissionMap", "Emissive"),
                     })
            {
                string path = $"{TexturesFolder}/{spec.TextureSet}_{map}.png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");
                if (material.GetTexture(property) != texture) material.SetTexture(property, texture);
            }

            string[] suffixes = { string.Empty, "2", "3" };
            for (int slot = 0; slot < suffixes.Length; slot++)
            {
                string suffix = suffixes[slot];
                if (slot >= spec.Rows.Length)
                {
                    ScenarioSetupUtils.SetFloat(material, "_Channel" + suffix, -1f);
                    ScenarioSetupUtils.SetFloat(material, "_SafeChannel" + suffix, -1f);
                    ScenarioSetupUtils.SetFloat(material, "_EmissionIdle" + suffix, 0f);
                    ScenarioSetupUtils.SetFloat(material, "_EmissionPeak" + suffix, 0f);
                    continue;
                }

                if (!table.TryGet(spec.Rows[slot], out ReactiveMaterialTable.Entry row))
                {
                    throw new InvalidOperationException($"[Setup] {spec.Name}: no '{spec.Rows[slot]}' row in the reactive table.");
                }

                // A per-vertex channel material takes only the row's response and tint; the channel comes per vertex.
                bool perVertex = spec.Mode == EmissionMode.VChannel;
                ScenarioSetupUtils.SetFloat(material, "_Channel" + suffix, perVertex ? -1f : row.Channel);
                ScenarioSetupUtils.SetFloat(material, "_SafeChannel" + suffix, !perVertex && row.LargeArea ? row.SafeChannel : -1f);
                ScenarioSetupUtils.SetColor(material, "_EmissionColor" + suffix, perVertex ? Color.white : row.EmissionColor.gamma);
                ScenarioSetupUtils.SetFloat(material, "_EmissionIdle" + suffix, row.EmissionIdle);
                ScenarioSetupUtils.SetFloat(material, "_EmissionPeak" + suffix, row.EmissionPeak);
                if (slot == 0)
                {
                    // Slot materials paint their colours in the kit's maps, so their albedo stays as painted (a row's tint is the
                    // demo's colour for one small part, the speaker rings' near-black, which would darken the whole mesh); the
                    // others take the row's idle → peak tint, the demo's way.
                    bool painted = spec.Mode == EmissionMode.Slots;
                    ScenarioSetupUtils.SetColor(material, "_AlbedoIdle", painted ? Color.white : row.AlbedoIdle.gamma);
                    ScenarioSetupUtils.SetColor(material, "_AlbedoPeak", painted ? Color.white : row.AlbedoPeak.gamma);
                }
            }

            ScenarioSetupUtils.SetKeyword(material, "_Lightmapped", "_NM_LIGHTMAP", spec.Lightmapped);
            ScenarioSetupUtils.SetKeyword(material, "_Slots", "_NM_EMISSIVE_SLOTS", spec.Mode == EmissionMode.Slots);
            ScenarioSetupUtils.SetKeyword(material, "_VChannel", "_NM_VCHANNEL", spec.Mode == EmissionMode.VChannel);
            ScenarioSetupUtils.SetKeyword(material, "_Wind", "_NM_WIND", spec.Wind);
            ScenarioSetupUtils.SetKeyword(material, "_AlphaClip", "_NM_ALPHACLIP", spec.AlphaClip);
            ScenarioSetupUtils.SetKeyword(material, "_Ripples", "_NM_RIPPLES", spec.Ripples);
            ScenarioSetupUtils.SetFloat(material, "_FogScale", spec.FogScale);
            ScenarioSetupUtils.SetFloat(material, "_MetaEmissionScale", spec.MetaEmissionScale);
            Vector4 flood = new Vector4(spec.SurgeFlood.x, spec.SurgeFlood.y, spec.SurgeFlood.z, 0f);
            if (material.GetVector("_SurgeFlood") != flood) material.SetVector("_SurgeFlood", flood);

            string rows = spec.Mode == EmissionMode.Single && spec.Rows.Length == 1 && spec.Rows[0] == spec.Name
                ? string.Empty : string.Join(";", spec.Rows);
            if (material.GetTag(RowsTag, false, string.Empty) != rows) material.SetOverrideTag(RowsTag, rows);

            int queue = spec.AlphaClip ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
            if (material.renderQueue != (queue < 0 ? material.shader.renderQueue : queue)) material.renderQueue = queue;
            MaterialGlobalIlluminationFlags gi = MaterialGlobalIlluminationFlags.BakedEmissive;
            if (material.globalIlluminationFlags != gi) material.globalIlluminationFlags = gi;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
