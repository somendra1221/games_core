using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using PFC.Core;

namespace PFC.Demo
{
    /// <summary>
    /// Panel that displays the initialization status of all registered PFC services.
    /// Uses ServiceLocator.GetAllServices().Values to dynamically discover services at runtime.
    /// </summary>
    public class ServiceStatusPanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Transform _statusContainer;
        [SerializeField] private GameObject _statusItemPrefab;
        [SerializeField] private Text _summaryText;

        [Header("Colors")]
        [SerializeField] private Color _initializedColor = Color.green;
        [SerializeField] private Color _notInitializedColor = Color.red;

        private Dictionary<string, StatusItem> _statusItems = new Dictionary<string, StatusItem>();

        private void Start()
        {
            RefreshStatus();
            InvokeRepeating(nameof(RefreshStatus), 1f, 2f);
        }

        private void OnDestroy()
        {
            CancelInvoke(nameof(RefreshStatus));
        }

        /// <summary>
        /// Refresh the status display by querying all registered services.
        /// </summary>
        public void RefreshStatus()
        {
            var services = ServiceLocator.GetAllServices().Values;
            int initializedCount = 0;
            int totalCount = services.Count();

            // Clear existing items if service list changed
            if (_statusItems.Count != totalCount && _statusContainer != null)
            {
                foreach (var item in _statusItems.Values)
                {
                    if (item.GameObject != null)
                        Destroy(item.GameObject);
                }
                _statusItems.Clear();
            }

            foreach (var service in services)
            {
                string serviceName = GetServiceDisplayName(service);
                bool isInitialized = service.IsInitialized;

                if (isInitialized)
                    initializedCount++;

                // Create or update status item
                if (_statusContainer != null && _statusItemPrefab != null)
                {
                    if (!_statusItems.TryGetValue(serviceName, out var item))
                    {
                        item = CreateStatusItem(serviceName);
                        _statusItems[serviceName] = item;
                    }

                    UpdateStatusItem(item, isInitialized);
                }
            }

            // Update summary text
            if (_summaryText != null)
            {
                _summaryText.text = $"Services: {initializedCount}/{totalCount} initialized";
            }
        }

        private string GetServiceDisplayName(IService service)
        {
            // Get the type name and clean it up
            var type = service.GetType();
            string name = type.Name;

            // Remove common suffixes
            if (name.EndsWith("Service"))
                name = name.Substring(0, name.Length - 7);

            // Add spaces before capitals (e.g., "CloudSave" -> "Cloud Save")
            var result = new System.Text.StringBuilder();
            foreach (char c in name)
            {
                if (char.IsUpper(c) && result.Length > 0)
                    result.Append(' ');
                result.Append(c);
            }

            return result.ToString();
        }

        private StatusItem CreateStatusItem(string serviceName)
        {
            var itemGO = _statusItemPrefab != null
                ? Instantiate(_statusItemPrefab, _statusContainer)
                : CreateDefaultStatusItem(serviceName);

            var item = new StatusItem
            {
                GameObject = itemGO,
                NameText = itemGO.GetComponentInChildren<Text>(),
                StatusImage = itemGO.transform.Find("StatusDot")?.GetComponent<Image>()
            };

            if (item.NameText != null)
            {
                item.NameText.text = serviceName;
            }

            return item;
        }

        private GameObject CreateDefaultStatusItem(string serviceName)
        {
            // Create a simple status item if no prefab is provided
            var go = new GameObject(serviceName + "Status");
            go.transform.SetParent(_statusContainer, false);

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200, 25);

            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 5;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;

            // Status dot
            var dotGO = new GameObject("StatusDot");
            dotGO.transform.SetParent(go.transform, false);
            var dotRect = dotGO.AddComponent<RectTransform>();
            dotRect.sizeDelta = new Vector2(15, 15);
            var dotImage = dotGO.AddComponent<Image>();
            dotImage.color = Color.gray;

            // Name text
            var textGO = new GameObject("Text");
            textGO.transform.SetParent(go.transform, false);
            var text = textGO.AddComponent<Text>();
            text.text = serviceName;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 14;
            text.color = Color.white;
            var textRect = textGO.GetComponent<RectTransform>();
            textRect.sizeDelta = new Vector2(180, 25);

            return go;
        }

        private void UpdateStatusItem(StatusItem item, bool isInitialized)
        {
            if (item.StatusImage != null)
            {
                item.StatusImage.color = isInitialized ? _initializedColor : _notInitializedColor;
            }
        }

        private class StatusItem
        {
            public GameObject GameObject;
            public Text NameText;
            public Image StatusImage;
        }
    }
}
