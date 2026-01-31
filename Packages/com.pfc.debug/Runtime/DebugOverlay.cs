using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PFC.Core;
using UnityEngine;

namespace PFC.Debug
{
    /// <summary>
    /// Debug overlay UI using IMGUI.
    /// </summary>
    public class DebugOverlay : MonoBehaviour
    {
        private IDebugService _debugService;
        private bool _isVisible;
        private string _commandInput = "";
        private Vector2 _logScrollPosition;
        private Vector2 _servicesScrollPosition;

        private float _fps;
        private float _fpsUpdateTimer;
        private int _frameCount;
        private bool _showFps = true;
        private bool _showMemory = true;

        private int _currentTab;
        private readonly string[] _tabs = { "Console", "Services", "Stats" };

        private GUIStyle _windowStyle;
        private GUIStyle _logStyle;
        private GUIStyle _commandStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _labelStyle;

        private Rect _windowRect = new Rect(20, 20, 600, 400);
        private readonly List<string> _commandHistory = new List<string>();
        private int _historyIndex = -1;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (ServiceLocator.TryGet<IDebugService>(out var debugService))
            {
                _debugService = debugService;
                _debugService.OnOverlayVisibilityChanged += OnVisibilityChanged;
                _isVisible = _debugService.IsOverlayVisible;
            }
        }

        private void OnDestroy()
        {
            if (_debugService != null)
            {
                _debugService.OnOverlayVisibilityChanged -= OnVisibilityChanged;
            }
        }

        private void OnVisibilityChanged(bool visible)
        {
            _isVisible = visible;
        }

        private void Update()
        {
            // Update FPS
            _frameCount++;
            _fpsUpdateTimer += Time.unscaledDeltaTime;
            if (_fpsUpdateTimer >= 0.5f)
            {
                _fps = _frameCount / _fpsUpdateTimer;
                _frameCount = 0;
                _fpsUpdateTimer = 0f;
            }

            // Toggle with backtick/tilde key
            if (Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.Tilde))
            {
                _debugService?.ToggleOverlay();
            }

