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

        /// <summary>Up to four rows, one per zone in the Zones map's r, g, b, a (_NM_ZONES, GM-30).</summary>
        Zones,
    }

    /// <summary>Which strikes an audio reaction answers (NM_Lit _ReactMatch / _PulseMatch, NM_StrikeMatches).</summary>
    public enum StrikeMatch
    {
        Any = 0,
        Band = 1,
        PitchClass = 2,
        Note = 3,
        /// <summary>The vertex's own TEXCOORD3: its note, pitch class or band.</summary>
        PerVertex = 4,
        BandsUpTo = 5,
        /// <summary>As PerVertex, but a vertex on another channel (rms, onset, the harmony) answers every strike (the crypt's lords).</summary>
        PerVertexOrAny = 7,
    }

    /// <summary>NM_Lit's audio motion modes (_ReactMode).</summary>
    public enum ReactMode
    {
        /// <summary>Up, with a nod toward the deck: a damped spring per matching strike.</summary>
        Bounce = 0,
        /// <summary>Toward the deck, level (speaker cones, which face it).</summary>
        Pump = 1,
        /// <summary>Up, signed by the weight, on the matched band's energy (canopy panels).</summary>
        Flutter = 2,
    }

    /// <summary>Audio motion (_NM_REACT, GM-18; TEXCOORD2 = weight, phase): amplitudes stay within XR-06's caps.</summary>
    public sealed class ReactSpec
    {
        public ReactMode Mode;
        public StrikeMatch Match;
        public float Value;
        public float Amplitude = 0.05f;
        public float Hz = 2.5f;
        public float Tau = 0.5f;
        public float Lag = 0.1f;
        /// <summary>The motion waits for the strike's ripple to reach the vertex.</summary>
        public bool Wave;
        /// <summary>A pump goes along the vertex's TEXCOORD3.zw (x, z), which Unity writes (the crypt's lords face the vault's middle).</summary>
        public bool VertexAxis;
    }

    /// <summary>Travelling pulses (_NM_PULSE, GM-18): along world height, UV0.x or the distance from the deck.</summary>
    public sealed class PulseSpec
    {
        public enum PulseAxis { Height = 0, U = 1, DistanceFromDeck = 2 }

        public PulseAxis Axis;
        public StrikeMatch Match;
        public float Value;
        public float Scale = 1f;
        public float Offset;
        public float Gain = 3f;
        public bool UseMap = true;
        public Vector3 Slots = Vector3.one;
    }

    /// <summary>
    /// The live spectrum on display faces (_NM_EQ, GM-18): inside Rect (u0, u1, v0, v1) on the faces Slots weights, in the
    /// band colours or Palette's six (gamma); and the scope (GM-30) inside ScopeRect (a zero width: none) in ScopeColor.
    /// </summary>
    public sealed class EqualizerSpec
    {
        public Vector4 Rect = new Vector4(0f, 1f, 0f, 1f);
        public Vector3 Slots = new Vector3(1f, 0f, 0f);
        public float Gain = 4f;
        public Color[] Palette;
        public Vector4 ScopeRect = new Vector4(0f, 0f, 0f, 1f);
        public Color ScopeColor = new Color(0.16f, 0.96f, 0.66f);
    }

    /// <summary>
    /// The note tint (GM-18, follow-up 3): the slots Slots weights lean toward the hue of the notes just played by Amount
    /// and lift by SwellLift × the swell; with FillHeight > 0 the emission also rises from FillBase as you play (the
    /// temple). Slow (NoteTint), so large areas may use it (GM-15).
    /// </summary>
    public sealed class TintSpec
    {
        public float Amount = 0.6f;
        /// <summary>The slots (xyz) or zones (xyzw) that lean; zone 4 (w) only when set.</summary>
        public Vector4 Slots = new Vector4(1f, 1f, 1f, 0f);
        public float SwellLift = 0.6f;
        public float FillBase;
        public float FillHeight;
        public float FillSoft = 2f;
        public float FillBoost;
        public float FillIntensity = 1.5f;
        public float FillSwell = 0.3f;
    }

    /// <summary>
    /// One world's NM_Lit material (Phase 10; by area since v2.1): its texture set (in its area's Textures folder, or
    /// another area's as "Area/Set"), emission mode, table rows and options.
    /// </summary>
    public sealed class SelvaMaterialSpec
    {
        public string Name;
        public string Area = SelvaMaterials.SelvaArea;
        public string TextureSet;
        public EmissionMode Mode;
        public string[] Rows = Array.Empty<string>();
        public bool Lightmapped = true;
        public bool Wind;
        public bool AlphaClip;
        public bool Ripples;
        /// <summary>The ripples' strength (_RippleGain): above 1 where they arrive faded (the crypt's walls, 8 m out).</summary>
        public float RippleGain = 1f;
        /// <summary>Ripples measured in 3D from the strike (thin arcs up walls) rather than across the floor (_Ripples3D).</summary>
        public bool Ripples3D;
        public float FogScale = 1f;
        /// <summary>The KeyColor × Surge envelope per slot (xyz) or zone (xyzw).</summary>
        public Vector4 SurgeFlood;
        /// <summary>The world's light pools add to the diffuse (_NM_POOLS, GM-30).</summary>
        public bool Pools;
        public float MetaEmissionScale = 1f;
        public ReactSpec React;
        public PulseSpec Pulse;
        public EqualizerSpec Equalizer;
        public TintSpec Tint;
    }

    /// <summary>
    /// Builds a world's NM_Lit materials from their specs and the ReactiveMaterialTable (PRD 5.7, GM-18; Selva's in
    /// Phase 10, the crypt's in Phase 15): the texture set's maps, the keywords, each slot's channel, safe channel (large
    /// areas, GM-15), colour, idle and peak from its row, and the row names in the material's <see cref="RowsTag"/> tag
    /// so tests can check every slot against its row. Emissive materials contribute to the lightmap bake. Idempotent.
    /// </summary>
    public static class SelvaMaterials
    {
        /// <summary>XR-06: the largest audio motion any world material may make (m).</summary>
        public const float MaxReactAmplitude = 0.08f;

        public const string SelvaArea = "Selva";
        public const string Folder = "Assets/Art/Materials/Selva";
        public const string TexturesFolder = "Assets/Art/Textures/Selva";
        public const string RowsTag = "NMRows";
        const string LitShader = "NeonMarimba/NM_Lit";
        static readonly string[] SlotSuffixes = { string.Empty, "2", "3", "4" };

        public static string MaterialPath(string name) => $"{Folder}/{name}.mat";

        public static string FolderOf(string area) => $"Assets/Art/Materials/{area}";

        public static string MaterialPath(string area, string name) => $"{FolderOf(area)}/{name}.mat";

        /// <summary>A texture set's map: in <paramref name="area"/>'s Textures folder, or another area's for "Area/Set".</summary>
        public static string MapPath(string area, string textureSet, string map)
        {
            int slash = textureSet.IndexOf('/');
            return slash < 0
                ? $"Assets/Art/Textures/{area}/{textureSet}_{map}.png"
                : $"Assets/Art/Textures/{textureSet.Substring(0, slash)}/{textureSet.Substring(slash + 1)}_{map}.png";
        }

        /// <summary>The table rows a material follows: its <see cref="RowsTag"/> list, else its own name.</summary>
        public static string[] RowsOf(Material material)
        {
            string tag = material.GetTag(RowsTag, false, string.Empty);
            return string.IsNullOrEmpty(tag) ? new[] { material.name } : tag.Split(';');
        }

        public static Material Build(SelvaMaterialSpec spec, ReactiveMaterialTable table)
        {
            SetupUtils.EnsureFolder(FolderOf(spec.Area));
            Material material = SetupUtils.EnsureMaterial(MaterialPath(spec.Area, spec.Name), LitShader);
            bool zones = spec.Mode == EmissionMode.Zones;
            foreach ((string property, string map) in new[]
                     {
                         ("_BaseMap", spec.AlphaClip ? "AlbedoA" : "Albedo"), ("_NormalMap", "Normal"), ("_ORMMap", "ORM"),
                         ("_EmissionMap", zones ? "Zones" : "Emissive"),
                     })
            {
                string path = MapPath(spec.Area, spec.TextureSet, map);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");
                if (material.GetTexture(property) != texture) material.SetTexture(property, texture);
            }

            if (spec.Rows.Length > (zones ? 4 : 3)) throw new InvalidOperationException($"[Setup] {spec.Name}: too many rows.");
            for (int slot = 0; slot < (zones ? 4 : 3); slot++)
            {
                string suffix = SlotSuffixes[slot];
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
            ScenarioSetupUtils.SetKeyword(material, "_Zones", "_NM_ZONES", zones);
            ScenarioSetupUtils.SetKeyword(material, "_Pools", "_NM_POOLS", spec.Pools);
            ScenarioSetupUtils.SetKeyword(material, "_Wind", "_NM_WIND", spec.Wind);
            ScenarioSetupUtils.SetKeyword(material, "_AlphaClip", "_NM_ALPHACLIP", spec.AlphaClip);
            ScenarioSetupUtils.SetKeyword(material, "_Ripples", "_NM_RIPPLES", spec.Ripples);
            ScenarioSetupUtils.SetFloat(material, "_RippleGain", spec.RippleGain);
            ScenarioSetupUtils.SetFloat(material, "_Ripples3D", spec.Ripples3D ? 1f : 0f);
            ApplyReactive(material, spec);
            ScenarioSetupUtils.SetFloat(material, "_FogScale", spec.FogScale);
            ScenarioSetupUtils.SetFloat(material, "_MetaEmissionScale", spec.MetaEmissionScale);
            if (material.GetVector("_SurgeFlood") != spec.SurgeFlood) material.SetVector("_SurgeFlood", spec.SurgeFlood);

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

        /// <summary>The audio-reactive options (GM-18): motion, pulses, the equalizer and the note tint, each off unless its spec is given.</summary>
        static void ApplyReactive(Material material, SelvaMaterialSpec spec)
        {
            ReactSpec react = spec.React;
            ScenarioSetupUtils.SetKeyword(material, "_React", "_NM_REACT", react != null);
            if (react != null)
            {
                if (react.Amplitude > MaxReactAmplitude)
                    throw new InvalidOperationException($"[Setup] {spec.Name}: motion {react.Amplitude} m exceeds XR-06's {MaxReactAmplitude} m.");
                ScenarioSetupUtils.SetFloat(material, "_ReactMode", (float)react.Mode);
                ScenarioSetupUtils.SetFloat(material, "_ReactMatch", (float)react.Match);
                ScenarioSetupUtils.SetFloat(material, "_ReactValue", react.Value);
                ScenarioSetupUtils.SetFloat(material, "_ReactAmplitude", react.Amplitude);
                ScenarioSetupUtils.SetFloat(material, "_ReactHz", react.Hz);
                ScenarioSetupUtils.SetFloat(material, "_ReactTau", react.Tau);
                ScenarioSetupUtils.SetFloat(material, "_ReactLag", react.Lag);
                ScenarioSetupUtils.SetFloat(material, "_ReactWave", react.Wave ? 1f : 0f);
            }

            ScenarioSetupUtils.SetFloat(material, "_ReactVertexAxis", react != null && react.VertexAxis ? 1f : 0f);

            PulseSpec pulse = spec.Pulse;
            ScenarioSetupUtils.SetKeyword(material, "_Pulse", "_NM_PULSE", pulse != null);
            if (pulse != null)
            {
                ScenarioSetupUtils.SetFloat(material, "_PulseAxis", (float)pulse.Axis);
                ScenarioSetupUtils.SetFloat(material, "_PulseMatch", (float)pulse.Match);
                ScenarioSetupUtils.SetFloat(material, "_PulseValue", pulse.Value);
                ScenarioSetupUtils.SetFloat(material, "_PulseScale", pulse.Scale);
                ScenarioSetupUtils.SetFloat(material, "_PulseOffset", pulse.Offset);
                ScenarioSetupUtils.SetFloat(material, "_PulseGain", pulse.Gain);
                ScenarioSetupUtils.SetFloat(material, "_PulseUseMap", pulse.UseMap ? 1f : 0f);
                SetVector(material, "_PulseSlots", pulse.Slots);
            }

            // The note tint has no keyword: zero amount, lift and fill height turn it off.
            TintSpec tint = spec.Tint;
            ScenarioSetupUtils.SetFloat(material, "_TintAmount", tint?.Amount ?? 0f);
            SetVector(material, "_TintSlots", tint?.Slots ?? new Vector4(1f, 1f, 1f, 0f));
            ScenarioSetupUtils.SetFloat(material, "_SwellLift", tint?.SwellLift ?? 0f);
            ScenarioSetupUtils.SetFloat(material, "_FillHeight", tint?.FillHeight ?? 0f);
            if (tint != null)
            {
                ScenarioSetupUtils.SetFloat(material, "_FillBase", tint.FillBase);
                ScenarioSetupUtils.SetFloat(material, "_FillSoft", tint.FillSoft);
                ScenarioSetupUtils.SetFloat(material, "_FillBoost", tint.FillBoost);
                ScenarioSetupUtils.SetFloat(material, "_FillIntensity", tint.FillIntensity);
                ScenarioSetupUtils.SetFloat(material, "_FillSwell", tint.FillSwell);
            }

            EqualizerSpec equalizer = spec.Equalizer;
            ScenarioSetupUtils.SetKeyword(material, "_Equalizer", "_NM_EQ", equalizer != null);
            if (equalizer != null)
            {
                SetVector(material, "_EqRect", equalizer.Rect);
                SetVector(material, "_EqSlots", equalizer.Slots);
                ScenarioSetupUtils.SetFloat(material, "_EqGain", equalizer.Gain);
            }

            Color[] palette = equalizer?.Palette;
            if (palette != null && palette.Length != 6) throw new InvalidOperationException($"[Setup] {spec.Name}: an equalizer palette has six colours.");
            ScenarioSetupUtils.SetFloat(material, "_EqPalette", palette != null ? 1f : 0f);
            for (int bar = 0; bar < 6; bar++) ScenarioSetupUtils.SetColor(material, $"_EqColor{bar}", palette?[bar] ?? Color.white);
            SetVector(material, "_ScopeRect", equalizer?.ScopeRect ?? new Vector4(0f, 0f, 0f, 1f));
            if (equalizer != null) ScenarioSetupUtils.SetColor(material, "_ScopeColor", equalizer.ScopeColor);
        }

        static void SetVector(Material material, string property, Vector4 value)
        {
            if (material.GetVector(property) != value) material.SetVector(property, value);
        }
    }
}
