using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Writes its world's light pools (<see cref="LightPools"/>) when the world's scene loads and turns them off when it
    /// unloads (GM-30, 5.5). Nothing per frame.
    /// </summary>
    public sealed class LightPoolsView : MonoBehaviour
    {
        [SerializeField] PakalConfig _config;

        readonly Vector4[] _positions = new Vector4[LightPools.Capacity];
        readonly Vector4[] _colors = new Vector4[LightPools.Capacity];

        void OnEnable()
        {
            LightPools.Fill(_config != null ? _config.Pools : null, _positions, _colors);
            Write();
        }

        void OnDisable()
        {
            LightPools.Clear(_positions, _colors);
            Write();
        }

        void Write()
        {
            Shader.SetGlobalVectorArray(ShaderIds.Pools, _positions);
            Shader.SetGlobalVectorArray(ShaderIds.PoolColors, _colors);
        }
    }
}
