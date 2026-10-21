using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// UI layout and timing (UI-01 – UI-11). Phase 4 adds the title card (UI-09); Phase 6 adds the panels and notices.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/UI Config", fileName = "UIConfig")]
    public sealed class UIConfig : ScriptableObject
    {
        [Header("Title card (UI-09)")]
        [Tooltip("Distance ahead of the player (m).")]
        public float TitleCardDistance = 1.8f;
        [Tooltip("Height above eye height (m).")]
        public float TitleCardAboveEye = 0.3f;
        public float TitleCardHoldSeconds = 2.0f;
        public float TitleCardFadeSeconds = 0.3f;

        [Header("Placeholder title card style (UITheme replaces it in Phase 6)")]
        public float TitleCardFontSize = 1.2f;
        public Color TitleCardColor = Color.white;
    }
}
