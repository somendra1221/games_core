using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Default PlayerPrefs-backed inventory service using JSON persistence.
    /// </summary>
    [Preserve]
    [Service(typeof(IInventoryService))]
    public class DefaultInventoryService : IInventoryService
    {
        public bool IsInitialized => true;

        public event Action<string, int, int> OnItemChanged;
        public event Action<string, bool> OnItemEquipped;

        private const string ItemsKey = "pfc_inventory_items";
        private const string EquippedKey = "pfc_inventory_equipped";

        private Dictionary<string, int> _items;
        private HashSet<string> _equipped;

        public DefaultInventoryService()
        {
            Load();
        }

        public int GetQuantity(string itemId)
        {
            return _items.TryGetValue(itemId, out var qty) ? qty : 0;
        }

        public bool Add(string itemId, int quantity = 1)
        {
            if (quantity <= 0) return false;

            var oldQty = GetQuantity(itemId);
            var newQty = oldQty + quantity;
            _items[itemId] = newQty;
            Save();

            UnityEngine.Debug.Log($"[PFC.Adapters] Inventory Add: {itemId} x{quantity}, qty: {oldQty} -> {newQty}");
            OnItemChanged?.Invoke(itemId, oldQty, newQty);
            return true;
        }

        public bool Remove(string itemId, int quantity = 1)
        {
            if (quantity <= 0) return false;

            var oldQty = GetQuantity(itemId);
            if (oldQty < quantity) return false;

            var newQty = oldQty - quantity;
            if (newQty <= 0)
            {
                _items.Remove(itemId);
                _equipped.Remove(itemId);
            }
            else
            {
                _items[itemId] = newQty;
            }

            Save();

            UnityEngine.Debug.Log($"[PFC.Adapters] Inventory Remove: {itemId} x{quantity}, qty: {oldQty} -> {newQty}");
            OnItemChanged?.Invoke(itemId, oldQty, newQty);
            return true;
        }

        public bool Has(string itemId, int quantity = 1)
        {
            return GetQuantity(itemId) >= quantity;
        }

        public IReadOnlyDictionary<string, int> GetAll()
        {
            return _items;
        }

        public bool Equip(string itemId)
        {
            if (!Has(itemId)) return false;
            if (_equipped.Contains(itemId)) return false;

            _equipped.Add(itemId);
            Save();

            UnityEngine.Debug.Log($"[PFC.Adapters] Inventory Equip: {itemId}");
            OnItemEquipped?.Invoke(itemId, true);
            return true;
        }

        public bool Unequip(string itemId)
        {
            if (!_equipped.Remove(itemId)) return false;

            Save();

            UnityEngine.Debug.Log($"[PFC.Adapters] Inventory Unequip: {itemId}");
            OnItemEquipped?.Invoke(itemId, false);
            return true;
        }

        public bool IsEquipped(string itemId)
        {
            return _equipped.Contains(itemId);
        }

        private void Load()
        {
            _items = new Dictionary<string, int>();
            _equipped = new HashSet<string>();

            var itemsJson = PlayerPrefs.GetString(ItemsKey, "");
            if (!string.IsNullOrEmpty(itemsJson))
            {
                try
                {
                    var data = JsonUtility.FromJson<InventorySaveData>(itemsJson);
                    if (data?.Keys != null && data?.Values != null)
                    {
                        for (int i = 0; i < data.Keys.Count && i < data.Values.Count; i++)
                        {
                            _items[data.Keys[i]] = data.Values[i];
                        }
                    }
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning($"[PFC.Adapters] Failed to load inventory: {ex.Message}");
                }
            }

            var equippedJson = PlayerPrefs.GetString(EquippedKey, "");
            if (!string.IsNullOrEmpty(equippedJson))
            {
                try
                {
                    var data = JsonUtility.FromJson<EquippedSaveData>(equippedJson);
                    if (data?.Items != null)
                    {
                        foreach (var item in data.Items)
                        {
                            _equipped.Add(item);
                        }
                    }
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning($"[PFC.Adapters] Failed to load equipped items: {ex.Message}");
                }
            }
        }

        private void Save()
        {
            var itemData = new InventorySaveData
            {
                Keys = new List<string>(_items.Keys),
                Values = new List<int>(_items.Values)
            };
            PlayerPrefs.SetString(ItemsKey, JsonUtility.ToJson(itemData));

            var equippedData = new EquippedSaveData
            {
                Items = new List<string>(_equipped)
            };
            PlayerPrefs.SetString(EquippedKey, JsonUtility.ToJson(equippedData));

            PlayerPrefs.Save();
        }

        [Serializable]
        private class InventorySaveData
        {
            public List<string> Keys;
            public List<int> Values;
        }

        [Serializable]
        private class EquippedSaveData
        {
            public List<string> Items;
        }
    }
}
