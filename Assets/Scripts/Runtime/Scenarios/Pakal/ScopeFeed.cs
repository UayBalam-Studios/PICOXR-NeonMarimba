using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Pakal
{
    /// <summary>
    /// The console's scope (GM-30): reads the mix the listener hears each frame (AudioListener.GetOutputData, into a buffer
    /// made once), turns it into a trace (<see cref="ScopeTrace"/>) and writes _NM_Scope. Clears it when the crypt unloads.
    /// </summary>
    public sealed class ScopeFeed : MonoBehaviour
    {
        [SerializeField] PakalConfig _config;

        ScopeTrace _trace;
        float[] _samples;

        void OnEnable()
        {
            _trace ??= new ScopeTrace(_config.ScopeWindow, _config.ScopeTau, _config.ScopeFloor);
            _samples ??= new float[_trace.BlockLength];
            _trace.Clear();
            Shader.SetGlobalFloatArray(ShaderIds.Scope, _trace.Trace);
        }

        void Update()
        {
            AudioListener.GetOutputData(_samples, 0);
            _trace.Process(_samples, _samples.Length, Time.unscaledDeltaTime);
            Shader.SetGlobalFloatArray(ShaderIds.Scope, _trace.Trace);
        }

        void OnDisable()
        {
            _trace.Clear();
            Shader.SetGlobalFloatArray(ShaderIds.Scope, _trace.Trace);
        }
    }
}
