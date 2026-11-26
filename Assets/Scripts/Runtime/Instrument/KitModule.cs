using System;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>Where and how one kit module goes into an assembled mesh (GM-11b).</summary>
    public struct KitPlacement
    {
        /// <summary>Module space → instrument space; a negative determinant mirrors it (the winding flips to match).</summary>
        public Matrix4x4 Transform;

        /// <summary>Along the module's axis (m); ≤ 0 keeps the authored length.</summary>
        public float Length;

        /// <summary>Bars: across, in x (m); ≤ 0 keeps the authored width.</summary>
        public float Width;

        /// <summary>Added to every u (a bar's plank variant in the wood atlas).</summary>
        public float UOffset;

        /// <summary>TEXCOORD1 for NM_Lit _NM_INLAY: (bar index or glow slot, _NM_Channels index); −1 = none.</summary>
        public Vector2 Reactive;

        /// <summary>TEXCOORD2: the masked faces' emission at rest and at full drive.</summary>
        public Vector2 Emission;

        /// <summary>The emission colour of channel-driven faces (bars and slots use _NM_BarColor).</summary>
        public Color Tint;

        public static KitPlacement At(Matrix4x4 transform) => new KitPlacement
        {
            Transform = transform,
            Reactive = new Vector2(-1f, -1f),
            Tint = Color.white,
        };
    }

    /// <summary>
    /// One kit module (GM-11b, PRD 5.7), plain C#: its geometry, read once from its readable mesh, and its stretch. A
    /// module stretches along its axis only: the start and end zones keep their shape, the core between them maps
    /// linearly, and where its texture tiles u shifts with the stretch (so trims repeat instead of stretching). Bars also
    /// fit their width: the side zones keep their size. Shorter than its two zones, a module compresses evenly.
    /// </summary>
    public sealed class KitModule
    {
        readonly Vector3[] _positions;
        readonly Vector3[] _normals;
        readonly Vector4[] _tangents;
        readonly Vector2[] _uv;
        readonly float[] _mask;
        readonly int[] _triangles;
        readonly int _axis;
        readonly float _sign;
        readonly float _length;
        readonly float _start;
        readonly float _end;
        readonly float _tile;
        readonly float _width;
        readonly float _side;

        public KitModule(MarimbaKit.Module spec)
            : this(spec.Name, spec.Mesh, spec.Axis, spec.Sign, spec.Length, spec.Start, spec.End, spec.Tile, spec.Width, spec.Side)
        {
        }

        KitModule(string name, Mesh mesh, KitAxis axis, int sign, float length, float start, float end, float tile, float width, float side)
            : this(name, mesh.vertices, mesh.normals, mesh.tangents, mesh.uv, Mask(mesh), mesh.triangles, axis, sign, length, start,
                end, tile, width, side)
        {
        }

        public KitModule(string name, Vector3[] positions, Vector3[] normals, Vector4[] tangents, Vector2[] uv, float[] mask,
            int[] triangles, KitAxis axis, int sign, float length, float start, float end, float tile, float width = 0f, float side = 0f)
        {
            Name = name;
            _positions = positions;
            _normals = normals;
            _tangents = tangents.Length == positions.Length ? tangents : new Vector4[positions.Length];
            _uv = uv.Length == positions.Length ? uv : new Vector2[positions.Length];
            _mask = mask.Length == positions.Length ? mask : new float[positions.Length];
            _triangles = triangles;
            _axis = axis == KitAxis.None ? -1 : (int)axis - 1;
            _sign = sign < 0 ? -1f : 1f;
            _length = length;
            _start = start;
            _end = end;
            _tile = tile;
            _width = width;
            _side = side;
        }

        public string Name { get; }

        public int VertexCount => _positions.Length;

        public int TriangleCount => _triangles.Length / 3;

        public float AuthoredLength => _length;

        public float AuthoredWidth => _width;

        public float StartZone => _start;

        public float EndZone => _end;

        /// <summary>The module-space position for a stretch to <paramref name="length"/> and a width of <paramref name="width"/>.</summary>
        public Vector3 Stretch(Vector3 position, float length, float width)
        {
            if (_axis >= 0 && length > 0f)
            {
                float along = position[_axis] * _sign;
                position[_axis] = StretchAlong(along, length) * _sign;
            }

            if (_width > 0f && width > 0f) position.x = FitAcross(position.x, width);
            return position;
        }

        /// <summary>A coordinate along the axis (0 at the module's origin, positive toward its far end) after the stretch.</summary>
        public float StretchAlong(float along, float length)
        {
            if (_axis < 0 || length <= 0f || Mathf.Approximately(length, _length)) return along;

            float rigid = _start + _end;
            if (length <= rigid || _length <= rigid) return along * length / _length;
            if (along <= _start) return along;
            if (along >= _length - _end) return along + (length - _length);

            return _start + (along - _start) * (length - rigid) / (_length - rigid);
        }

        /// <summary>An x across a bar after fitting it to <paramref name="width"/>: the side zones keep their size.</summary>
        public float FitAcross(float x, float width)
        {
            float half = _width * 0.5f;
            float core = half - _side;
            if (core <= 0f) return x * width / _width;
            if (Mathf.Abs(x) <= core) return x * (width * 0.5f - _side) / core;

            return x + Mathf.Sign(x) * (width - _width) * 0.5f;
        }

        /// <summary>Appends the module, stretched and placed, to <paramref name="into"/>.</summary>
        public void AppendTo(MeshData into, in KitPlacement placement)
        {
            int start = into.Vertices.Count;
            Matrix4x4 m = placement.Transform;
            bool mirrored = m.determinant < 0f;
            var color = new Color(placement.Tint.r, placement.Tint.g, placement.Tint.b, 0f);

            for (int i = 0; i < _positions.Length; i++)
            {
                Vector3 local = _positions[i];
                Vector3 stretched = Stretch(local, placement.Length, placement.Width);
                into.Vertices.Add(m.MultiplyPoint3x4(stretched));
                into.Normals.Add(m.MultiplyVector(_normals[i]).normalized);
                Vector4 t = _tangents[i];
                Vector3 tangent = m.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                into.Tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, mirrored ? -t.w : t.w));

                Vector2 uv = _uv[i];
                uv.x += placement.UOffset;
                if (_tile > 0f && _axis >= 0) uv.x += (stretched[_axis] - local[_axis]) * _sign / _tile;
                into.Uv0.Add(new Vector4(uv.x, uv.y, 0f, 0f));
                into.Uv2.Add(placement.Reactive);
                into.Uv3.Add(placement.Emission);
                color.a = _mask[i];
                into.Colors.Add(color);
            }

            for (int i = 0; i < _triangles.Length; i += 3)
            {
                into.Triangles.Add(start + _triangles[i]);
                into.Triangles.Add(start + (mirrored ? _triangles[i + 2] : _triangles[i + 1]));
                into.Triangles.Add(start + (mirrored ? _triangles[i + 1] : _triangles[i + 2]));
            }
        }

        static float[] Mask(Mesh mesh)
        {
            Color[] colors = mesh.colors;
            var mask = new float[mesh.vertexCount];
            if (colors.Length != mask.Length) return mask;

            for (int i = 0; i < mask.Length; i++) mask[i] = colors[i].r;
            return mask;
        }
    }

    /// <summary>The kit's modules, read once from the MarimbaKit asset (GM-11b).</summary>
    public sealed class MarimbaKitModules
    {
        public readonly KitModule Bar;
        public readonly KitModule Resonator;
        public readonly KitModule RailSpan;
        public readonly KitModule BackBoard;
        public readonly KitModule EndFrame;
        public readonly KitModule Leg;
        public readonly KitModule CableRun;
        public readonly KitModule FrontFascia;
        public readonly KitModule FriezeSpan;
        public readonly KitModule LedStrip;
        public readonly KitModule Emblem;
        public readonly KitModule Display;
        public readonly KitModule StatusLeds;
        public readonly KitModule LooperStand;

        public MarimbaKitModules(MarimbaKit kit)
        {
            Bar = Load(kit, "Bar");
            Resonator = Load(kit, "Resonator");
            RailSpan = Load(kit, "RailSpan");
            BackBoard = Load(kit, "BackBoard");
            EndFrame = Load(kit, "EndFrame");
            Leg = Load(kit, "Leg");
            CableRun = Load(kit, "CableRun");
            FrontFascia = Load(kit, "FrontFascia");
            FriezeSpan = Load(kit, "FriezeSpan");
            LedStrip = Load(kit, "LedStrip");
            Emblem = Load(kit, "Emblem");
            Display = Load(kit, "Display");
            StatusLeds = Load(kit, "StatusLeds");
            LooperStand = Load(kit, "LooperStand");
        }

        static KitModule Load(MarimbaKit kit, string name)
        {
            MarimbaKit.Module spec = kit.Find(name);
            if (spec == null || spec.Mesh == null) throw new InvalidOperationException($"[Marimba] The kit has no module '{name}'. Run Tools/NeonMarimba/Setup/Marimba Kit.");

            return new KitModule(spec);
        }
    }
}
