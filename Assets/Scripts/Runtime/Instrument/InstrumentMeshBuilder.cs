using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UnityEngine;
using UnityEngine.Rendering;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Reusable mesh buffers. UV0 is the texture UV (the labels keep their atlas cell there); UV2 (TEXCOORD1) is
    /// (bar index or glow slot, channel), −1 = none; Uv3 (TEXCOORD2) is the emission range (idle, peak); Colors are
    /// (tint rgb, emission mask) for NM_Lit _NM_INLAY (GM-11b). Tangents, Uv3 and Colors are applied only when filled.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices;
        public readonly List<Vector3> Normals;
        public readonly List<Vector4> Tangents;
        public readonly List<Vector4> Uv0;
        public readonly List<Vector2> Uv2;
        public readonly List<Vector2> Uv3;
        public readonly List<Color> Colors;
        public readonly List<int> Triangles;

        public MeshData(int vertexCapacity = 1024)
        {
            Vertices = new List<Vector3>(vertexCapacity);
            Normals = new List<Vector3>(vertexCapacity);
            Tangents = new List<Vector4>(vertexCapacity);
            Uv0 = new List<Vector4>(vertexCapacity);
            Uv2 = new List<Vector2>(vertexCapacity);
            Uv3 = new List<Vector2>(vertexCapacity);
            Colors = new List<Color>(vertexCapacity);
            Triangles = new List<int>(vertexCapacity * 2);
        }

        public int TriangleCount => Triangles.Count / 3;

        public void Clear()
        {
            Vertices.Clear();
            Normals.Clear();
            Tangents.Clear();
            Uv0.Clear();
            Uv2.Clear();
            Uv3.Clear();
            Colors.Clear();
            Triangles.Clear();
        }

        /// <summary>Copies the buffers into <paramref name="mesh"/> (no managed allocations).</summary>
        public void ApplyTo(Mesh mesh)
        {
            mesh.Clear();
            int count = Vertices.Count;
            mesh.indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            if (Tangents.Count == count) mesh.SetTangents(Tangents);
            mesh.SetUVs(0, Uv0);
            mesh.SetUVs(1, Uv2);
            if (Uv3.Count == count) mesh.SetUVs(2, Uv3);
            if (Colors.Count == count) mesh.SetColors(Colors);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
        }
    }

    /// <summary>
    /// The frame's lines on a layout (GM-02, GM-11b), instrument space: the rails' ends, the front rail, the accidentals'
    /// back line (the back rail runs under it, the back board stands behind it).
    /// </summary>
    public readonly struct MarimbaFrame
    {
        public readonly float Left;
        public readonly float Right;
        public readonly float FrontRailZ;
        public readonly float RailY;
        public readonly float RailBottomY;
        public readonly float AccidentalTopY;
        readonly float _backAtFirst;
        readonly float _slope;
        readonly float _firstX;
        readonly float _railInset;
        readonly float _boardGap;

        MarimbaFrame(float left, float right, float frontRailZ, float railY, float railBottomY, float accidentalTopY,
            float backAtFirst, float slope, float firstX, float railInset, float boardGap)
        {
            Left = left;
            Right = right;
            FrontRailZ = frontRailZ;
            RailY = railY;
            RailBottomY = railBottomY;
            AccidentalTopY = accidentalTopY;
            _backAtFirst = backAtFirst;
            _slope = slope;
            _firstX = firstX;
            _railInset = railInset;
            _boardGap = boardGap;
        }

        /// <summary>The accidentals' back ends at x (a line through the lowest and highest).</summary>
        public float BackLineZ(float x) => _backAtFirst + (x - _firstX) * _slope;

        public float BackRailZ(float x) => BackLineZ(x) - _railInset;

        /// <summary>The back board's front face at x.</summary>
        public float BoardZ(float x) => BackLineZ(x) + _boardGap;

        /// <summary>Half the frame's length.</summary>
        public float HalfWidth => (Right - Left) * 0.5f;

        public static MarimbaFrame Of(InstrumentLayout layout, InstrumentConfig config, MarimbaVisualConfig visual)
        {
            BarSpec lowest = layout[0];
            BarSpec highest = layout[layout.BarCount - 1];
            float left = lowest.X - lowest.Width * 0.5f - config.FrameRailOverhang * 0.5f;
            float right = highest.X + highest.Width * 0.5f + config.FrameRailOverhang * 0.5f;

            int first = -1;
            int last = -1;
            for (int i = 0; i < layout.BarCount; i++)
            {
                if (layout[i].Row != BarRow.Accidental) continue;
                if (first < 0) first = i;
                last = i;
            }

            float backAtFirst = config.FrameRailInset;
            float slope = 0f;
            float firstX = 0f;
            if (first >= 0)
            {
                backAtFirst = layout[first].BackZ;
                firstX = layout[first].X;
                float dx = layout[last].X - firstX;
                slope = dx > 0.0001f ? (layout[last].BackZ - backAtFirst) / dx : 0f;
            }

            return new MarimbaFrame(left, right, config.FrameRailInset, config.FrameRailY,
                config.FrameRailY - config.FrameRailSize * 0.5f, layout.AccidentalTopY, backAtFirst, slope, firstX,
                config.FrameRailInset, visual.BackBoardGap);
        }
    }

    /// <summary>
    /// Assembles the marimba kit on a layout (GM-02, GM-11b, PRD 5.7), plain C#, into reusable <see cref="MeshData"/>,
    /// instrument space:
    /// - Bars: one bar module per bar, fitted to its length and width, on its plank variant, its inlay driven by its glow.
    /// - Hardware: a resonator under each bar (its membrane glowing with the bar), clipped above the tracking floor; the
    ///   front and back rails; the back board behind the accidentals; the end frames (the high one mirrored); four legs
    ///   to the floor; cable runs; the front fascia.
    /// - Lights: the frieze, the emblem, the display and the status LEDs on the back board, the LED strip on the fascia,
    ///   each following its reactive table row.
    /// Every module stretches along its length only (KitModule).
    /// </summary>
    public sealed class InstrumentMeshBuilder
    {
        // The back board's thickness: the end frames reach its back (MarimbaHardware.back_board).
        const float BoardDepth = 0.022f;

        // An end frame's half thickness (MarimbaHardware.end_frame): its outer face lies on the rail's end.
        const float EndFrameHalf = 0.012f;

        readonly InstrumentConfig _config;
        readonly MarimbaVisualConfig _visual;
        readonly MarimbaKitModules _kit;

        public InstrumentMeshBuilder(InstrumentConfig config, MarimbaVisualConfig visual, MarimbaKitModules kit)
        {
            _config = config;
            _visual = visual;
            _kit = kit;
        }

        /// <summary>The plank variant (wood atlas column) of a note: neighbouring bars differ.</summary>
        public static int WoodVariant(int midi, int variants) => variants > 0 ? (midi * 5 + 3) % variants : 0;

        public void BuildBars(InstrumentLayout layout, MeshData into)
        {
            into.Clear();
            int variants = Mathf.Max(1, _visual.WoodVariants);
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                KitPlacement p = KitPlacement.At(Matrix4x4.Translate(new Vector3(bar.X, bar.TopY, bar.FrontZ)));
                p.Length = bar.BackZ - bar.FrontZ;
                p.Width = bar.Width;
                p.UOffset = WoodVariant(bar.Midi, variants) / (float)variants;
                p.Reactive = new Vector2(bar.Index, -1f);
                p.Emission = new Vector2(_visual.InlayIdle, _visual.InlayPeak);
                _kit.Bar.AppendTo(into, p);
            }
        }

        /// <param name="floorY">The tracking floor's height in instrument space (−PlayHeight).</param>
        public void BuildHardware(InstrumentLayout layout, float floorY, MeshData into)
        {
            into.Clear();
            BuildResonators(layout, floorY, into);

            MarimbaFrame f = MarimbaFrame.Of(layout, _config, _visual);
            Span(_kit.RailSpan, new Vector3(f.Left, f.RailY, f.FrontRailZ), new Vector3(f.Right, f.RailY, f.FrontRailZ), into);
            Span(_kit.RailSpan, new Vector3(f.Left, f.RailY, f.BackRailZ(f.Left)), new Vector3(f.Right, f.RailY, f.BackRailZ(f.Right)), into);
            Span(_kit.BackBoard, BoardPoint(f, f.Left), BoardPoint(f, f.Right), into);
            Span(_kit.CableRun, new Vector3(f.Left, _visual.CableY, f.BoardZ(f.Left) - _visual.CableDepth),
                new Vector3(f.Right, _visual.CableY, f.BoardZ(f.Right) - _visual.CableDepth), into);
            Span(_kit.FrontFascia, new Vector3(f.Left, 0f, 0f), new Vector3(f.Right, 0f, 0f), into);

            // End frames: from in front of the front rail to the back board's back; the high end mirrored.
            float front = f.FrontRailZ - _visual.EndFrameFront;
            EndFrame(new Vector3(f.Left + EndFrameHalf, 0f, front), f.BoardZ(f.Left) + BoardDepth - front, false, into);
            EndFrame(new Vector3(f.Right - EndFrameHalf, 0f, front), f.BoardZ(f.Right) + BoardDepth - front, true, into);

            float legLength = f.RailBottomY - floorY;
            if (legLength > 0.05f)
            {
                float inset = _visual.LegInset;
                Leg(new Vector3(f.Left + inset, f.RailBottomY, f.FrontRailZ), legLength, into);
                Leg(new Vector3(f.Right - inset, f.RailBottomY, f.FrontRailZ), legLength, into);
                Leg(new Vector3(f.Left + inset, f.RailBottomY, f.BackRailZ(f.Left + inset)), legLength, into);
                Leg(new Vector3(f.Right - inset, f.RailBottomY, f.BackRailZ(f.Right - inset)), legLength, into);
            }
        }

        public void BuildLights(InstrumentLayout layout, MeshData into)
        {
            into.Clear();
            MarimbaFrame f = MarimbaFrame.Of(layout, _config, _visual);
            Vector3 from = BoardPoint(f, f.Left);
            Vector3 to = BoardPoint(f, f.Right);
            float length = (to - from).magnitude;
            Vector3 along = (to - from) / length;
            Quaternion turn = Quaternion.FromToRotation(Vector3.right, along);

            float inset = _visual.PanelInset;
            float gap = _visual.FriezeGap;
            float display = _kit.Display.AuthoredWidth;
            float status = _kit.StatusLeds.AuthoredWidth;
            float emblem = _kit.Emblem.AuthoredWidth * 0.5f;
            float center = length * 0.5f;

            Rigid(_kit.Display, from + along * (inset + display * 0.5f), turn, _visual.Display, into);
            Rigid(_kit.StatusLeds, from + along * (length - inset - status * 0.5f), turn, _visual.StatusLeds, into);
            Rigid(_kit.Emblem, from + along * center, turn, _visual.Emblem, into);
            LightSpan(_kit.FriezeSpan, from + along * (inset + display + gap), from + along * (center - emblem - gap), _visual.Frieze, into);
            LightSpan(_kit.FriezeSpan, from + along * (center + emblem + gap), from + along * (length - inset - status - gap), _visual.Frieze, into);
            LightSpan(_kit.LedStrip, new Vector3(f.Left, 0f, 0f), new Vector3(f.Right, 0f, 0f), _visual.LedStrip, into);
        }

        static Vector3 BoardPoint(MarimbaFrame f, float x) => new Vector3(x, f.AccidentalTopY, f.BoardZ(x));

        void BuildResonators(InstrumentLayout layout, float floorY, MeshData into)
        {
            float minBottom = floorY + _config.ResonatorFloorClearance;
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                float top = bar.TopY - _config.ResonatorTopOffset;
                float length = Mathf.Lerp(_config.ResonatorLengthLow, _config.ResonatorLengthHigh, NoteMath.RegisterT(bar.Midi));
                length = Mathf.Min(length, top - minBottom);
                if (length <= 0.01f) continue;

                KitPlacement p = KitPlacement.At(Matrix4x4.Translate(new Vector3(bar.X, top, bar.CenterLocal.z)));
                p.Length = length;
                p.Reactive = new Vector2(bar.Index, -1f);
                p.Emission = new Vector2(_visual.MembraneIdle, _visual.MembranePeak);
                _kit.Resonator.AppendTo(into, p);
            }
        }

        static void Span(KitModule module, Vector3 from, Vector3 to, MeshData into)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length < 0.001f) return;

            KitPlacement p = KitPlacement.At(Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.right, along / length), Vector3.one));
            p.Length = length;
            module.AppendTo(into, p);
        }

        static void LightSpan(KitModule module, Vector3 from, Vector3 to, MarimbaVisualConfig.Light light, MeshData into)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length < 0.02f) return;

            KitPlacement p = KitPlacement.At(Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.right, along / length), Vector3.one));
            p.Length = length;
            Light(ref p, light);
            module.AppendTo(into, p);
        }

        static void Rigid(KitModule module, Vector3 at, Quaternion turn, MarimbaVisualConfig.Light light, MeshData into)
        {
            KitPlacement p = KitPlacement.At(Matrix4x4.TRS(at, turn, Vector3.one));
            Light(ref p, light);
            module.AppendTo(into, p);
        }

        static void Light(ref KitPlacement p, MarimbaVisualConfig.Light light)
        {
            p.Reactive = new Vector2(-1f, light.Channel);
            p.Emission = new Vector2(light.Idle, light.Peak);
            p.Tint = light.Color;
        }

        void EndFrame(Vector3 at, float depth, bool mirror, MeshData into)
        {
            Matrix4x4 m = Matrix4x4.Translate(at);
            if (mirror) m *= Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
            KitPlacement p = KitPlacement.At(m);
            p.Length = depth;
            _kit.EndFrame.AppendTo(into, p);
        }

        void Leg(Vector3 top, float length, MeshData into)
        {
            KitPlacement p = KitPlacement.At(Matrix4x4.Translate(top));
            p.Length = length;
            _kit.Leg.AppendTo(into, p);
        }
    }
}
