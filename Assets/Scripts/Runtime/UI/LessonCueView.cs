using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The lesson cue (UI-14): an 84 × 66-unit chip, its pointer included — the next note's name on Void with a line and a
    /// pointer in its colour — floating CueHeight over the next bar, gliding to each next one at CueFollowRate and turned to
    /// the player (yaw only). A note played several times in a row shows "×3" in the chip's corner, counting down; every
    /// right strike pops the chip (<see cref="Pop"/>), so a strike that counted is seen even when the next note is the same
    /// bar. Ray-transparent (no raycaster). Driven every frame by the LessonService or the WarmupService.
    /// </summary>
    public sealed class LessonCueView : MonoBehaviour
    {
        [SerializeField] UIConfig _config;
        [Tooltip("The bars the chip floats over; wired in Bootstrap.")]
        [SerializeField, OptionalReference] InstrumentView _instrument;
        [SerializeField] Canvas _canvas;
        [SerializeField, RuntimeText] TMP_Text _name;
        [SerializeField] Image _line;
        [SerializeField] Image _pointer;
        [Tooltip("\"×3\": the strikes left on this bar in a row.")]
        [SerializeField, OptionalReference, RuntimeText] TMP_Text _repeat;

        Transform _camera;
        int _shownMidi = -1;
        int _shownRepeats = -1;
        bool _visible;
        bool _placed;
        float _pop;

        /// <summary>A right strike: the chip grows by CuePopScale and settles back.</summary>
        public void Pop() => _pop = 1f;

        void Awake()
        {
            _canvas.enabled = false;
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _camera = origin.Camera.transform;
        }

        public void Hide()
        {
            if (!_visible) return;

            _visible = false;
            _placed = false;
            _canvas.enabled = false;
            _shownMidi = -1;
            _shownRepeats = -1;
            _pop = 0f;
            transform.localScale = Vector3.one;
        }

        /// <summary>
        /// Floats the chip over the bar of <paramref name="midi"/>, named <paramref name="label"/> (hidden when the bar isn't
        /// on the marimba), with "×<paramref name="repeats"/>" when the bar takes more than one strike in a row. Call every
        /// frame while a cue shows.
        /// </summary>
        public void Show(int midi, string label, int repeats, float dt)
        {
            InstrumentLayout layout = _instrument != null ? _instrument.Layout : null;
            int index = layout != null ? layout.IndexOfMidi(midi) : -1;
            if (index < 0 || !_instrument.IsVisible)
            {
                Hide();
                return;
            }

            if (midi != _shownMidi)
            {
                _shownMidi = midi;
                _name.SetText(label);
                Color color = Reactive.PitchColorMap.NoteColor(midi);
                _line.color = color;
                _pointer.color = color;
            }

            if (_repeat != null && repeats != _shownRepeats)
            {
                _shownRepeats = repeats;
                if (repeats > 1) _repeat.SetText("×{0:0}", repeats);
                else _repeat.SetText(string.Empty);
            }

            _pop *= Mathf.Exp(-dt / Mathf.Max(0.001f, _config.CuePopSeconds));
            transform.localScale = Vector3.one * (1f + _config.CuePopScale * _pop);

            // The pointer's tip is the canvas's bottom edge.
            float half = _config.CueSize.y * 0.5f * _config.CanvasScale;
            Vector3 target = _instrument.transform.TransformPoint(layout[index].CenterLocal) + Vector3.up * (_config.CueHeight + half);
            Vector3 position = _placed ? Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-_config.CueFollowRate * dt)) : target;
            Quaternion rotation = transform.rotation;
            if (_camera != null)
            {
                Vector3 away = position - _camera.position;
                away.y = 0f;
                if (away.sqrMagnitude > 1e-6f) rotation = Quaternion.LookRotation(away.normalized, Vector3.up); // the canvas faces −z
            }

            transform.SetPositionAndRotation(position, rotation);
            _placed = true;
            if (_visible) return;

            _visible = true;
            _canvas.enabled = true;
        }
    }
}
