using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// UI layout and timing (UI-01 – UI-12): the canvas scale, panel sizes (canvas units) and poses (m), notices, the title
    /// card and the RESONADOR. 1 canvas unit = 1 mockup px = CanvasScale m (1.25 mm), so the panels are built from the
    /// mockups' numbers and the smallest menu buttons (64 px) are 80 mm. Colours, shapes and type live in UITheme.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/UI Config", fileName = "UIConfig")]
    public sealed class UIConfig : ScriptableObject
    {
        /// <summary>The layout the asset's values belong to; SetupPhase8 resets older assets to the V2 defaults.</summary>
        public const int CurrentVersion = 4;

        [Tooltip("Setup migration marker (CurrentVersion).")]
        public int Version;

        [Header("Canvas (UI-01)")]
        [Tooltip("World-space canvas scale (m per canvas unit): 1 unit = 1 mockup px = 1.25 mm.")]
        public float CanvasScale = 0.00125f;
        public float MinButtonSizeMm = 80f;
        [Tooltip("The XRPokeInteractors' poke depth (UI-08, XR-13): how far past a button the mallet tip still presses it.")]
        public float PokeDepthMm = 10f;

        [Header("Safety notice (UI-02)")]
        public Vector2 SafetySize = new Vector2(920f, 700f);
        public float SafetyDistance = 1.4f;
        [Tooltip("Center height relative to eye height (m).")]
        public float SafetyHeight = -0.10f;

        [Header("Height setup (UI-03)")]
        public Vector2 HeightSetupSize = new Vector2(800f, 300f);
        public float HeightSetupDistance = 1.4f;
        [Tooltip("The panel's top edge above eye height (m).")]
        public float HeightSetupTopAboveEye = 0.25f;
        [Tooltip("The readout plate (canvas units) and its own scale (m per unit): 560 units = 440 mm.")]
        public Vector2 PlateSize = new Vector2(560f, 76f);
        public float PlateScale = 0.000786f;
        public float PlateDistance = 0.8f;
        [Tooltip("The plate's center above the mean mallet-head height (m).")]
        public float PlateAboveMallets = 0.25f;
        [Tooltip("How fast the plate follows the mallets' height (1/s).")]
        public float PlateFollowRate = 8f;
        [Tooltip("Ghost bars: dash and gap along each outline (m), line width (m) and opacity.")]
        public float GhostDash = 0.03f;
        public float GhostGap = 0.02f;
        public float GhostLineWidth = 0.004f;
        [Range(0f, 1f)] public float GhostAlpha = 0.7f;

        [Header("Choose a world (UI-04)")]
        [Tooltip("Fits the title and one row of up to five cards.")]
        public Vector2 SelectSize = new Vector2(1440f, 700f);
        [Tooltip("Along the instrument's forward from the head (m).")]
        public float SelectDistance = 1.5f;
        public float SelectHeight = 0.05f;
        [Tooltip("A world card (mockup \"World select\").")]
        public Vector2 TileSize = new Vector2(268f, 430f);
        public float TileGap = 22f;

        [Header("Pause and Options (UI-05, UI-06)")]
        public Vector2 PauseSize = new Vector2(560f, 620f);
        [Tooltip("The Controls panel to the right of the pause menu.")]
        public Vector2 ControlsSize = new Vector2(380f, 620f);
        public float PauseGap = 24f;
        public float PauseDistance = 1.2f;
        [Tooltip("Center this far below eye height (m).")]
        public float PauseHeightBelowEye = 0.15f;
        public Vector2 OptionsSize = new Vector2(1240f, 760f);

        [Header("Controls (UI-11)")]
        public Vector2 ToggleSize = new Vector2(76f, 44f);
        public float ToggleKnob = 31f;
        [Tooltip("Gap between the knob and the track's end.")]
        public float ToggleInset = 5f;

        [Header("Notices (UI-07)")]
        public float NoticeDistance = 1.5f;
        public float NoticeBelowEye = 0.30f;
        public float NoticeSeconds = 1.5f;
        public float NoticeFadeSeconds = 0.2f;
        public Vector2 NoticeSize = new Vector2(480f, 72f);
        public float NoticeFontSize = 28f;

        [Header("Title card (UI-09)")]
        [Tooltip("Distance ahead of the player (m).")]
        public float TitleCardDistance = 1.8f;
        [Tooltip("Height above eye height (m).")]
        public float TitleCardAboveEye = 0.3f;
        [Tooltip("Canvas units: 96 = 120 mm.")]
        public float TitleCardFontSize = 96f;
        public float TitleCardHoldSeconds = 2.0f;
        public float TitleCardFadeSeconds = 0.3f;

        [Header("RESONADOR (UI-12)")]
        public Vector2 ResonadorSize = new Vector2(560f, 360f);
        [Tooltip("m per canvas unit: 560 units = 420 mm.")]
        public float ResonadorScale = 0.00075f;
        [Tooltip("Beside the instrument's end (SidePanelPose): from the frame's end to the panel's nearest possible edge (m). It follows the size and slide and turns to face the player.")]
        public float ResonadorEndGap = 0.06f;
        [Tooltip("Center height above the naturals' top (m).")]
        public float ResonadorHeight = 0.10f;
        [Tooltip("Center along the bars, from the naturals' front edge (m).")]
        public float ResonadorDepth = 0.40f;
        [Tooltip("Tilted back (degrees).")]
        public float ResonadorTilt = 20f;
        public float ResonadorRefreshHz = 30f;

        [Header("Looper console (UI-08)")]
        public Vector2 LooperSize = new Vector2(560f, 360f);
        [Tooltip("m per canvas unit: 560 units = 520 mm, so a 54-unit target is 50 mm.")]
        public float LooperScale = 0.000929f;
        [Tooltip("The RESONADOR's mirror on the dominant side (SidePanelPose): from the frame's end to the console's nearest possible edge (m).")]
        public float LooperEndGap = 0.06f;
        [Tooltip("Center height above the naturals' top (m).")]
        public float LooperHeight = 0.10f;
        [Tooltip("Center along the bars, from the naturals' front edge (m).")]
        public float LooperDepth = 0.40f;
        [Tooltip("Tilted back (degrees).")]
        public float LooperTilt = 20f;
        [Tooltip("A note's dash on a lane (canvas units).")]
        public float LooperDashWidth = 8f;
        [Tooltip("The smallest poke and ray target on the console (canvas units; 54 × LooperScale = 50 mm, UI-01).")]
        public float ConsoleMinButtonUnits = 54f;
    }
}
