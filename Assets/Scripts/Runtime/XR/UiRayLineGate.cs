using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// XR-13: each controller's UI ray line shows only while it points at UI. XRI 3.4's CurveVisualController has no such
    /// setting, so this switches the visual and its LineRenderer on and off from
    /// <see cref="NearFarInteractor.TryGetCurveEndPoint"/>. The ray itself keeps working (strikes stay active too).
    /// </summary>
    public sealed class UiRayLineGate : MonoBehaviour
    {
        [SerializeField] NearFarInteractor[] _interactors = Array.Empty<NearFarInteractor>();
        [SerializeField] CurveVisualController[] _visuals = Array.Empty<CurveVisualController>();
        [SerializeField] LineRenderer[] _lines = Array.Empty<LineRenderer>();

        bool[] _shown;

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
                NearFarInteractor interactor = _interactors[i];
                bool show = interactor.isActiveAndEnabled && interactor.TryGetCurveEndPoint(out _) == EndPointType.UI;
                if (show != _shown[i]) Apply(i, show);
            }
        }

        void Apply(int index, bool show)
        {
            _shown[index] = show;
            _visuals[index].enabled = show;
            _lines[index].enabled = show;
        }
    }
}
