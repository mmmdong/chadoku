using System;
using R3;
using TMPro;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class ShopScreenView : MonoBehaviour, IShopScreenView
    {
        static readonly Color TabOn = new Color(1f, 0.78f, 0.35f, 1f);

        [SerializeField] Button backButton, furnitureTab, hintsTab, buyHintsButton;
        [SerializeField] ScrollRect tileList; // Gpm InfiniteScroll grid of Tile items
        [SerializeField] GameObject hintPanel;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] LocalizeStringEvent hintName;  // "shop_hint_name": X 힌트 +{0}
        [SerializeField] LocalizeStringEvent hintStock; // "shop_hint_stock": 보유 중 {0}개
        [SerializeField] LocalizeStringEvent hintBuy;   // "shop_hint_buy": {0} 코인

        ListView<TileData> list;
        ListView<TileData> List => list ??= new ListView<TileData>(tileList);

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<ShopTab> TabClicked => Observable.Merge(
            furnitureTab.OnClickAsObservable().Select(_ => ShopTab.Furniture),
            hintsTab.OnClickAsObservable().Select(_ => ShopTab.Hints));
        public Observable<TileData> TileClicked => List.ItemClicked.Select(e => e.Item);
        public Observable<Unit> BuyHintsClicked => buyHintsButton.OnClickAsObservable();

        public IDisposable BindTiles(ReactiveList<TileData> tiles) => List.Bind(tiles);

        public void SetCoins(int coins) => coinsText.text = coins.ToString("N0");

        public void SetTab(ShopTab tab)
        {
            tileList.gameObject.SetActive(tab == ShopTab.Furniture);
            hintPanel.SetActive(tab == ShopTab.Hints);
            furnitureTab.image.color = tab == ShopTab.Furniture ? TabOn : Color.white;
            hintsTab.image.color = tab == ShopTab.Hints ? TabOn : Color.white;
        }

        public void SetHints(int packSize, int cost, int stock, bool affordable)
        {
            hintName.Format(packSize);
            hintStock.Format(stock);
            hintBuy.Format(cost);
            buyHintsButton.interactable = affordable;
        }

        void OnDestroy() => list?.Dispose();
    }
}
