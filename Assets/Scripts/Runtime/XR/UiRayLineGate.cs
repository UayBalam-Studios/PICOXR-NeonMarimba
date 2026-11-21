using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// XR-13: each controller's UI ray line shows only while it points at UI. XRI 3.4's CurveVisualController has no such
    /// setting, so this switches the visual and its LineRenderer on and off from
    /// <see cref="NearFarInteractor.TryGetCurveEndPoint"/>. The ray itself keeps working (strikes stay active too).
    /// UI-15: while a menu on the Menu layer shows (the pause menu, Options, Songs; <see cref="SetMenuRays"/>, from the
    /// PanelRouter), every ray shows whether or not it points at a menu, rests at the menu's reach when it doesn't, and
    /// is drawn on the Menu layer with its controller and mallet, so the menu camera draws them over the menu instead of
    /// the menu covering them. Each far caster also takes the Menu layer: XRI's UI raycast skips graphics on layers
    /// outside its mask. Registered, so the height setup can tell a trigger pull aimed at UI from one that places the
    /// marimba (UI-03).
    /// </summary>
    public sealed class UiRayLineGate : MonoBehaviour
    {
        [SerializeField] NearFarInteractor[] _interactors = Array.Empty<NearFarInteractor>();
        [SerializeField] CurveVisualController[] _visuals = Array.Empty<CurveVisualController>();
        [SerializeField] LineRenderer[] _lines = Array.Empty<LineRenderer>();

        bool[] _shown;
        float[] _restingLength;
        Renderer[] _hands = Array.Empty<Renderer>();
        int[] _handLayers = Array.Empty<int>();
        int _menuLayer = -1;

        /// <summary>The layer the rays are drawn on while a menu shows, or −1 (gated, on their own layers).</summary>
        public int MenuLayer => _menuLayer;

        void Awake()
        {
            int count = _interactors.Length;
            _shown = new bool[count];
            _restingLength = new float[count];
            var hands = new List<Renderer>();
            var found = new List<Renderer>();
            for (int i = 0; i < count; i++)
            {
                _shown[i] = true;
                _restingLength[i] = _visuals[i].restingVisualLineLength;

                // The controller under which the interactor sits: its model, its mallet and the ray line itself.
                Transform controller = _interactors[i].transform.parent != null ? _interactors[i].transform.parent : _interactors[i].transform;
                controller.GetComponentsInChildren(true, found);
                foreach (Renderer r in found)
                {
                    if (!hands.Contains(r)) hands.Add(r);
                }
            }

            _hands = hands.ToArray();
            _handLayers = new int[_hands.Length];
            for (int k = 0; k < _hands.Length; k++) _handLayers[k] = _hands[k].gameObject.layer;
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<UiRayLineGate>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out UiRayLineGate current) && current == this)
            {
                GameServices.Registry.Unregister<UiRayLineGate>();
            }
        }

        void Start()
        {
            for (int i = 0; i < _interactors.Length; i++)
            {
                if (_menuLayer < 0) Apply(i, false);
            }
        }

        void Update()
        {
            for (int i = 0; i < _interactors.Length; i++)
            {
                bool show = _menuLayer >= 0 ? _interactors[i].isActiveAndEnabled : PointsAtUi(_interactors[i]);
                if (show != _shown[i]) Apply(i, show);
            }
        }

        /// <summary>True while the <paramref name="hand"/> controller's ray ends on a UI target.</summary>
        public bool IsOnUi(InteractorHandedness hand)
        {
            foreach (NearFarInteractor interactor in _interactors)
            {
                if (interactor.handedness == hand && PointsAtUi(interactor)) return true;
            }

            return false;
        }

        /// <summary>
        /// UI-15: <paramref name="overMenus"/> while the pause menu, Options or Songs shows on <paramref name="menuLayer"/>
        /// (the menu camera's): every ray shows, resting at <paramref name="restingLength"/> when it points at nothing, and
        /// the rays, controllers and mallets are drawn on that layer; each far caster's mask takes it. Otherwise the rays are
        /// gated again and everything goes back to its own layer. Allocation-free.
        /// </summary>
        public void SetMenuRays(bool overMenus, int menuLayer, float restingLength)
        {
            int layer = overMenus && menuLayer >= 0 && menuLayer < 32 ? menuLayer : -1;
            if (layer == _menuLayer) return;

            _menuLayer = layer;
            for (int i = 0; i < _interactors.Length; i++)
            {
                _visuals[i].restingVisualLineLength = layer >= 0 ? restingLength : _restingLength[i];
                if (layer >= 0 && _interactors[i].farInteractionCaster is CurveInteractionCaster caster)
                {
                    caster.raycastMask |= 1 << layer; // already in the scene (SetupMenuRay); kept so a menu is never out of reach
                }
            }

            for (int k = 0; k < _hands.Length; k++)
            {
                if (_hands[k] != null) _hands[k].gameObject.layer = layer >= 0 ? layer : _handLayers[k];
            }

            for (int i = 0; i < _interactors.Length; i++)
            {
                bool show = layer >= 0 ? _interactors[i].isActiveAndEnabled : PointsAtUi(_interactors[i]);
                Apply(i, show);
            }
        }

        static bool PointsAtUi(NearFarInteractor interactor) =>
            interactor.isActiveAndEnabled && interactor.TryGetCurveEndPoint(out _) == EndPointType.UI;

        void Apply(int index, bool show)
        {
            _shown[index] = show;
            _visuals[index].enabled = show;
            _lines[index].enabled = show;
        }
    }
}
