using UayBalam.NeonMarimba.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Base of every menu panel (UI-01): a world-space canvas (1 unit = 1 mockup px) under a root that PanelRouter places
    /// yaw-only in front of the player. Shown and hidden through the canvas, its raycaster and canvas group, never by
    /// deactivating the object. The canvas's event camera is the XR Origin's camera, from the registry.
    /// </summary>
    public abstract class PanelView : MonoBehaviour
    {
        [SerializeField] Canvas _canvas;
        [SerializeField] TrackedDeviceGraphicRaycaster _raycaster;
        [SerializeField] CanvasGroup _group;

        public bool IsVisible { get; private set; }

        protected virtual void Awake()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _canvas.worldCamera = origin.Camera;
            SetVisible(false);
        }

        /// <summary>Places the panel and shows it (OnShown runs only when it wasn't visible).</summary>
        public void Show(Pose pose)
        {
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            if (IsVisible) return;

            SetVisible(true);
            OnShown();
        }

        public void Hide()
        {
            if (!IsVisible) return;

            SetVisible(false);
            OnHidden();
        }

        protected virtual void OnShown()
        {
        }

        protected virtual void OnHidden()
        {
        }

        void SetVisible(bool visible)
        {
            IsVisible = visible;
            _canvas.enabled = visible;
            _raycaster.enabled = visible;
            _group.interactable = visible;
            _group.blocksRaycasts = visible;
        }
    }
}
