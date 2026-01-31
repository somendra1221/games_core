using UnityEngine.Scripting;
using System;
using System.Collections.Generic;

namespace PFC.Core
{
    /// <summary>
    /// Thread-safe service locator for dependency injection.
    /// </summary>
    [Preserve]
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, IService> _services = new Dictionary<Type, IService>();
        private static readonly Dictionary<Type, Type> _implementations = new Dictionary<Type, Type>();
        private static readonly object _lock = new object();

        /// <summary>
        /// Register a service implementation type for lazy instantiation.
        /// </summary>
        public static void Register<TInterface, TImplementation>()
            where TInterface : class, IService
            where TImplementation : class, TInterface, new()
        {
            lock (_lock)
            {
                _implementations[typeof(TInterface)] = typeof(TImplementation);
            }
        }

        /// <summary>
        /// Register a service instance directly.
        /// </summary>
        public static void Register<TInterface>(TInterface instance)
            where TInterface : class, IService
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            lock (_lock)
            {
                _services[typeof(TInterface)] = instance;
            }
        }

        /// <summary>
        /// Get a service. Returns null if not registered.
        /// </summary>
        public static TInterface Get<TInterface>() where TInterface : class, IService
        {
            lock (_lock)
            {
                var type = typeof(TInterface);

                // Check if instance exists
                if (_services.TryGetValue(type, out var service))
                {
                    return (TInterface)service;
                }

                // Check if implementation is registered for lazy instantiation
                if (_implementations.TryGetValue(type, out var implType))
                {
                    var instance = (TInterface)Activator.CreateInstance(implType);
                    _services[type] = instance;
                    return instance;
                }

                return null;
            }
        }

        /// <summary>
        /// Get a service. Throws if not registered.
        /// </summary>
        public static TInterface GetRequired<TInterface>() where TInterface : class, IService
        {
            var service = Get<TInterface>();
            if (service == null)
            {
                throw new InvalidOperationException(
                    $"Service {typeof(TInterface).Name} is not registered. " +
                    "Ensure the corresponding package is installed and the scripting define is set.");
            }
            return service;
        }

        /// <summary>
        /// Try to get a service.
        /// </summary>
        public static bool TryGet<TInterface>(out TInterface service) where TInterface : class, IService
        {
            service = Get<TInterface>();
            return service != null;
        }

        /// <summary>
        /// Check if a service is registered.
        /// </summary>
        public static bool IsRegistered<TInterface>() where TInterface : class, IService
        {
            lock (_lock)
            {
                var type = typeof(TInterface);
                return _services.ContainsKey(type) || _implementations.ContainsKey(type);
            }
        }

        /// <summary>
        /// Unregister a service.
        /// </summary>
        public static void Unregister<TInterface>() where TInterface : class, IService
        {
            lock (_lock)
            {
                var type = typeof(TInterface);
                _services.Remove(type);
                _implementations.Remove(type);
            }
        }

        /// <summary>
        /// Clear all registrations. Useful for testing.
        /// </summary>
        public static void Reset()
        {
            lock (_lock)
            {
                _services.Clear();
                _implementations.Clear();
            }
        }

        /// <summary>
        /// Get all registered service types.
        /// </summary>
        public static IEnumerable<Type> GetRegisteredTypes()
        {
            lock (_lock)
            {
                var types = new HashSet<Type>(_services.Keys);
                foreach (var implType in _implementations.Keys)
                {
                    types.Add(implType);
                }
                return types;
            }
        }

        /// <summary>
        /// Get all registered services with their interface types.
        /// </summary>
        public static IReadOnlyDictionary<Type, IService> GetAllServices()
        {
            lock (_lock)
            {
                // Ensure all lazy implementations are instantiated
                foreach (var kvp in _implementations)
                {
                    if (!_services.ContainsKey(kvp.Key))
                    {
                        var instance = (IService)Activator.CreateInstance(kvp.Value);
                        _services[kvp.Key] = instance;
                    }
                }

                return new Dictionary<Type, IService>(_services);
            }
        }
    }
}
