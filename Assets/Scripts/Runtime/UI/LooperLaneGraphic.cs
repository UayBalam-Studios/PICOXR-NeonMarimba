using System;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// One console lane (UI-08, mockup "Looper console"): its face and outline (dashed while empty, Low while recording)
    /// and a dash per note in the note's colour (GM-12), placed by <see cref="LooperLane"/>. One mesh, rebuilt only when
    /// the view shows a different layer, look or note count; the playhead and recording fill are separate images.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LooperLaneGraphic : MaskableGraphic
    {
        const float Border = 1f;
        const float OutlineDash = 4f;
        const float OutlineGap = 3f;

        [SerializeField] UITheme _theme;
        [Tooltip("A note's dash (canvas units, UIConfig.LooperDashWidth).")]
        [SerializeField] float _dashWidth = 8f;
        [SerializeField] float _dashHeight = 6f;

        float[] _xs = Array.Empty<float>();
        Color[] _colors = Array.Empty<Color>();
        int _count;
        LaneLook _look;

        public LaneLook Look => _look;

        public int DashCount => _count;

        /// <summary>Preallocates room for <paramref name="capacity"/> notes (LooperConfig.MaxEventsPerLayer).</summary>
        public void Init(int capacity)
        {
            _xs = new float[capacity];
            _colors = new Color[capacity];
        }

        /// <summary>Draws <paramref name="layer"/> (null or Empty: no dashes) over <paramref name="span"/> seconds.</summary>
        public void Show(LaneLook look, LoopLayer layer, double span)
        {
            _look = look;
            _count = 0;
            if (layer != null && look != LaneLook.Empty)
            {
                _count = LooperLane.Layout(layer, span, rectTransform.rect.width, _dashWidth, _xs);
                for (int i = 0; i < _count; i++) _colors[i] = PitchColorMap.NoteColor(layer.Midi(i));
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_theme == null) return;

            Rect r = rectTransform.rect;
            UITheme t = _theme;
            if (_look == LaneLook.Filled) Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, UITheme.Fade(t.Presence, t.LaneFillAlpha));

            float dashBottom = r.yMin + (r.height - _dashHeight) * 0.5f;
            for (int i = 0; i < _count; i++)
            {
                float x = r.xMin + _xs[i];
                Quad(vh, x, dashBottom, Mathf.Min(x + _dashWidth, r.xMax), dashBottom + _dashHeight, _colors[i]);
            }

            switch (_look)
            {
                case LaneLook.Filled:
                    Outline(vh, r, UITheme.Fade(t.Presence, t.LaneLineAlpha), false);
                    break;
                case LaneLook.Recording:
                    Outline(vh, r, UITheme.Fade(t.Low, t.LaneRecLineAlpha), false);
                    break;
                default:
                    Outline(vh, r, UITheme.Fade(t.Presence, t.LaneEmptyLineAlpha), true);
                    break;
            }
        }

        static void Outline(VertexHelper vh, Rect r, Color color, bool dashed)
        {
            Edge(vh, r.xMin, r.yMax - Border, r.xMax, true, color, dashed); // top
            Edge(vh, r.xMin, r.yMin, r.xMax, true, color, dashed); // bottom
            Edge(vh, r.xMin, r.yMin + Border, r.yMax - Border, false, color, dashed); // left
            Edge(vh, r.xMax - Border, r.yMin + Border, r.yMax - Border, false, color, dashed); // right
        }

        /// <summary>A 1-unit edge from <paramref name="from"/> to <paramref name="to"/> along x (horizontal) or y, solid or dashed.</summary>
        static void Edge(VertexHelper vh, float x, float y, float to, bool horizontal, Color color, bool dashed)
        {
            float from = horizontal ? x : y;
            float step = dashed ? OutlineDash + OutlineGap : to - from;
            for (float a = from; a < to - 0.01f; a += step)
            {
                float b = dashed ? Mathf.Min(a + OutlineDash, to) : to;
                if (horizontal) Quad(vh, a, y, b, y + Border, color);
                else Quad(vh, x, a, x + Border, b, color);
            }
        }

        static void Quad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 color)
        {
            int i = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector3(x0, y0);
            vh.AddVert(v);
            v.position = new Vector3(x0, y1);
            vh.AddVert(v);
            v.position = new Vector3(x1, y1);
            vh.AddVert(v);
            v.position = new Vector3(x1, y0);
            vh.AddVert(v);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
