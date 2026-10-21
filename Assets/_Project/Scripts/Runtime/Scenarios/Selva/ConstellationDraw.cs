using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// The Selva Neón Surge set piece (GM-23): at each SurgeStarted the jaguar constellation draws itself above the
    /// temple over 2 s by growing the LineRenderer's positionCount, its moving tip sliding along the current segment.
    /// Brightness (alpha = Surge envelope, KeyColor) comes from the materials. Points are computed once at Awake.
    /// </summary>
    public sealed class ConstellationDraw : SurgeSetPiece
    {
        [SerializeField] LineRenderer _line;

        Vector3[] _points;
        float _elapsed;

        void Awake()
        {
            _points = SelvaLayout.ConstellationPoints();
            _line.useWorldSpace = true;
            _line.positionCount = 0;
        }

        protected override void Start()
        {
            base.Start();
            if (Globals != null) Globals.Surge.SurgeStarted += OnSurgeStarted;
        }

        void OnDestroy()
        {
            if (Globals != null) Globals.Surge.SurgeStarted -= OnSurgeStarted;
        }

        void OnSurgeStarted()
        {
            _elapsed = 0f;
            _line.positionCount = 0;
        }

        protected override void OnEnvelope(float envelope)
        {
            _elapsed += Time.unscaledDeltaTime;
            int last = _points.Length - 1;
            float drawn = Mathf.Clamp01(_elapsed / SelvaLayout.ConstellationDrawSeconds) * last;
            int whole = Mathf.Min(Mathf.FloorToInt(drawn), last);
            int count = Mathf.Min(whole + 2, _points.Length);

            if (count != _line.positionCount)
            {
                _line.positionCount = count;
                for (int i = 0; i < count - 1; i++) _line.SetPosition(i, _points[i]);
            }

            Vector3 tip = whole < last ? Vector3.Lerp(_points[whole], _points[whole + 1], drawn - whole) : _points[last];
            _line.SetPosition(count - 1, tip);
        }
    }
}
