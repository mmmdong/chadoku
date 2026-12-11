using System;
using R3;
using StatefulUI.Runtime.Core;
using UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>Back button + a Gpm InfiniteScroll grid of Tile items: shared by the Event and Two-Cat screens.</summary>
    public abstract class LevelListScreenView : MonoBehaviour, ILevelListView
    {
        [SerializeField] protected StatefulComponent stateful;
        [SerializeField] ScrollRect tileList;

        ListView<TileData> list;
        ListView<TileData> List => list ??= new ListView<TileData>(tileList);

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<TileData> TileClicked => List.ItemClicked.Select(e => e.Item);

        public IDisposable BindTiles(ReactiveList<TileData> tiles) => List.Bind(tiles);

        void OnDestroy() => list?.Dispose();
    }
}
