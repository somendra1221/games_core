using System;
using System.Collections.Generic;
using PFC.Core;

namespace PFC.Debug
{
    /// <summary>
    /// Interface for debug service.
    /// </summary>
    public interface IDebugService : IService
    {
        /// <summary>Whether debug overlay is currently visible.</summary>
        bool IsOverlayVisible { get; }

        /// <summary>Toggle debug overlay visibility.</summary>
        void ToggleOverlay();

        /// <summary>Show debug overlay.</summary>
        void ShowOverlay();

        /// <summary>Hide debug overlay.</summary>
        void HideOverlay();

        /// <summary>Register a debug command.</summary>
        void RegisterCommand(string name, string description, Action<string[]> handler);

        /// <summary>Execute a debug command.</summary>
        void ExecuteCommand(string commandLine);

        /// <summary>Log a debug message.</summary>
        void Log(string message, LogLevel level = LogLevel.Info);

        /// <summary>Get all registered commands.</summary>
        IReadOnlyList<DebugCommand> GetCommands();

        /// <summary>Get recent log entries.</summary>
        IReadOnlyList<LogEntry> GetLogEntries(int count = 100);

        /// <summary>Clear log entries.</summary>
        void ClearLog();

        /// <summary>Fired when overlay visibility changes.</summary>
        event Action<bool> OnOverlayVisibilityChanged;

        /// <summary>Fired when a log entry is added.</summary>
        event Action<LogEntry> OnLogEntryAdded;
    }

    /// <summary>
    /// Debug command definition.
    /// </summary>
    public class DebugCommand
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Action<string[]> Handler { get; set; }
    }

    /// <summary>
    /// Log entry.
    /// </summary>
    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; }
        public string StackTrace { get; set; }
    }

    /// <summary>
    /// Log level.
    /// </summary>
    public enum LogLevel
    {
        Debug,
        Info,
        Warning,
        Error
    }
}
