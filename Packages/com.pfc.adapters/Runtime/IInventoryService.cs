using System;
using System.Collections.Generic;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Interface for inventory service. Games can implement this to expose
    /// their existing inventory manager to other PFC services.
    /// </summary>
    public interface IInventoryService : IService
    {
        /// <summary>Get quantity of an item.</summary>
        int GetQuantity(string itemId);

        /// <summary>Add item(s) to inventory.</summary>
        bool Add(string itemId, int quantity = 1);

        /// <summary>Remove item(s) from inventory.</summary>
        bool Remove(string itemId, int quantity = 1);

        /// <summary>Check if inventory contains item.</summary>
        bool Has(string itemId, int quantity = 1);

        /// <summary>Get all items in inventory.</summary>
        IReadOnlyDictionary<string, int> GetAll();

        /// <summary>Equip an item.</summary>
        bool Equip(string itemId);

        /// <summary>Unequip an item.</summary>
        bool Unequip(string itemId);

        /// <summary>Check if item is equipped.</summary>
        bool IsEquipped(string itemId);

        /// <summary>Fired when inventory changes.</summary>
        event Action<string, int, int> OnItemChanged; // itemId, oldQuantity, newQuantity

        /// <summary>Fired when item is equipped/unequipped.</summary>
        event Action<string, bool> OnItemEquipped; // itemId, isEquipped
    }

    /// <summary>
    /// Base adapter for existing inventory managers.
    /// </summary>
    public abstract class InventoryServiceAdapter : IInventoryService
    {
        public virtual bool IsInitialized => true;

        public abstract int GetQuantity(string itemId);
        public abstract bool Add(string itemId, int quantity = 1);
        public abstract bool Remove(string itemId, int quantity = 1);
        public abstract bool Has(string itemId, int quantity = 1);
        public abstract IReadOnlyDictionary<string, int> GetAll();
        public abstract bool Equip(string itemId);
        public abstract bool Unequip(string itemId);
        public abstract bool IsEquipped(string itemId);

        public event Action<string, int, int> OnItemChanged;
        public event Action<string, bool> OnItemEquipped;

        protected void RaiseItemChanged(string itemId, int oldQuantity, int newQuantity)
        {
            OnItemChanged?.Invoke(itemId, oldQuantity, newQuantity);
        }

        protected void RaiseItemEquipped(string itemId, bool isEquipped)
        {
            OnItemEquipped?.Invoke(itemId, isEquipped);
        }
    }
}
