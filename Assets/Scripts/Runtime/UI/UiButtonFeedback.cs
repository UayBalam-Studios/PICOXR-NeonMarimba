using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Button press feedback (AUD-05, XR-11): PH_UiPress on a 2D source that ignores listener pause, at the Master
    /// volume, and the UiPress haptic on the hand that pressed (from the XRI pointer's interactor). Registered in the
    /// service registry for every UiButton.
    /// </summary>
    public sealed class UiButtonFeedback : MonoBehaviour
    {
        [SerializeField] AudioSource _source;
        [SerializeField] AudioClip _press;
        [SerializeField] FeedbackConfig _feedback;

        HapticsService _haptics;
        SettingsModel _settings;

        void OnEnable()
        {
            GameServices.Registry.Unregister<UiButtonFeedback>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out UiButtonFeedback current) && current == this)
            {
                GameServices.Registry.Unregister<UiButtonFeedback>();
            }
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _haptics);
            GameServices.Registry.TryGet(out _settings);
        }

        public void Press(PointerEventData eventData)
        {
            float volume = _settings != null ? AudioGain.StepGain(_settings.MasterStep) : 1f;
            _source.PlayOneShot(_press, volume);
            if (_haptics != null && TryGetHand(eventData, out Hand hand)) _haptics.Play(_feedback.UiPress, hand);
        }

        bool TryGetHand(PointerEventData eventData, out Hand hand)
        {
            hand = Hand.Right;
            if (!(eventData is TrackedDeviceEventData tracked) || !(tracked.interactor is IXRInteractor interactor)) return false;

            switch (interactor.handedness)
            {
                case InteractorHandedness.Left:
                    hand = Hand.Left;
                    return true;
                case InteractorHandedness.Right:
                    hand = Hand.Right;
                    return true;
                default:
                    return _haptics.TryGetHand(interactor.transform, out hand);
            }
        }
    }
}
