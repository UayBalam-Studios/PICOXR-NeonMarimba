using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// Applies the comfort rules to the XRI Starter rig (XR-01, XR-03, XR-04, XR-05): snap turn only on the right
    /// stick at SnapTurnDegrees; teleport, continuous move/turn, grab move, climb, jump and gravity off; near-far near
    /// casting off; seated Camera Offset height. Runs before the Starter components so they never start.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class ComfortApplier : MonoBehaviour
    {
        [SerializeField] ComfortConfig _comfort;
        [SerializeField] PlacementConfig _placement;
        [SerializeField] Transform _cameraOffset;
        [SerializeField] Transform _camera;
        [SerializeField] SnapTurnProvider _snapTurn;
        [SerializeField] ContinuousTurnProvider _continuousTurn;
        [SerializeField] NearFarInteractor[] _nearFarInteractors = new NearFarInteractor[0];

        [Tooltip("Locomotion providers and interactors that must never run: Move, Teleportation, Grab Move, Climb, " +
                 "Jump, Gravity, and both Teleport Interactors.")]
        [SerializeField] GameObject[] _disabledObjects = new GameObject[0];

        [Tooltip("Starter ControllerInputActionManagers: they re-enable teleport mode (showing the arc) whenever the " +
                 "stick is pushed forward, so they are switched off.")]
        [SerializeField] Behaviour[] _disabledBehaviours = new Behaviour[0];

        SettingsModel _settings;
        bool _seated;
        bool _seatedMeasured;
        float _seatedOffset;
        float _stableTime;

        public bool Seated => _seated;

        void Awake()
        {
            foreach (GameObject go in _disabledObjects)
            {
                if (go != null) go.SetActive(false);
            }

            foreach (Behaviour behaviour in _disabledBehaviours)
            {
                if (behaviour != null) behaviour.enabled = false;
            }

            if (_continuousTurn != null) _continuousTurn.enabled = false;

            if (_snapTurn != null)
            {
                _snapTurn.turnAmount = _comfort.SnapTurnDegrees;
                _snapTurn.enableTurnLeftRight = true;
                _snapTurn.enableTurnAround = false;
                _snapTurn.leftHandTurnInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused; // left stick moves the instrument
            }

            foreach (NearFarInteractor interactor in _nearFarInteractors)
            {
                if (interactor != null) interactor.enableNearCasting = false; // nothing is grabbable; keep the far UI ray
            }

            _seated = _comfort.SeatedModeDefault;
            if (!GameServices.Registry.TryGet(out _settings)) return;

            _seated = _settings.SeatedMode;
            _settings.Changed += OnSettingChanged;
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.SeatedMode) SetSeated(_settings.SeatedMode);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<ComfortApplier>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out ComfortApplier current) && current == this)
            {
                GameServices.Registry.Unregister<ComfortApplier>();
            }
        }

        void Update()
        {
            if (!_seated || _seatedMeasured) return;

            // Measure the seated eye height once tracking is up (same rule as the first-run instrument height).
            if (_camera.localPosition.y <= _placement.FirstHeightMinCameraY)
            {
                _stableTime = 0f;
                return;
            }

            _stableTime += Time.unscaledDeltaTime;
            if (_stableTime >= _placement.FirstHeightStableSeconds) ApplySeatedOffset();
        }

        void LateUpdate()
        {
            // XROrigin resets the Camera Offset height when it (re)initializes tracking; keep ours.
            Vector3 position = _cameraOffset.localPosition;
            if (Mathf.Abs(position.y - _seatedOffset) > 0.0001f)
            {
                position.y = _seatedOffset;
                _cameraOffset.localPosition = position;
            }
        }

        /// <summary>Seated mode on/off; measures on toggle (XR-05).</summary>
        public void SetSeated(bool seated)
        {
            _seated = seated;
            _seatedMeasured = false;
            _stableTime = 0f;
            ApplySeatedOffset();
        }

        /// <summary>Recomputes the Camera Offset height from the current camera height (toggle, recenter).</summary>
        public void ApplySeatedOffset()
        {
            float cameraFloorHeight = _camera.localPosition.y;
            _seatedOffset = SeatedHeightMath.CameraOffsetY(_seated, cameraFloorHeight, _comfort.SeatedTargetEyeHeight);
            if (_seated) _seatedMeasured = cameraFloorHeight > _placement.FirstHeightMinCameraY;
            Log.Info($"Seated {_seated}: Camera Offset Y {_seatedOffset:F3} m (camera floor height {cameraFloorHeight:F3} m).");
        }
    }
}
