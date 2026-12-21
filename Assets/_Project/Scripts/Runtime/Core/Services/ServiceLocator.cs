using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena.Core.Services
{
    /// <summary>
    /// Minimal global registry for game-wide services (audio, match manager, save system, ...).
    /// Services register themselves on startup and unregister on shutdown.
    /// Prefer explicit serialized references for scene-local wiring; use this only for
    /// systems that are genuinely global.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new();

        /// <summary>Registers a service instance. Replaces (with a warning) any existing instance of the same type.</summary>
        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Type type = typeof(T);
            if (Services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceLocator] Replacing existing service of type {type.Name}.");
            }

            Services[type] = service;
        }

        /// <summary>Removes a service, but only if the given instance is the one currently registered.</summary>
        public static void Unregister<T>(T service) where T : class
        {
            Type type = typeof(T);
            if (Services.TryGetValue(type, out object current) && ReferenceEquals(current, service))
            {
                Services.Remove(type);
            }
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out object value))
            {
                service = (T)value;
                return true;
            }

            service = null;
            return false;
        }

        public static T Get<T>() where T : class
        {
            if (TryGet(out T service))
            {
                return service;
            }

            throw new InvalidOperationException($"[ServiceLocator] Service {typeof(T).Name} is not registered.");
        }

        /// <summary>Clears all services. Called automatically when entering play mode (supports disabled domain reload).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Services.Clear();
        }
    }
}
