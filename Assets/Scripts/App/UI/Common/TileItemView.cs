using TMPro;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>Item prefab root (next to ListItem and a Button): one <see cref="TileData"/> card. Bind uses only serialized references.</summary>
    public sealed class TileItemView : MonoBehaviour, IListItemView<TileData>
    {
        static readonly Color Silhouette = new Color(0.16f, 0.15f, 0.2f, 1f);

        [SerializeField] Image card, icon;
        [SerializeField] GameObject selected, unknown, priceRow;
        [SerializeField] LocalizeStringEvent label, status;
        [SerializeField] TMP_Text price;

        public void Bind(TileData tile)
        {
            card.color = tile.Locked ? new Color(0.88f, 0.89f, 0.92f, 1f) : tile.Tint;
            icon.sprite = tile.Icon;
            icon.color = tile.Locked ? Silhouette : Color.white;
            selected.SetActive(tile.Selected);
            unknown.SetActive(tile.Locked);
            Set(label, tile.Locked ? null : tile.LabelKey, tile.LabelArgs);
            Set(status, tile.Locked ? null : tile.StatusKey);
            priceRow.SetActive(tile.Price > 0);
            price.text = tile.Price.ToString("N0");
        }

        static void Set(LocalizeStringEvent text, string key, object[] args = null)
        {
            text.gameObject.SetActive(key != null);
            if (key != null) text.SetKey(key, args);
        }
    }
}
