using System;
using UayBalam.NeonMarimba.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// XR-13: each controller's UI ray line shows only while it points at UI. XRI 3.4's CurveVisualController has no such
    /// setting, so this switches the visual and its LineRenderer on and off from
    /// <see cref="NearFarInteractor.TryGetCurveEndPoint"/>. The ray itself keeps working (strikes stay active too).
    /// Registered, so the height setup can tell a trigger pull aimed at UI from one that places the marimba (UI-03).
    /// </summary>
    public sealed class UiRayLineGate : MonoBehaviour
    {
        [SerializeField] NearFarInteractor[] _interactors = Array.Empty<NearFarInteractor>();
        [SerializeField] CurveVisualController[] _visuals = Array.Empty<CurveVisualController>();
        [SerializeField] LineRenderer[] _lines = Array.Empty<LineRenderer>();

        bool[] _shown;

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
            _shown = new bool[_interactors.Length];
            for (int i = 0; i < _interactors.Length; i++)
            {
                _shown[i] = true;
                Apply(i, false);
            }
        }

        void Update()
        {
            for (int i = 0; i < _interactors.Length; i++)
            {
                bool show = PointsAtUi(_interactors[i]);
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
