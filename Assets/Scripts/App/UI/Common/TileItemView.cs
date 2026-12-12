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
        [SerializeField] Image card, icon;
        [SerializeField] GameObject selected, unknown, priceRow;
        [SerializeField] LocalizeStringEvent label, status;
        [SerializeField] TMP_Text price;
        [SerializeField] Sprite unknownCat; // a locked cat: the shared pose as a cream silhouette

        public void Bind(TileData tile)
        {
            card.color = tile.Locked ? Color.Lerp(tile.Tint, Color.white, .4f) : tile.Tint; // a paler rarity colour hints what hides there
            icon.sprite = tile.Locked ? unknownCat : tile.Icon;
            selected.SetActive(tile.Selected);
            unknown.SetActive(tile.Locked);
            Set(label, tile.Locked ? "collection_unknown" : tile.LabelKey, tile.LabelArgs);
            Set(status, tile.StatusKey);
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
