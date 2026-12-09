using Gpm.Ui;
using UnityEngine.UI;

namespace UIFramework
{
    /// <summary>
    /// GPM bridge on the item prefab ROOT, next to an <see cref="IListItemView{T}"/>. A Button on the root, if any, raises ListView.ItemClicked.
    /// </summary>
    public sealed class ListItem : InfiniteScrollItem
    {
        void Awake()
        {
            var button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(OnSelect);
        }

        public override void UpdateData(InfiniteScrollData scrollData)
        {
            base.UpdateData(scrollData);
            ((ListItemData)scrollData).BindTo(gameObject);
        }
    }
}
