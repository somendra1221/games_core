using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;

namespace PFC.Adapters
{
    /// <summary>
    /// Bootstrap module that registers all default adapter implementations.
    /// These provide out-of-the-box functionality that games can override
    /// by registering their own implementations before this module runs.
    /// </summary>
    [Preserve]
    public class AdaptersBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional services phase
        public string ModuleName => "Adapters";
        public string RequiredDefine => null; // Always available

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            // Register default implementations. The ServiceLocator will skip
            // registration if a service is already registered by the game.

            RegisterIfMissing<IAudioService>(new DefaultAudioService());
            RegisterIfMissing<IEconomyService>(new DefaultEconomyService());
            RegisterIfMissing<IInventoryService>(new DefaultInventoryService());
            RegisterIfMissing<IProgressionService>(new DefaultProgressionService());
            RegisterIfMissing<IUIService>(new DefaultUIService());

            UnityEngine.Debug.Log("[PFC.Adapters] Default adapter services registered.");
            return Task.FromResult(true);
        }

        private void RegisterIfMissing<T>(T service) where T : class, IService
        {
            if (!ServiceLocator.IsRegistered<T>())
            {
                ServiceLocator.Register<T>(service);
                UnityEngine.Debug.Log($"[PFC.Adapters] Registered default {typeof(T).Name}");
            }
            else
            {
                UnityEngine.Debug.Log($"[PFC.Adapters] Skipping {typeof(T).Name} — already registered");
            }
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Adapters] Adapters initialization failed.");
        }
    }
}
