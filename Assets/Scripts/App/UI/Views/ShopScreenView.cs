using System;
using System.Linq;
using Nyangjari.Core;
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

        [SerializeField] Button backButton, furnitureTab, hintsTab;
        [SerializeField] ScrollRect tileList; // Gpm InfiniteScroll grid of Tile items
        [SerializeField] GameObject hintPanel;
        [SerializeField] TMP_Text coinsText;
        // One pack row per HintKind (X, cat, think).
        [SerializeField] Button[] buyHintsButtons;
        [SerializeField] LocalizeStringEvent[] hintNames;  // "shop_hint_name" / "shop_cathint_name" / "shop_thinkhint_name": X 힌트 +{0}
        [SerializeField] LocalizeStringEvent[] hintStocks; // "shop_hint_stock": 보유 중 {0}개
        [SerializeField] LocalizeStringEvent[] hintBuys;   // "shop_hint_buy": {0} 코인

        ListView<TileData> list;
        int shownCoins = -1;
        ListView<TileData> List => list ??= new ListView<TileData>(tileList);

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<ShopTab> TabClicked => Observable.Merge(
            furnitureTab.OnClickAsObservable().Select(_ => ShopTab.Furniture),
            hintsTab.OnClickAsObservable().Select(_ => ShopTab.Hints));
        public Observable<TileData> TileClicked => List.ItemClicked.Select(e => e.Item);
        public Observable<HintKind> BuyHintsClicked =>
            Observable.Merge(buyHintsButtons.Select((b, i) => b.OnClickAsObservable().Select(_ => (HintKind)i)));

        public IDisposable BindTiles(ReactiveList<TileData> tiles) => List.Bind(tiles);

        public void SetCoins(int coins) => coinsText.SetCoins(coins, ref shownCoins);

        public void SetTab(ShopTab tab)
        {
            tileList.gameObject.SetActive(tab == ShopTab.Furniture);
            hintPanel.SetActive(tab == ShopTab.Hints);
            furnitureTab.image.color = tab == ShopTab.Furniture ? TabOn : Color.white;
            hintsTab.image.color = tab == ShopTab.Hints ? TabOn : Color.white;
        }

        public void SetHints(HintKind kind, int packSize, int cost, int stock, bool affordable)
        {
            var i = (int)kind;
            hintNames[i].Format(packSize);
            hintStocks[i].Format(stock);
            hintBuys[i].Format(cost);
            buyHintsButtons[i].interactable = affordable;
            buyHintsButtons[i].GetComponent<Outline>().enabled = affordable; // the disabled tint is see-through
        }

        void OnDestroy() => list?.Dispose();
    }
}
