using System;

namespace UayBalam.NeonMarimba.XR
{
    [Flags]
    public enum PauseReason
    {
        None = 0,
        FocusLost = 1 << 0,
        HmdRemoved = 1 << 1,
        UserMenu = 1 << 2,
    }

    /// <summary>
    /// Pause state (XR-09). Losing focus or removing the HMD also adds UserMenu, so the pause UI stays until the
    /// player resumes; Resume() succeeds only once FocusLost and HmdRemoved are both clear.
    /// </summary>
    public sealed class SessionState
    {
        const PauseReason Blocking = PauseReason.FocusLost | PauseReason.HmdRemoved;

        /// <summary>Raised once per change of <see cref="Reasons"/>, with the old and new reasons.</summary>
        public event Action<PauseReason, PauseReason> Changed;

        /// <summary>The player opened the pause menu with the Menu button (UI-16's count, the tour's Menu step).</summary>
        public event Action MenuPressed;

        public PauseReason Reasons { get; private set; }

        public bool IsPaused => Reasons != PauseReason.None;

        public void SetFocusLost(bool lost) => SetBlocking(PauseReason.FocusLost, lost);

        public void SetHmdRemoved(bool removed) => SetBlocking(PauseReason.HmdRemoved, removed);

        /// <summary>
        /// Left Menu: pauses, or resumes through <see cref="Resume"/> when the menu pause is already up. True when it opened
        /// the menu (then <see cref="MenuPressed"/> is raised).
        /// </summary>
        public bool ToggleUserMenu()
        {
            if ((Reasons & PauseReason.UserMenu) != 0)
            {
                Resume();
                return false;
            }

            OpenUserMenu();
            MenuPressed?.Invoke();
            return true;
        }

        /// <summary>Pauses into the menu; does nothing when the menu pause is already up (UI-05: the menu at launch).</summary>
        public void OpenUserMenu()
        {
            if ((Reasons & PauseReason.UserMenu) == 0) Apply(Reasons | PauseReason.UserMenu);
        }

        /// <summary>Clears the menu pause. Returns false while focus is lost or the HMD is off.</summary>
        public bool Resume()
        {
            if ((Reasons & Blocking) != 0) return false;

            Apply(PauseReason.None);
            return true;
        }

        void SetBlocking(PauseReason reason, bool active)
        {
            if (active) Apply(Reasons | reason | PauseReason.UserMenu);
            else Apply(Reasons & ~reason);
        }

        void Apply(PauseReason next)
        {
            if (next == Reasons) return;

            PauseReason previous = Reasons;
            Reasons = next;
            Changed?.Invoke(previous, next);
        }
    }
}
