using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// Writes its world's light pools (<see cref="LightPools"/>) when the world's scene loads and turns them off when it
    /// unloads (GM-30, GM-35, 5.5). The config is any world config that carries pools (<see cref="ILightPoolSource"/>:
    /// PakalConfig, KioscoConfig). Nothing per frame.
    /// </summary>
    public sealed class LightPoolsView : MonoBehaviour
    {
        [Tooltip("The world's config: an ILightPoolSource (PakalConfig, KioscoConfig).")]
        [SerializeField] ScriptableObject _config;

        readonly Vector4[] _positions = new Vector4[LightPools.Capacity];
        readonly Vector4[] _colors = new Vector4[LightPools.Capacity];

        void OnEnable()
        {
            if (_config is ILightPoolSource source) LightPools.Fill(source.Pools, source.PoolOrigin, _positions, _colors);
            else LightPools.Clear(_positions, _colors);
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
