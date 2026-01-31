using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PFC.Core.Bootstrap
{
    /// <summary>
    /// Main bootstrap orchestrator for PFC services.
    /// Handles initialization order, async init, and module discovery.
    /// </summary>
    [Preserve]
    public class PFCBootstrap : MonoBehaviour
    {
        public static PFCBootstrap Instance { get; private set; }

        [SerializeField] private BootstrapConfig _config;

        /// <summary>Current bootstrap phase.</summary>
        public BootstrapPhase CurrentPhase { get; private set; } = BootstrapPhase.NotStarted;

        /// <summary>Whether all services have been initialized.</summary>
        public bool IsInitialized => CurrentPhase == BootstrapPhase.Complete;

        /// <summary>Whether bootstrap is currently in progress.</summary>
        public bool IsInitializing { get; private set; }

        /// <summary>Last error that occurred during bootstrap.</summary>
        public string LastError { get; private set; }

        // Events
        /// <summary>Fired when all services are ready.</summary>
        public static event Action OnServicesReady;

        /// <summary>Fired when bootstrap phase changes.</summary>
        public static event Action<BootstrapPhase> OnPhaseChanged;

        /// <summary>Fired when a module fails to initialize.</summary>
        public static event Action<string, Exception> OnModuleError;

        /// <summary>Fired when bootstrap completes (success or failure).</summary>
        public static event Action<bool> OnBootstrapComplete;

        private readonly List<IBootstrapModule> _modules = new List<IBootstrapModule>();
        private CancellationTokenSource _cts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;

            var config = Resources.Load<BootstrapConfig>("BootstrapConfig");
            if (config != null && !config.AutoInitialize) return;

            var go = new GameObject("[PFC Bootstrap]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PFCBootstrap>();
            Instance._config = config;
        }

        private async void Start()
        {
            if (_config == null)
            {
                _config = Resources.Load<BootstrapConfig>("BootstrapConfig");
            }

            if (_config == null)
            {
                _config = ScriptableObject.CreateInstance<BootstrapConfig>();
                UnityEngine.Debug.LogWarning("[PFC] BootstrapConfig not found in Resources. Using defaults.");
            }

            await InitializeAsync();
        }

        /// <summary>
        /// Initialize all bootstrap modules.
        /// </summary>
        public async Task InitializeAsync()
        {
            if (IsInitializing || IsInitialized) return;

            IsInitializing = true;
            _cts = new CancellationTokenSource();

            try
            {
                DiscoverModules();
                _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));

                await InitializeAllModulesAsync(_cts.Token);

                // After bootstrap modules, discover and register any [Service]-attributed
                // classes that weren't registered by a bootstrap module
                DiscoverAndRegisterAttributeServices();

                CurrentPhase = BootstrapPhase.Complete;
                UnityEngine.Debug.Log("[PFC] Bootstrap complete. All services ready.");
                OnServicesReady?.Invoke();
                OnBootstrapComplete?.Invoke(true);
            }
            catch (OperationCanceledException)
            {
                UnityEngine.Debug.Log("[PFC] Bootstrap cancelled.");
                CurrentPhase = BootstrapPhase.Failed;
                OnBootstrapComplete?.Invoke(false);
            }
            catch (Exception ex)
            {
                CurrentPhase = BootstrapPhase.Failed;
                LastError = ex.Message;
                UnityEngine.Debug.LogError($"[PFC] Bootstrap failed: {ex}");
                OnBootstrapComplete?.Invoke(false);
            }
            finally
            {
                IsInitializing = false;
            }
        }

        private void DiscoverModules()
        {
            _modules.Clear();

            // Find all IBootstrapModule implementations via reflection
            var moduleTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Array.Empty<Type>(); }
                })
                .Where(t => typeof(IBootstrapModule).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

            foreach (var type in moduleTypes)
            {
                try
                {
                    var module = (IBootstrapModule)Activator.CreateInstance(type);
                    _modules.Add(module);
                    UnityEngine.Debug.Log($"[PFC] Discovered module: {module.ModuleName} (priority {module.Priority})");
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning($"[PFC] Failed to create module {type.Name}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Discover classes with [Service] attribute and register them if not already registered
        /// by a bootstrap module. This handles services like RateLimitService, HapticsService,
        /// ConnectivityService, GDPRService, etc. that don't have bootstrap modules.
        /// </summary>
        private void DiscoverAndRegisterAttributeServices()
        {
            var registeredTypes = new HashSet<Type>(ServiceLocator.GetRegisteredTypes());

            var serviceTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Array.Empty<Type>(); }
                })
                .Where(t => !t.IsInterface && !t.IsAbstract && t.GetCustomAttribute(typeof(ServiceAttribute), false) != null);

            foreach (var type in serviceTypes)
            {
                var attr = (ServiceAttribute)type.GetCustomAttribute(typeof(ServiceAttribute), false);
                if (attr?.InterfaceType == null) continue;

                // Skip if already registered by a bootstrap module
                if (registeredTypes.Contains(attr.InterfaceType)) continue;

                try
                {
                    var instance = (IService)Activator.CreateInstance(type);
                    // Use reflection to call ServiceLocator.Register<T>(instance)
                    // Find the generic Register<T>(T instance) method
                    var registerMethod = typeof(ServiceLocator).GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .Where(m => m.Name == "Register" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1)
                        .First()
                        .MakeGenericMethod(attr.InterfaceType);

                    registerMethod.Invoke(null, new object[] { instance });
                    UnityEngine.Debug.Log($"[PFC] Auto-registered service: {type.Name} as {attr.InterfaceType.Name}");
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning($"[PFC] Failed to auto-register {type.Name}: {ex.Message}");
                }
            }
        }

        private async Task InitializeAllModulesAsync(CancellationToken ct)
        {
            var currentPriority = int.MinValue;
            var parallelBatch = new List<IBootstrapModule>();

            foreach (var module in _modules)
            {
                // Check if scripting define is present
                if (!string.IsNullOrEmpty(module.RequiredDefine) && !IsDefinePresent(module.RequiredDefine))
                {
                    UnityEngine.Debug.Log($"[PFC] Skipping {module.ModuleName} - define {module.RequiredDefine} not set");
                    continue;
                }

                // If priority changed, execute previous batch
                if (module.Priority != currentPriority && parallelBatch.Count > 0)
                {
                    await ExecuteBatchAsync(parallelBatch, ct);
                    parallelBatch.Clear();
                }

                currentPriority = module.Priority;
                parallelBatch.Add(module);
                UpdatePhase(module.Priority);
            }

            // Execute final batch
            if (parallelBatch.Count > 0)
            {
                await ExecuteBatchAsync(parallelBatch, ct);
            }
        }

        private async Task ExecuteBatchAsync(List<IBootstrapModule> batch, CancellationToken ct)
        {
            var tasks = batch.Select(m => InitializeModuleAsync(m, ct)).ToArray();
            await Task.WhenAll(tasks);
        }

        private async Task InitializeModuleAsync(IBootstrapModule module, CancellationToken ct)
        {
            try
            {
                UnityEngine.Debug.Log($"[PFC] Initializing {module.ModuleName}...");

                var timeoutMs = (int)(_config.GetTimeoutForPhase(GetPhaseForPriority(module.Priority)) * 1000);
                using var timeoutCts = new CancellationTokenSource(timeoutMs);
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

                var success = await module.InitializeAsync(linkedCts.Token);

                if (!success)
                {
                    throw new Exception($"Module {module.ModuleName} returned failure");
                }

                UnityEngine.Debug.Log($"[PFC] {module.ModuleName} initialized successfully.");
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                HandleModuleFailure(module, new TimeoutException($"Module {module.ModuleName} timed out"));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                HandleModuleFailure(module, ex);
            }
        }

        private void HandleModuleFailure(IBootstrapModule module, Exception ex)
        {
            module.OnInitializationFailed();
            OnModuleError?.Invoke(module.ModuleName, ex);

            bool isCritical = _config.IsCriticalPriority(module.Priority);
            bool shouldFail = isCritical ? _config.FailOnCriticalModuleError : _config.FailOnOptionalModuleError;

            if (shouldFail)
            {
                throw new Exception($"Critical module {module.ModuleName} failed: {ex.Message}", ex);
            }

            UnityEngine.Debug.LogWarning($"[PFC] {module.ModuleName} failed but continuing: {ex.Message}");
        }

        private void UpdatePhase(int priority)
        {
            var newPhase = GetPhaseForPriority(priority);

            if (newPhase != CurrentPhase)
            {
                CurrentPhase = newPhase;
                OnPhaseChanged?.Invoke(newPhase);
            }
        }

        private BootstrapPhase GetPhaseForPriority(int priority)
        {
            return priority switch
            {
                <= 10 => BootstrapPhase.Config,
                <= 20 => BootstrapPhase.UGSCore,
                <= 30 => BootstrapPhase.Analytics,
                <= 40 => BootstrapPhase.RemoteConfig,
                <= 50 => BootstrapPhase.Ads,
                <= 60 => BootstrapPhase.Optional,
                _ => BootstrapPhase.Debug
            };
        }

        private bool IsDefinePresent(string define)
        {
            // Always return true — let modules attempt initialization and handle 
            // their own failures gracefully. The old approach used #if compile-time 
            // checks, but those were unreliable because PFC.Core assembly may not 
            // have the project's scripting defines applied at compile time (especially 
            // with local packages). Each module's service already has #if guards and 
            // stub fallbacks for when SDKs aren't present.
            return true;
        }

        /// <summary>
        /// Cancel ongoing initialization.
        /// </summary>
        public void CancelInitialization()
        {
            _cts?.Cancel();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Manually trigger bootstrap (if AutoInitialize is false).
        /// </summary>
        public static async Task StartAsync()
        {
            if (Instance == null)
            {
                var go = new GameObject("[PFC Bootstrap]");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<PFCBootstrap>();
            }

            await Instance.InitializeAsync();
        }
    }
}
