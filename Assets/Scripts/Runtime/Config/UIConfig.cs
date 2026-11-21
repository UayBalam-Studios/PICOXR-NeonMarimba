using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// UI layout and timing (UI-01 – UI-17): the canvas scale, panel sizes (canvas units) and poses (m), how the menus follow
    /// the view, notices, the title card, the RESONADOR, the lessons, the menu hint and the tour card. 1 canvas unit = 1
    /// mockup px = CanvasScale m (1.25 mm), so the panels are built from the mockups' numbers and the smallest menu buttons
    /// (64 px) are 80 mm. Colours, shapes and type live in UITheme.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/UI Config", fileName = "UIConfig")]
    public sealed class UIConfig : ScriptableObject
    {
        /// <summary>
        /// The layout the asset's values belong to; SetupPhase8 resets older assets to the defaults. 5: the RESONADOR and
        /// the looper console beside the player, at the UI-01 scale. 6: the pause menu lowered (UI-05). 7: the looper console
        /// a row taller for its BEAT row (GM-34). 8: the menus at eye level, following the view (UI-15), the menu hint
        /// (UI-16), the tour card (UI-17) and the cue's pop.
        /// </summary>
        public const int CurrentVersion = 8;

        [Tooltip("Setup migration marker (CurrentVersion).")]
        public int Version;

        [Header("Canvas (UI-01)")]
        [Tooltip("World-space canvas scale (m per canvas unit): 1 unit = 1 mockup px = 1.25 mm.")]
        public float CanvasScale = 0.00125f;
        public float MinButtonSizeMm = 80f;
        [Tooltip("The XRPokeInteractors' poke depth (UI-08, XR-13): how far past a button the mallet tip still presses it.")]
        public float PokeDepthMm = 10f;

        [Header("Menus follow the view (UI-15)")]
        [Tooltip("The safety notice, the height setup, the pause menu, Options and Songs are centered this far below the eyes (m): at the player's eye level, whatever their height, seated or standing.")]
        public float MenuCenterBelowEye = 0.05f;
        [Tooltip("A shown menu stays still while it's read, until the head turns this far from it (degrees)...")]
        public float MenuFollowYaw = 25f;
        [Tooltip("...or the eyes rise or drop this far (m: sitting down, standing up)...")]
        public float MenuFollowHeight = 0.12f;
        [Tooltip("...or the player steps this far closer or away (m).")]
        public float MenuFollowDistance = 0.30f;
        [Tooltip("Then it glides back in front at this rate (1/s)...")]
        public float MenuFollowRate = 4f;
        [Tooltip("...until it's within this many degrees, metres up or down and metres closer or away of its place.")]
        public float MenuSettleYaw = 2f;
        public float MenuSettleHeight = 0.015f;
        public float MenuSettleDistance = 0.02f;
        [Tooltip("While the pause menu, Options or Songs shows, both rays show (over the menu) and reach this far when they point at nothing (m; the menus are PauseDistance away).")]
        public float MenuRayLength = 1.0f;

        [Header("Safety notice (UI-02)")]
        public Vector2 SafetySize = new Vector2(920f, 700f);
        public float SafetyDistance = 1.4f;

        [Header("Height setup (UI-03)")]
        public Vector2 HeightSetupSize = new Vector2(800f, 300f);
        public float HeightSetupDistance = 1.4f;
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
        public Vector2 PauseSize = new Vector2(560f, 704f);
        [Tooltip("The Controls panel to the right of the pause menu.")]
        public Vector2 ControlsSize = new Vector2(380f, 704f);
        public float PauseGap = 24f;
        [Tooltip("Options and Songs share the pause menu's pose (UI-15: at eye level, following the view, drawn over the world).")]
        public float PauseDistance = 1.2f;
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
        [Tooltip("m per canvas unit, UI-01's: 560 units = 700 mm.")]
        public float ResonadorScale = 0.00125f;
        [Tooltip("Beside the player on the non-dominant side, the looper console's mirror (SidePanelPose.BesidePlayer): from where they stand to the panel's center, horizontally (m).")]
        public float ResonadorRadius = 0.75f;
        [Tooltip("The panel's nearest point stays this far from the naturals' front edge, toward the player (m); the front fascia's lip reaches 0.03.")]
        public float ResonadorFrontClear = 0.08f;
        [Tooltip("Center height above the naturals' top (m): like a monitor over the marimba, so it follows the play height.")]
        public float ResonadorHeight = 0.40f;
        [Tooltip("Tilted back (degrees).")]
        public float ResonadorTilt = 20f;
        public float ResonadorRefreshHz = 30f;

        [Header("Looper console (UI-08)")]
        [Tooltip("560 × 430 units (700 × 537.5 mm); 360 tall before GM-34's BEAT row.")]
        public Vector2 LooperSize = new Vector2(560f, 430f);
        [Tooltip("m per canvas unit, UI-01's: 560 units = 700 mm, so a 54-unit target is 67.5 mm.")]
        public float LooperScale = 0.00125f;
        [Tooltip("Beside the player on the dominant side (SidePanelPose.BesidePlayer): from where they stand to the console's center, horizontally (m). Straight out to the side, so they turn to it.")]
        public float LooperRadius = 0.75f;
        [Tooltip("The console's nearest point stays this far from the naturals' front edge, toward the player (m); the front fascia's lip reaches 0.03. A closer marimba swings the console back past 90°.")]
        public float LooperFrontClear = 0.08f;
        [Tooltip("Center height above the naturals' top (m): like a monitor over the marimba, so it follows the play height. MarimbaVisualConfig.StandHeight stays 0.015 below it.")]
        public float LooperHeight = 0.40f;
        [Tooltip("Tilted back (degrees).")]
        public float LooperTilt = 20f;
        [Tooltip("A note's dash on a lane (canvas units).")]
        public float LooperDashWidth = 8f;
        [Tooltip("The smallest poke and ray target on the console (canvas units; 54 × LooperScale = 67.5 mm, at least UI-01's 50 mm).")]
        public float ConsoleMinButtonUnits = 54f;

        [Header("Songs (UI-13)")]
        [Tooltip("Replaces the pause menu at its pose, as Options does.")]
        public Vector2 SongsSize = new Vector2(1040f, 760f);

        [Header("Lesson stand and cue (UI-14)")]
        [Tooltip("The stand: canvas units at CanvasScale (600 × 300 = 750 × 375 mm).")]
        public Vector2 LessonStandSize = new Vector2(600f, 300f);
        [Tooltip("Past the bars' far edge, centred on the player, like a music stand (m).")]
        public float LessonStandBeyond = 0.12f;
        [Tooltip("Its center above the naturals' top (m).")]
        public float LessonStandHeight = 0.42f;
        [Tooltip("Tilted back (degrees).")]
        public float LessonStandTilt = 12f;
        [Tooltip("The cue chip, its pointer included (canvas units at CanvasScale).")]
        public Vector2 CueSize = new Vector2(84f, 66f);
        [Tooltip("The chip's pointer tip this far over the next bar's top (m).")]
        public float CueHeight = 0.09f;
        [Tooltip("How fast the chip glides to the next bar (1/s).")]
        public float CueFollowRate = 14f;
        [Tooltip("A right strike pops the chip: it grows by this fraction and settles back...")]
        public float CuePopScale = 0.35f;
        [Tooltip("...with this time constant (s).")]
        public float CuePopSeconds = 0.09f;

        [Header("Menu hint (UI-16)")]
        [Tooltip("The tag over the left controller: canvas units at MenuHintScale (300 × 52 at 0.0005 = 150 × 26 mm).")]
        public Vector2 MenuHintSize = new Vector2(300f, 52f);
        public float MenuHintScale = 0.0005f;
        [Tooltip("Its center above the left controller (m).")]
        public float MenuHintAbove = 0.085f;
        [Tooltip("It shows until the player has opened the pause menu with the Menu button this many times.")]
        public int MenuHintOpens = 3;
        [Tooltip("While the tour asks for the menu it breathes at this rate (Hz).")]
        public float MenuHintPulseHz = 1.2f;

        [Header("Tour card (UI-17)")]
        [Tooltip("Under the pause menu, Options or Songs while the tour runs (canvas units at CanvasScale).")]
        public Vector2 TourCardSize = new Vector2(920f, 150f);
        [Tooltip("Between the menu's bottom edge and the card's top edge (canvas units).")]
        public float TourCardGap = 20f;
    }
}
