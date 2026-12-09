using System;
using R3;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class CollectionScreenView : MonoBehaviour, ICollectionScreenView
    {
        [SerializeField] Button backButton, openBoxButton;
        [SerializeField] ScrollRect tileList; // Gpm InfiniteScroll grid of Tile items
        [SerializeField] LocalizeStringEvent header;  // "collection_title": 컬렉션 {0}/{1}
        [SerializeField] LocalizeStringEvent openBoxLabel; // "collection_openbox": 상자 열기 ({0})

        ListView<TileData> list;
        ListView<TileData> List => list ??= new ListView<TileData>(tileList);

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<Unit> OpenBoxClicked => openBoxButton.OnClickAsObservable();
        public Observable<TileData> TileClicked => List.ItemClicked.Select(e => e.Item);

        public IDisposable BindTiles(ReactiveList<TileData> tiles) => List.Bind(tiles);

        public void SetHeader(int owned, int total) => header.Format(owned, total);

        public void SetBoxes(int pending)
        {
            openBoxButton.gameObject.SetActive(pending > 0);
            openBoxLabel.Format(pending);
        }

        void OnDestroy() => list?.Dispose();
    }
}
