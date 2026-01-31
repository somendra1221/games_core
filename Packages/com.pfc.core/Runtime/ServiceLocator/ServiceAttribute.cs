using System;

namespace PFC.Core
{
    /// <summary>
    /// Mark a class for automatic service registration.
    /// Used by the Bootstrap system to auto-discover services.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public class ServiceAttribute : Attribute
    {
        /// <summary>
        /// The interface type this service implements.
        /// </summary>
        public Type InterfaceType { get; }

        /// <summary>
        /// Priority for registration order. Lower values are registered first.
        /// </summary>
        public int Priority { get; }

        public ServiceAttribute(Type interfaceType, int priority = 0)
        {
            InterfaceType = interfaceType;
            Priority = priority;
        }
    }
}
