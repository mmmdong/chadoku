using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public sealed class RoomScreenView : MonoBehaviour, IRoomScreenView
    {
        // Roles run in order: Slot0.. / SlotSelected0.. per furniture slot, Item0.. per item tile.
        [SerializeField] StatefulComponent stateful;
        [SerializeField] RoomView room;
        [SerializeField] TileItemView[] tiles = new TileItemView[GameConfigAsset.ItemsPerSlot]; // fixed Tile instances, clicked as Item0..2

        readonly TileData[] shown = new TileData[GameConfigAsset.ItemsPerSlot];
        int shownCoins = -1;

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<int> SlotClicked => Observable.Merge(Enumerable.Range(0, GameConfigAsset.FurnitureSlots)
            .Select(i => stateful.OnClickAsObservable(ButtonRole.Slot0 + i).Select(_ => i)));
        public Observable<TileData> TileClicked => Observable.Merge(Enumerable.Range(0, GameConfigAsset.ItemsPerSlot)
            .Select(i => stateful.OnClickAsObservable(ButtonRole.Item0 + i).Select(_ => shown[i])));
        public RoomView Room => room;

        public void SetCoins(int coins) => stateful.GetText(TextRole.Coins).TMP.SetCoins(coins, ref shownCoins);

        public void SetSlot(int slot) => stateful.SetStateAsync(StateRole.SlotSelected0 + slot).Forget(); // the chosen tab is orange

        public void SetItems(IReadOnlyList<TileData> items)
        {
            for (var i = 0; i < tiles.Length; i++)
            {
                shown[i] = items[i];
                tiles[i].Bind(items[i]);
            }
        }
    }
}
