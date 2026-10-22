using System;
using System.Collections.Generic;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>Type-keyed service registry (TECH-04). The only global instance lives in <see cref="GameServices"/>.</summary>
    public sealed class ServiceRegistry
    {
        readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (_services.ContainsKey(typeof(T)))
            {
                throw new InvalidOperationException($"Service {typeof(T).Name} is already registered.");
            }

            _services.Add(typeof(T), service);
        }

        public T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out object service)) return (T)service;
            throw new KeyNotFoundException($"Service {typeof(T).Name} is not registered.");
        }

        public bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out object found))
            {
                service = (T)found;
                return true;
            }

            service = null;
            return false;
        }

        public bool Unregister<T>() where T : class => _services.Remove(typeof(T));

        public void Clear() => _services.Clear();
    }
}
