using UnityEngine.Scripting;
using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

namespace PFC.Connectivity
{
    /// <summary>
    /// Network connectivity monitoring service.
    /// </summary>
    [Preserve]
    [Service(typeof(IConnectivityService))]
    public class ConnectivityService : IConnectivityService
    {
        public bool IsInitialized { get; private set; }

        public bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;

        public ConnectionType ConnectionType
        {
            get
            {
                return Application.internetReachability switch
                {
                    NetworkReachability.ReachableViaLocalAreaNetwork => ConnectionType.WiFi,
                    NetworkReachability.ReachableViaCarrierDataNetwork => ConnectionType.Mobile,
                    NetworkReachability.NotReachable => ConnectionType.None,
                    _ => ConnectionType.Unknown
                };
            }
        }

        public event Action<bool> OnConnectivityChanged;
        public event Action<ConnectionType> OnConnectionTypeChanged;

        private bool _lastOnlineState;
        private ConnectionType _lastConnectionType;
        private ConnectivityMonitor _monitor;

        public ConnectivityService()
        {
            _lastOnlineState = IsOnline;
            _lastConnectionType = ConnectionType;
            StartMonitoring();
            IsInitialized = true;
        }

        private void StartMonitoring()
        {
            var go = new GameObject("[PFC Connectivity Monitor]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _monitor = go.AddComponent<ConnectivityMonitor>();
            _monitor.Initialize(this);
        }

        internal void CheckForChanges()
        {
            var currentOnline = IsOnline;
            var currentType = ConnectionType;

            if (currentOnline != _lastOnlineState)
            {
                _lastOnlineState = currentOnline;
                OnConnectivityChanged?.Invoke(currentOnline);
                UnityEngine.Debug.Log($"[PFC.Connectivity] Online status changed: {currentOnline}");
            }

            if (currentType != _lastConnectionType)
            {
                _lastConnectionType = currentType;
                OnConnectionTypeChanged?.Invoke(currentType);
                UnityEngine.Debug.Log($"[PFC.Connectivity] Connection type changed: {currentType}");
            }
        }

        public async Task<bool> WaitForConnectivityAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
        {
            if (IsOnline) return true;

            var tcs = new TaskCompletionSource<bool>();
            Action<bool> handler = null;

            handler = (online) =>
            {
                if (online)
                {
                    OnConnectivityChanged -= handler;
                    tcs.TrySetResult(true);
                }
            };

            OnConnectivityChanged += handler;

            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                cts.CancelAfter(timeout);

                using (cts.Token.Register(() =>
                {
                    OnConnectivityChanged -= handler;
                    tcs.TrySetResult(false);
                }))
                {
                    return await tcs.Task;
                }
            }
        }

        public async Task<bool> CheckConnectivityAsync()
        {
            // Ping a reliable endpoint to verify actual connectivity
            try
            {
                using var request = UnityEngine.Networking.UnityWebRequest.Head("https://www.google.com");
                request.timeout = 5;
                var operation = request.SendWebRequest();

                while (!operation.isDone)
                {
                    await Task.Yield();
                }

                return request.result == UnityEngine.Networking.UnityWebRequest.Result.Success;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// MonoBehaviour to poll connectivity status.
    /// </summary>
    internal class ConnectivityMonitor : MonoBehaviour
    {
        private ConnectivityService _service;
        private float _checkInterval = 1f;
        private float _timer;

        public void Initialize(ConnectivityService service)
        {
            _service = service;
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer >= _checkInterval)
            {
                _timer = 0f;
                _service?.CheckForChanges();
            }
        }
    }
}
