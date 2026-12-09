using R3;

namespace UIFramework.Samples
{
    /// <summary>View-safe item DTO.</summary>
    public sealed class ItemData
    {
        public ItemData(int id, string name, int quantity, bool favorite)
        {
            Id = id;
            Name = name;
            Quantity = quantity;
            Favorite = favorite;
        }

        public int Id { get; }
        public string Name { get; }
        public int Quantity { get; }
        public bool Favorite { get; }
    }

    public sealed class InventoryModel
    {
        int nextId;

        public InventoryModel()
        {
            for (var i = 0; i < 1000; i++) Add();
            ItemCount = new ReactiveProperty<int>(Items.Count);
            Items.Changes.Subscribe(_ => ItemCount.Value = Items.Count);
        }

        public ReactiveList<ItemData> Items { get; } = new ReactiveList<ItemData>();
        public ReactiveProperty<int> ItemCount { get; }

        public void Add()
        {
            Items.Add(new ItemData(nextId, "Item " + nextId, nextId % 10 + 1, false));
            nextId++;
        }

        public void RemoveFirst()
        {
            if (Items.Count > 0) Items.RemoveAt(0);
        }

        public void Remove(int id)
        {
            var index = IndexOf(id);
            if (index >= 0) Items.RemoveAt(index);
        }

        /// <summary>Replaces the item (one Replace change) so bound lists refresh.</summary>
        public void SetFavorite(int id, bool favorite)
        {
            var index = IndexOf(id);
            if (index < 0) return;
            var item = Items[index];
            Items[index] = new ItemData(item.Id, item.Name, item.Quantity, favorite);
        }

        int IndexOf(int id)
        {
            for (var i = 0; i < Items.Count; i++)
                if (Items[i].Id == id) return i;
            return -1;
        }
    }
}
