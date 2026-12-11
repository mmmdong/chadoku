using System;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class CollectionScreenView : MonoBehaviour, ICollectionScreenView
    {
        [SerializeField] StatefulComponent stateful;
        [SerializeField] ScrollRect tileList; // Gpm InfiniteScroll grid of Tile items

        ListView<TileData> list;
        ListView<TileData> List => list ??= new ListView<TileData>(tileList);

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<Unit> OpenBoxClicked => stateful.OnClickAsObservable(ButtonRole.OpenBox);
        public Observable<TileData> TileClicked => List.ItemClicked.Select(e => e.Item);

        public IDisposable BindTiles(ReactiveList<TileData> tiles) => List.Bind(tiles);

        public void SetHeader(int owned, int total) => stateful.Label(TextRole.Title).Format(owned, total); // "collection_title": 컬렉션 {0}/{1}

        public void SetBoxes(int pending)
        {
            stateful.GetButton(ButtonRole.OpenBox).Button.gameObject.SetActive(pending > 0);
            stateful.Label(TextRole.OpenBoxLabel).Format(pending); // "collection_openbox": 상자 열기 ({0})
        }

        void OnDestroy() => list?.Dispose();
    }
}
