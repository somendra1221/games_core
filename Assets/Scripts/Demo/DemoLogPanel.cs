using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PFC.Demo
{
    /// <summary>
    /// Log panel for displaying demo results and messages.
    /// </summary>
    public class DemoLogPanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text _logText;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Button _clearButton;
        [SerializeField] private Button _toggleButton;
        [SerializeField] private GameObject _logContent;

        [Header("Settings")]
        [SerializeField] private int _maxEntries = 100;
        [SerializeField] private bool _autoScroll = true;

        private List<LogEntry> _entries = new List<LogEntry>();
        private StringBuilder _stringBuilder = new StringBuilder();
        private bool _isExpanded = true;

        public static DemoLogPanel Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            // Auto-discover references if not set in inspector
            if (_logText == null)
                _logText = GetComponentInChildren<Text>(true);

            if (_scrollRect == null)
                _scrollRect = GetComponentInChildren<ScrollRect>(true);

            if (_logContent == null)
            {
                // Try to find the log content container (the scroll view's content area or the scroll view itself)
                var scrollView = GetComponentInChildren<ScrollRect>(true);
                if (scrollView != null)
                    _logContent = scrollView.gameObject;
            }

            if (_clearButton == null)
            {
                // Try to find a button named "Clear" in children
                foreach (var btn in GetComponentsInChildren<Button>(true))
                {
                    if (btn.gameObject.name.ToLower().Contains("clear"))
                    {
                        _clearButton = btn;
                        break;
                    }
                }
            }

            if (_clearButton != null)
                _clearButton.onClick.AddListener(Clear);

            if (_toggleButton != null)
                _toggleButton.onClick.AddListener(Toggle);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Log an info message.
        /// </summary>
        public void LogInfo(string message)
        {
            AddEntry(message, LogType.Info);
        }

        /// <summary>
        /// Log a success message.
        /// </summary>
        public void LogSuccess(string message)
        {
            AddEntry(message, LogType.Success);
        }

        /// <summary>
        /// Log an error message.
        /// </summary>
        public void LogError(string message)
        {
            AddEntry(message, LogType.Error);
        }

        /// <summary>
        /// Log a warning message.
        /// </summary>
        public void LogWarning(string message)
        {
            AddEntry(message, LogType.Warning);
        }

        /// <summary>
        /// Clear all log entries.
        /// </summary>
        public void Clear()
        {
            _entries.Clear();
            UpdateDisplay();
        }

        /// <summary>
        /// Toggle the log panel visibility.
        /// </summary>
        public void Toggle()
        {
            _isExpanded = !_isExpanded;
            if (_logContent != null)
                _logContent.SetActive(_isExpanded);
        }

        private void AddEntry(string message, LogType type)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Message = message,
                Type = type
            };

            _entries.Add(entry);

            // Remove old entries if exceeding max
            while (_entries.Count > _maxEntries)
            {
                _entries.RemoveAt(0);
            }

            UpdateDisplay();

            // Also log to Unity console
            switch (type)
            {
                case LogType.Error:
                    UnityEngine.Debug.LogError($"[Demo] {message}");
                    break;
                case LogType.Warning:
                    UnityEngine.Debug.LogWarning($"[Demo] {message}");
                    break;
                default:
                    UnityEngine.Debug.Log($"[Demo] {message}");
                    break;
            }
        }

        private void UpdateDisplay()
        {
            if (_logText == null) return;

            _stringBuilder.Clear();

            foreach (var entry in _entries)
            {
                string color = entry.Type switch
                {
                    LogType.Success => "#00FF00",
                    LogType.Error => "#FF0000",
                    LogType.Warning => "#FFFF00",
                    _ => "#FFFFFF"
                };

                _stringBuilder.AppendLine($"<color=#888888>[{entry.Timestamp:HH:mm:ss}]</color> <color={color}>{entry.Message}</color>");
            }

            _logText.text = _stringBuilder.ToString();

            // Auto-scroll to bottom
            if (_autoScroll && _scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                _scrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private enum LogType
        {
            Info,
            Success,
            Error,
            Warning
        }

        private struct LogEntry
        {
            public DateTime Timestamp;
            public string Message;
            public LogType Type;
        }
    }
}
