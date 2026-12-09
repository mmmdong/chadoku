using UnityEngine;
using UnityEngine.UI;

namespace UIFramework.Samples
{
    /// <summary>Sits on the item prefab root next to ListItem. Bind uses only serialized references (no Awake state).</summary>
    public sealed class InventoryItemView : MonoBehaviour, IListItemView<ItemData>
    {
        [SerializeField] Text label;

        public void Bind(ItemData item) =>
            label.text = item.Name + "  x" + item.Quantity + (item.Favorite ? "  (favorite)" : "");
    }
}