            // Handle command history navigation
            if (_isVisible && Event.current != null)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow) && _commandHistory.Count > 0)
                {
                    _historyIndex = Mathf.Min(_historyIndex + 1, _commandHistory.Count - 1);
                    _commandInput = _commandHistory[_commandHistory.Count - 1 - _historyIndex];
                }
                else if (Input.GetKeyDown(KeyCode.DownArrow) && _historyIndex >= 0)
                {
                    _historyIndex--;
                    _commandInput = _historyIndex >= 0 ? _commandHistory[_commandHistory.Count - 1 - _historyIndex] : "";
                }
            }
        }

        private void OnGUI()
        {
            InitStyles();

            // Always show FPS/memory overlay in corner if enabled
            if (_showFps || _showMemory)
            {
                DrawStatsOverlay();
            }

            if (!_isVisible)
                return;

            _windowRect = GUI.Window(0, _windowRect, DrawDebugWindow, "PFC Debug Console", _windowStyle);
        }

        private void InitStyles()
        {
            if (_windowStyle != null) return;

            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                fontSize = 14
            };

            _logStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                richText = true
            };

            _commandStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 14
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12
            };
        }

        private void DrawStatsOverlay()
        {
            var sb = new StringBuilder();

            if (_showFps)
            {
                var color = _fps >= 55 ? "green" : _fps >= 30 ? "yellow" : "red";
                sb.Append($"<color={color}>FPS: {_fps:F0}</color>");
            }

            if (_showMemory)
            {
                if (sb.Length > 0) sb.Append("  |  ");
                var usedMB = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                sb.Append($"Mem: {usedMB:F0} MB");
            }

            if (sb.Length > 0)
            {
                var content = new GUIContent(sb.ToString());
                var style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    richText = true,
                    alignment = TextAnchor.UpperRight
                };

                var size = style.CalcSize(content);
                var rect = new Rect(Screen.width - size.x - 10, 10, size.x, size.y);

                // Background
                GUI.color = new Color(0, 0, 0, 0.5f);
                GUI.DrawTexture(new Rect(rect.x - 5, rect.y - 2, rect.width + 10, rect.height + 4), Texture2D.whiteTexture);
                GUI.color = Color.white;

                GUI.Label(rect, content, style);
            }
        }

        private void DrawDebugWindow(int windowId)
        {
            GUILayout.BeginVertical();

            // Tabs
            GUILayout.BeginHorizontal();
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (GUILayout.Toggle(_currentTab == i, _tabs[i], _buttonStyle, GUILayout.Width(80)))
                {
                    _currentTab = i;
                }
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", _buttonStyle, GUILayout.Width(25)))
            {
                _debugService?.HideOverlay();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // Tab content
            switch (_currentTab)
            {
                case 0:
                    DrawConsoleTab();
                    break;
                case 1:
                    DrawServicesTab();
                    break;
                case 2:
                    DrawStatsTab();
                    break;
            }

            GUILayout.EndVertical();

            GUI.DragWindow(new Rect(0, 0, _windowRect.width, 20));
        }

        private void DrawConsoleTab()
        {
            // Log area
            _logScrollPosition = GUILayout.BeginScrollView(_logScrollPosition, GUILayout.ExpandHeight(true));

            var entries = _debugService?.GetLogEntries(200) ?? new List<LogEntry>();
            foreach (var entry in entries)
            {
                var color = entry.Level switch
                {
                    LogLevel.Error => "red",
                    LogLevel.Warning => "yellow",
                    LogLevel.Debug => "gray",
                    _ => "white"
                };

                var time = entry.Timestamp.ToString("HH:mm:ss");
                GUILayout.Label($"<color={color}>[{time}] {entry.Message}</color>", _logStyle);
            }

            GUILayout.EndScrollView();

            // Command input
            GUILayout.BeginHorizontal();

            GUI.SetNextControlName("CommandInput");
            _commandInput = GUILayout.TextField(_commandInput, _commandStyle);

            if (GUILayout.Button("Send", _buttonStyle, GUILayout.Width(60)) ||
                (Event.current.isKey && Event.current.keyCode == KeyCode.Return && GUI.GetNameOfFocusedControl() == "CommandInput"))
            {
                if (!string.IsNullOrWhiteSpace(_commandInput))
                {
                    _debugService?.ExecuteCommand(_commandInput);
                    _commandHistory.Add(_commandInput);
                    _commandInput = "";
                    _historyIndex = -1;
                    _logScrollPosition.y = float.MaxValue; // Scroll to bottom
                }
            }

            if (GUILayout.Button("Clear", _buttonStyle, GUILayout.Width(50)))
            {
                _debugService?.ClearLog();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawServicesTab()
        {
            _servicesScrollPosition = GUILayout.BeginScrollView(_servicesScrollPosition);

            var services = ServiceLocator.GetAllServices();

            GUILayout.Label($"Registered Services: {services.Count}", _labelStyle);
            GUILayout.Space(10);

            foreach (var kvp in services.OrderBy(s => s.Key.Name))
            {
                GUILayout.BeginHorizontal();

                var status = kvp.Value.IsInitialized ? "<color=green>OK</color>" : "<color=red>Not Init</color>";
                GUILayout.Label($"{kvp.Key.Name}", _labelStyle, GUILayout.Width(200));
                GUILayout.Label(status, _logStyle, GUILayout.Width(80));
                GUILayout.Label(kvp.Value.GetType().Name, _labelStyle);

                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
        }

        private void DrawStatsTab()
        {
            GUILayout.BeginVertical();

            // FPS
            var color = _fps >= 55 ? "green" : _fps >= 30 ? "yellow" : "red";
            GUILayout.Label($"FPS: <color={color}>{_fps:F1}</color>", _logStyle);

            // Memory
            var totalMB = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f);
            var usedMB = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
            var gcMB = GC.GetTotalMemory(false) / (1024f * 1024f);

            GUILayout.Label($"Memory Reserved: {totalMB:F1} MB", _labelStyle);
            GUILayout.Label($"Memory Allocated: {usedMB:F1} MB", _labelStyle);
            GUILayout.Label($"GC Memory: {gcMB:F1} MB", _labelStyle);

            GUILayout.Space(10);

            // Platform info
            GUILayout.Label($"Platform: {Application.platform}", _labelStyle);
            GUILayout.Label($"Unity: {Application.unityVersion}", _labelStyle);
            GUILayout.Label($"Device: {SystemInfo.deviceModel}", _labelStyle);
            GUILayout.Label($"GPU: {SystemInfo.graphicsDeviceName}", _labelStyle);
            GUILayout.Label($"Quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]}", _labelStyle);

            GUILayout.Space(10);

            // Toggles
            GUILayout.BeginHorizontal();
            _showFps = GUILayout.Toggle(_showFps, "Show FPS Overlay", GUILayout.Width(150));
            _showMemory = GUILayout.Toggle(_showMemory, "Show Memory Overlay", GUILayout.Width(150));
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // Actions
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Force GC", _buttonStyle, GUILayout.Width(100)))
            {
                GC.Collect();
            }
            if (GUILayout.Button("Screenshot", _buttonStyle, GUILayout.Width(100)))
            {
                _debugService?.ExecuteCommand("screenshot");
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
        }
    }
}
