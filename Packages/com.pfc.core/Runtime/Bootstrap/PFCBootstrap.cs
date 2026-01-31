using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PFC.Core.Bootstrap
{
    /// <summary>
    /// Main bootstrap orchestrator for PFC services.
    /// Handles initialization order, async init, and module discovery.
    /// </summary>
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
                Debug.LogWarning("[PFC] BootstrapConfig not found in Resources. Using defaults.");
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

                CurrentPhase = BootstrapPhase.Complete;
                Debug.Log("[PFC] Bootstrap complete. All services ready.");
                OnServicesReady?.Invoke();
                OnBootstrapComplete?.Invoke(true);
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[PFC] Bootstrap cancelled.");
                CurrentPhase = BootstrapPhase.Failed;
                OnBootstrapComplete?.Invoke(false);
            }
            catch (Exception ex)
            {
                CurrentPhase = BootstrapPhase.Failed;
                LastError = ex.Message;
                Debug.LogError($"[PFC] Bootstrap failed: {ex}");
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
                    Debug.Log($"[PFC] Discovered module: {module.ModuleName} (priority {module.Priority})");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PFC] Failed to create module {type.Name}: {ex.Message}");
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
                    Debug.Log($"[PFC] Skipping {module.ModuleName} - define {module.RequiredDefine} not set");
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
                Debug.Log($"[PFC] Initializing {module.ModuleName}...");

                var timeoutMs = (int)(_config.GetTimeoutForPhase(GetPhaseForPriority(module.Priority)) * 1000);
                using var timeoutCts = new CancellationTokenSource(timeoutMs);
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

                var success = await module.InitializeAsync(linkedCts.Token);

                if (!success)
                {
                    throw new Exception($"Module {module.ModuleName} returned failure");
                }

                Debug.Log($"[PFC] {module.ModuleName} initialized successfully.");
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

            Debug.LogWarning($"[PFC] {module.ModuleName} failed but continuing: {ex.Message}");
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
            if (string.IsNullOrEmpty(define)) return true;

            // Check known defines at compile time
#if PFC_UGS
            if (define == "PFC_UGS") return true;
#endif
#if PFC_APPODEAL
            if (define == "PFC_APPODEAL") return true;
#endif
#if PFC_IAP
            if (define == "PFC_IAP") return true;
#endif
#if PFC_REVIEW
            if (define == "PFC_REVIEW") return true;
#endif
#if PFC_NOTIFS
            if (define == "PFC_NOTIFS") return true;
#endif
#if PFC_UPDATE
            if (define == "PFC_UPDATE") return true;
#endif
#if PFC_DEBUG
            if (define == "PFC_DEBUG") return true;
#endif

            return false;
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
