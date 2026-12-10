using System.Collections.Generic;
using System.Linq;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class RoomScreenView : MonoBehaviour, IRoomScreenView
    {
        static readonly Color TabOn = new Color(1f, 0.78f, 0.35f, 1f);

        [SerializeField] Button backButton;
        [SerializeField] RoomView room;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] Button[] slotTabs = new Button[GameConfigAsset.FurnitureSlots];
        [SerializeField] TileItemView[] tiles = new TileItemView[GameConfigAsset.ItemsPerSlot]; // fixed Tile instances (Button + TileItemView)

        readonly Subject<TileData> tileClicked = new Subject<TileData>();
        readonly TileData[] shown = new TileData[GameConfigAsset.ItemsPerSlot];
        int shownCoins = -1;

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<int> SlotClicked => Observable.Merge(slotTabs.Select((b, i) => b.OnClickAsObservable().Select(_ => i)));
        public Observable<TileData> TileClicked => tileClicked;
        public RoomView Room => room;

        void Awake()
        {
            for (var i = 0; i < tiles.Length; i++)
            {
                var index = i;
                tiles[i].GetComponent<Button>().onClick.AddListener(() => tileClicked.OnNext(shown[index]));
            }
        }

        void OnDestroy() => tileClicked.Dispose();

        public void SetCoins(int coins) => coinsText.SetCoins(coins, ref shownCoins);

        public void SetSlot(int slot)
        {
            for (var i = 0; i < slotTabs.Length; i++) slotTabs[i].image.color = i == slot ? TabOn : Color.white;
        }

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
