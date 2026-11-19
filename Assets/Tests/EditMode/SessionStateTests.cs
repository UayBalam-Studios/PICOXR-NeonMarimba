using NUnit.Framework;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    public class SessionStateTests
    {
        [Test]
        public void HmdRemoved_ThenCleared_StillPausedUntilResume()
        {
            var state = new SessionState();

            state.SetHmdRemoved(true);
            state.SetHmdRemoved(false);

            Assert.IsTrue(state.IsPaused);
            Assert.AreEqual(PauseReason.UserMenu, state.Reasons);
            Assert.IsTrue(state.Resume());
            Assert.IsFalse(state.IsPaused);
        }

        [Test]
        public void Resume_WhileFocusLost_ReturnsFalse()
        {
            var state = new SessionState();
            state.SetFocusLost(true);

            Assert.IsFalse(state.Resume());
            Assert.IsTrue(state.IsPaused);
            Assert.AreEqual(PauseReason.FocusLost | PauseReason.UserMenu, state.Reasons);
        }

        [Test]
        public void MenuToggle_PausesAndResumes()
        {
            var state = new SessionState();

            state.ToggleUserMenu();
            Assert.AreEqual(PauseReason.UserMenu, state.Reasons);

            state.ToggleUserMenu();
            Assert.IsFalse(state.IsPaused);
        }

        [Test]
        public void Changed_RaisedOncePerTransition()
        {
            var state = new SessionState();
            int raised = 0;
            state.Changed += (previous, next) => raised++;

            state.SetFocusLost(true);   // None -> FocusLost|UserMenu
            state.SetFocusLost(true);   // no change
            state.SetFocusLost(false);  // -> UserMenu
            state.Resume();             // -> None
            state.Resume();             // no change

            Assert.AreEqual(3, raised);
        }

        [Test]
        public void OpenUserMenu_PausesOnce_AndNeverResumes()
        {
            var state = new SessionState();
            int raised = 0;
            state.Changed += (previous, next) => raised++;

            state.OpenUserMenu();
            state.OpenUserMenu();
            Assert.AreEqual(PauseReason.UserMenu, state.Reasons);
            Assert.AreEqual(1, raised);

            state.SetFocusLost(true);
            state.OpenUserMenu();
            Assert.AreEqual(PauseReason.FocusLost | PauseReason.UserMenu, state.Reasons, "already up behind the system menu");
            Assert.AreEqual(2, raised);
        }
    }
}
