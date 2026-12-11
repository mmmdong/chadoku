using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using Nyangjari.Core;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class ShopScreenView : MonoBehaviour, IShopScreenView
    {
        // One pack row per HintKind (X, cat, think).
        static readonly ButtonRole[] BuyButtons = { ButtonRole.BuyXHints, ButtonRole.BuyCatHints, ButtonRole.BuyThinkHints };
        static readonly TextRole[] HintNames = { TextRole.XHintName, TextRole.CatHintName, TextRole.ThinkHintName };     // "shop_hint_name" / "shop_cathint_name" / "shop_thinkhint_name": X 힌트 +{0}
        static readonly TextRole[] HintStocks = { TextRole.XHintStock, TextRole.CatHintStock, TextRole.ThinkHintStock }; // "shop_hint_stock": 보유 중 {0}개
        static readonly TextRole[] HintBuys = { TextRole.XHintBuy, TextRole.CatHintBuy, TextRole.ThinkHintBuy };         // "shop_hint_buy": {0} 코인
        // Unaffordable also drops the outline: the disabled tint is see-through.
        static readonly StateRole[] Affordable = { StateRole.XHintsAffordable, StateRole.CatHintsAffordable, StateRole.ThinkHintsAffordable };
        static readonly StateRole[] Unaffordable = { StateRole.XHintsUnaffordable, StateRole.CatHintsUnaffordable, StateRole.ThinkHintsUnaffordable };

        [SerializeField] StatefulComponent stateful;
        [SerializeField] ScrollRect tileList; // Gpm InfiniteScroll grid of Tile items

        ListView<TileData> list;
        int shownCoins = -1;
        ListView<TileData> List => list ??= new ListView<TileData>(tileList);

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<ShopTab> TabClicked => Observable.Merge(
            stateful.OnClickAsObservable(ButtonRole.FurnitureTab).Select(_ => ShopTab.Furniture),
            stateful.OnClickAsObservable(ButtonRole.HintsTab).Select(_ => ShopTab.Hints));
        public Observable<TileData> TileClicked => List.ItemClicked.Select(e => e.Item);
        public Observable<HintKind> BuyHintsClicked =>
            Observable.Merge(BuyButtons.Select((role, i) => stateful.OnClickAsObservable(role).Select(_ => (HintKind)i)));

        public IDisposable BindTiles(ReactiveList<TileData> tiles) => List.Bind(tiles);

        public void SetCoins(int coins) => stateful.GetText(TextRole.Coins).TMP.SetCoins(coins, ref shownCoins);

        // Shows the tile grid or the hint packs and turns the chosen tab orange.
        public void SetTab(ShopTab tab) => stateful.SetStateAsync(tab == ShopTab.Furniture ? StateRole.TabFurniture : StateRole.TabHints).Forget();

        public void SetHints(HintKind kind, int packSize, int cost, int stock, bool affordable)
        {
            var i = (int)kind;
            stateful.Label(HintNames[i]).Format(packSize);
            stateful.Label(HintStocks[i]).Format(stock);
            stateful.Label(HintBuys[i]).Format(cost);
            stateful.SetStateAsync(affordable ? Affordable[i] : Unaffordable[i]).Forget();
        }

        void OnDestroy() => list?.Dispose();
    }
}
