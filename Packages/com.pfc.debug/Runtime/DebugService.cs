using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Linq;
using PFC.Core;
using UnityEngine;

namespace PFC.Debug
{
    /// <summary>
    /// Debug service implementation.
    /// </summary>
    [Preserve]
    [Service(typeof(IDebugService))]
    public class DebugService : IDebugService
    {
        public bool IsInitialized { get; private set; }
        public bool IsOverlayVisible { get; private set; }

        public event Action<bool> OnOverlayVisibilityChanged;
        public event Action<LogEntry> OnLogEntryAdded;

        private readonly List<DebugCommand> _commands = new List<DebugCommand>();
        private readonly List<LogEntry> _logEntries = new List<LogEntry>();
        private readonly int _maxLogEntries = 1000;

        public DebugService()
        {
            RegisterBuiltInCommands();
            Application.logMessageReceived += OnUnityLog;
            IsInitialized = true;
        }

        private void RegisterBuiltInCommands()
        {
            RegisterCommand("help", "Show all available commands", args =>
            {
                Log("Available commands:", LogLevel.Info);
                foreach (var cmd in _commands.OrderBy(c => c.Name))
                {
                    Log($"  {cmd.Name} - {cmd.Description}", LogLevel.Info);
                }
            });

            RegisterCommand("clear", "Clear the console log", args =>
            {
                ClearLog();
            });

            RegisterCommand("services", "List all registered services", args =>
            {
                Log("Registered services:", LogLevel.Info);
                var services = ServiceLocator.GetAllServices();
                foreach (var kvp in services)
                {
                    var status = kvp.Value.IsInitialized ? "OK" : "Not Initialized";
                    Log($"  {kvp.Key.Name}: {status}", LogLevel.Info);
                }
            });

            RegisterCommand("fps", "Toggle FPS display", args =>
            {
                Log("FPS display toggled (handled by DebugOverlay)", LogLevel.Info);
            });

            RegisterCommand("memory", "Show memory usage", args =>
            {
                var totalMB = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f);
                var usedMB = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                Log($"Memory: {usedMB:F1} MB used / {totalMB:F1} MB reserved", LogLevel.Info);
            });

            RegisterCommand("gc", "Force garbage collection", args =>
            {
                var before = GC.GetTotalMemory(false) / (1024f * 1024f);
                GC.Collect();
                var after = GC.GetTotalMemory(true) / (1024f * 1024f);
                Log($"GC: {before:F1} MB -> {after:F1} MB (freed {before - after:F1} MB)", LogLevel.Info);
            });

            RegisterCommand("timescale", "Set time scale (e.g., timescale 0.5)", args =>
            {
                if (args.Length > 0 && float.TryParse(args[0], out var scale))
                {
                    Time.timeScale = Mathf.Clamp(scale, 0f, 10f);
                    Log($"Time scale set to {Time.timeScale}", LogLevel.Info);
                }
                else
                {
                    Log($"Current time scale: {Time.timeScale}", LogLevel.Info);
                }
            });

            RegisterCommand("quality", "Set quality level (e.g., quality 2)", args =>
            {
                if (args.Length > 0 && int.TryParse(args[0], out var level))
                {
                    level = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
                    QualitySettings.SetQualityLevel(level);
                    Log($"Quality set to: {QualitySettings.names[level]}", LogLevel.Info);
                }
                else
                {
                    Log($"Current quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]} ({QualitySettings.GetQualityLevel()})", LogLevel.Info);
                    Log($"Available: {string.Join(", ", QualitySettings.names)}", LogLevel.Info);
                }
            });

            RegisterCommand("screenshot", "Take a screenshot", args =>
            {
                var filename = $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                var path = System.IO.Path.Combine(Application.persistentDataPath, filename);
                ScreenCapture.CaptureScreenshot(path);
                Log($"Screenshot saved: {path}", LogLevel.Info);
            });

            RegisterCommand("version", "Show version info", args =>
            {
                Log($"App: {Application.productName} v{Application.version}", LogLevel.Info);
                Log($"Unity: {Application.unityVersion}", LogLevel.Info);
                Log($"Platform: {Application.platform}", LogLevel.Info);
            });

            // Note: Service-specific debug commands (save.reset, ads.test, analytics.test)
            // can be registered by those packages in their own initialization
        }

        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            var level = type switch
            {
                LogType.Error => LogLevel.Error,
                LogType.Exception => LogLevel.Error,
                LogType.Warning => LogLevel.Warning,
                LogType.Assert => LogLevel.Warning,
                _ => LogLevel.Debug
            };

            // Only capture errors and warnings from Unity
            if (level >= LogLevel.Warning)
            {
                AddLogEntry(new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Level = level,
                    Message = condition,
                    StackTrace = stackTrace
                });
            }
        }

        public void ToggleOverlay()
        {
            if (IsOverlayVisible)
                HideOverlay();
            else
                ShowOverlay();
        }

        public void ShowOverlay()
        {
            IsOverlayVisible = true;
            OnOverlayVisibilityChanged?.Invoke(true);
        }

        public void HideOverlay()
        {
            IsOverlayVisible = false;
            OnOverlayVisibilityChanged?.Invoke(false);
        }

        public void RegisterCommand(string name, string description, Action<string[]> handler)
        {
            if (_commands.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                UnityEngine.Debug.LogWarning($"[PFC.Debug] Command '{name}' already registered, overwriting.");
                _commands.RemoveAll(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            }

            _commands.Add(new DebugCommand
            {
                Name = name.ToLower(),
                Description = description,
                Handler = handler
            });
        }

        public void ExecuteCommand(string commandLine)
        {
            if (string.IsNullOrWhiteSpace(commandLine))
                return;

            Log($"> {commandLine}", LogLevel.Debug);

            var parts = commandLine.Trim().Split(' ');
            var commandName = parts[0].ToLower();
            var args = parts.Skip(1).ToArray();

            var command = _commands.FirstOrDefault(c => c.Name == commandName);
            if (command != null)
            {
                try
                {
                    command.Handler(args);
                }
                catch (Exception ex)
                {
                    Log($"Command error: {ex.Message}", LogLevel.Error);
                }
            }
            else
            {
                Log($"Unknown command: {commandName}. Type 'help' for available commands.", LogLevel.Warning);
            }
        }

        public void Log(string message, LogLevel level = LogLevel.Info)
        {
            AddLogEntry(new LogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            });
        }

        private void AddLogEntry(LogEntry entry)
        {
            _logEntries.Add(entry);

            // Trim old entries
            while (_logEntries.Count > _maxLogEntries)
            {
                _logEntries.RemoveAt(0);
            }

            OnLogEntryAdded?.Invoke(entry);
        }

        public IReadOnlyList<DebugCommand> GetCommands() => _commands.AsReadOnly();

        public IReadOnlyList<LogEntry> GetLogEntries(int count = 100)
        {
            return _logEntries.TakeLast(count).ToList().AsReadOnly();
        }

        public void ClearLog()
        {
            _logEntries.Clear();
            Log("Log cleared", LogLevel.Info);
        }
    }
}
