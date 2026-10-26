using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using UnityEngine.Rendering;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Draws the drones (<see cref="DroneField"/>) with GPU instancing: one Graphics.RenderMeshInstanced call per set, its
    /// material (AR_Drone_A/B/C) lighting the drones' lamps by that set's channel; and a halo at each drone's nose, the
    /// particles of one ParticleSystem that never simulates on its own (the glow cards that stand in for bloom, so a drone
    /// reads from across the clearing). Each strike makes the drones hop, their halos flaring, as its ripple reaches them
    /// (GM-18). Each frame the swarm writes cached matrices and particles, so it allocates
    /// nothing; the drones' light probes are sampled at their homes whenever the probes are (re)tetrahedralized and handed
    /// to the shader per instance. Mesh, materials, homes, sets, phases and the sets' halo colours are wired by the setup.
    /// </summary>
    public sealed class DroneSwarm : MonoBehaviour
    {
        [SerializeField] Mesh _mesh;
        [Tooltip("Sets A, B and C (AR_Drone_A/B/C).")]
        [SerializeField] Material[] _materials = new Material[3];
        [SerializeField] Vector3[] _homes = System.Array.Empty<Vector3>();
        [SerializeField] int[] _sets = System.Array.Empty<int>();
        [SerializeField] float[] _phases = System.Array.Empty<float>();
        [SerializeField] float _drift = 0.25f;
        [SerializeField] float _idleDrift = 0.6f;
        [SerializeField] float _driftHz = 0.08f;
        [SerializeField] float _bankPerAcceleration = 90f;
        [SerializeField] float _pitchPerSpeed = 30f;
        [Header("Strikes (GM-18)")]
        [Tooltip("How high a drone hops when a strike's ripple reaches it (m).")]
        [SerializeField] float _hop = 0.12f;
        [Tooltip("Its halo × (1 + this × the hop) while it rises.")]
        [SerializeField] float _hopGlow = 1.5f;
        [Header("Halos")]
        [SerializeField] ParticleSystem _halos;
        [Tooltip("Linear colours of sets A, B and C (the AR_Firefly rows).")]
        [SerializeField] Color[] _colors = { Color.white, Color.white, Color.white };
        [SerializeField] Vector3 _nose = new Vector3(0f, 0.004f, 0.094f);
        [SerializeField] float _haloSize = 0.22f;
        [SerializeField] float _idleLevel = 2f;
        [SerializeField] float _peak = 12f;
        [SerializeField] float _brightnessScale = 0.2f;

        DroneField _field;
        int[][] _members;
        Matrix4x4[][] _matrices;
        RenderParams[] _params;
        MaterialPropertyBlock[] _probes;
        ParticleSystem.Particle[] _particles;
        ReactiveGlobals _globals;
        float[] _silent;

        void Awake() => EnsureReady();

        void OnEnable() => LightProbes.tetrahedralizationCompleted += SampleProbes;

        void OnDisable() => LightProbes.tetrahedralizationCompleted -= SampleProbes;

        void Start() => GameServices.Registry.TryGet(out _globals);

        void LateUpdate()
        {
            float time = _globals != null ? _globals.ReactiveTime : Time.time;
            float idle = _globals != null ? _globals.Idle.Idle : 0f;
            float[] channels = _globals != null ? _globals.Channels.Channels : _silent;
            if (_globals != null) Draw(time, idle, channels, _globals.Ripples.Origins, _globals.Ripples.Notes, _globals.RippleSpeed);
            else Draw(time, idle, channels);
        }

        /// <summary>
        /// Submits the swarm as it stands at <paramref name="time"/> for this frame's cameras and moves the halos (render
        /// checks call it too); with the strikes (RippleBuffer's <paramref name="origins"/> and <paramref name="notes"/>), the
        /// drones hop.
        /// </summary>
        public void Draw(float time, float idle, float[] channels, Vector4[] origins = null, Vector4[] notes = null, float rippleSpeed = 3f)
        {
            EnsureReady();
            if (_mesh == null) return;
            for (int s = 0; s < _members.Length; s++)
            {
                int[] members = _members[s];
                if (members.Length == 0 || _materials[s] == null) continue;
                Matrix4x4[] matrices = _matrices[s];
                for (int k = 0; k < members.Length; k++)
                {
                    int i = members[k];
                    float hop = origins != null ? _field.Hop(i, origins, notes, time, rippleSpeed) : 0f;
                    matrices[k] = Matrix4x4.TRS(_field.Position(i, time, idle) + new Vector3(0f, _hop * hop, 0f), _field.Attitude(i, time, idle),
                        Vector3.one);
                    if (_halos == null) continue;
                    _particles[i].position = matrices[k].MultiplyPoint3x4(_nose);
                    float flare = 1f + _hopGlow * Mathf.Max(0f, hop);
                    Color color = _colors[s] * (_field.Brightness(i, channels, _idleLevel, _peak, time) * _brightnessScale * flare);
                    color.a = 1f;
                    _particles[i].startColor = color;
                }

                Graphics.RenderMeshInstanced(_params[s], _mesh, 0, matrices, members.Length);
            }

            if (_halos != null) _halos.SetParticles(_particles, _particles.Length);
        }

        void EnsureReady()
        {
            if (_field != null) return;
            _field = new DroneField(_homes, _sets, _phases, _drift, _idleDrift, _driftHz, _bankPerAcceleration, _pitchPerSpeed);
            _silent = new float[ChannelState.ChannelCount];
            int setCount = _materials.Length;
            var counts = new int[setCount];
            foreach (int set in _sets) counts[set]++;
            _members = new int[setCount][];
            _matrices = new Matrix4x4[setCount][];
            _params = new RenderParams[setCount];
            _probes = new MaterialPropertyBlock[setCount];
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (Vector3 home in _homes) bounds.Encapsulate(home);
            bounds.Expand(2f * (_drift + _idleDrift) + 1f);
            for (int s = 0; s < setCount; s++)
            {
                _members[s] = new int[counts[s]];
                _matrices[s] = new Matrix4x4[counts[s]];
                _probes[s] = new MaterialPropertyBlock();
                _params[s] = new RenderParams(_materials[s])
                {
                    worldBounds = bounds,
                    layer = gameObject.layer,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    lightProbeUsage = LightProbeUsage.CustomProvided,
                    reflectionProbeUsage = ReflectionProbeUsage.BlendProbes,
                    motionVectorMode = MotionVectorGenerationMode.ForceNoMotion,
                    matProps = _probes[s],
                };
            }

            var filled = new int[setCount];
            for (int i = 0; i < _sets.Length; i++) _members[_sets[i]][filled[_sets[i]]++] = i;

            _particles = new ParticleSystem.Particle[_homes.Length];
            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i].startLifetime = float.MaxValue;
                _particles[i].remainingLifetime = float.MaxValue;
                _particles[i].startSize = _haloSize;
            }

            SampleProbes();
        }

        /// <summary>Each drone's light probe at its home, per set in instance order (not per frame: on load and retetrahedralization).</summary>
        void SampleProbes()
        {
            if (_members == null) return;
            for (int s = 0; s < _members.Length; s++)
            {
                int[] members = _members[s];
                if (members.Length == 0) continue;
                var positions = new Vector3[members.Length];
                for (int k = 0; k < members.Length; k++) positions[k] = _homes[members[k]];
                var sh = new SphericalHarmonicsL2[members.Length];
                LightProbes.CalculateInterpolatedLightAndOcclusionProbes(positions, sh, new Vector4[members.Length]);
                _probes[s].CopySHCoefficientArraysFrom(sh);
            }
        }
    }
}
