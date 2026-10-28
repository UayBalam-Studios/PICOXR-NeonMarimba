using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// One world's definition (GM-19): its scene, minor and major palettes, KeyColor influence, stars, reverb, ambience,
    /// tile swatch, layout seed, its world config (fog and key light) and its pause-menu eyebrow. Assets live in
    /// Assets/Config/Scenarios/&lt;ScenarioId&gt;.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Scenarios/Scenario Definition", fileName = "ScenarioDefinition")]
    public sealed class ScenarioDefinition : ScriptableObject
    {
        public ScenarioId Id;
        public string DisplayName;
        public string SceneName;

        [Tooltip("In this release's build (PRD v2.1: Selva Lacandona and Tumba de Pakal). The setup puts shipping scenes in Build Settings.")]
        public bool Shipping = true;

        [Header("Minor palette (gamma)")]
        public Color MinorSkyTop;
        public Color MinorSkyHorizon;
        public Color MinorGround;
        public Color MinorLine;

        [Header("Major palette (gamma)")]
        public Color MajorSkyTop;
        public Color MajorSkyHorizon;
        public Color MajorGround;
        public Color MajorLine;

        [Tooltip("How strongly KeyColor tints the palette (GM-17).")]
        public float KeyInfluence = 0.35f;

        [Range(0f, 1f)] public float StarDensity;
        public AudioReverbPreset ReverbPreset = AudioReverbPreset.Off;

        [Tooltip("Phase 4 (AUD-03).")]
        public AudioClip AmbienceClip;
        public float AmbienceDb = -20f;

        [Tooltip("The two swatch colors of this world's tile in the scenario select panel (Phase 6).")]
        public Color[] TileSwatch = new Color[2];

        [Tooltip("The world's card in Choose a world (UI-04): one line about the place.")]
        [TextArea] public string Description;

        [Tooltip("The card's chips: what the notes light, then the reverb (UI-04).")]
        public string[] CardTags = new string[0];

        [Tooltip("The world's config (SelvaConfig, PakalConfig): its fog and key light (GM-18) follow it on every switch.")]
        public ScriptableObject World;

        [Tooltip("The pause menu's eyebrow in this world (UI-05): its name and its reverb.")]
        public string Eyebrow;

        [Tooltip("Layout seed; starts at the ScenarioId index × 1000 + 7.")]
        public int Seed;

        public static int DefaultSeed(ScenarioId id) => (int)id * 1000 + 7;

        /// <summary>The fog and key light of <see cref="World"/>; false when it has none.</summary>
        public bool TryGetLook(out WorldLook look) => WorldLook.TryRead(World, out look);

        public ScenarioPalette Palette => new ScenarioPalette
        {
            MinorSkyTop = MinorSkyTop,
            MinorSkyHorizon = MinorSkyHorizon,
            MinorGround = MinorGround,
            MinorLine = MinorLine,
            MajorSkyTop = MajorSkyTop,
            MajorSkyHorizon = MajorSkyHorizon,
            MajorGround = MajorGround,
            MajorLine = MajorLine,
            KeyInfluence = KeyInfluence,
        };
    }
}
