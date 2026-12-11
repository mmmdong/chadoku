using System;
using Coffee.UIExtensions;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace UIFramework.Samples
{
    public sealed class InventoryScreenView : MonoBehaviour, IInventoryScreenView
    {
        [SerializeField] Button addButton;
        [SerializeField] Button removeButton;
        [SerializeField] ScrollRect itemList;
        [SerializeField] UIParticle addEffect;

        ListView<ItemData> list;
        ListView<ItemData> List => list ??= new ListView<ItemData>(itemList);

        public Observable<Unit> AddClicked => addButton.OnClickAsObservable();
        public Observable<Unit> RemoveClicked => removeButton.OnClickAsObservable();
        public Observable<(int Index, ItemData Item)> ItemClicked => List.ItemClicked;

        public IDisposable BindItems(ReactiveList<ItemData> items) => List.Bind(items);

        public void ScrollTo(int index) => List.ScrollTo(index);

        // Restarts only a stopped/paused burst; a repeat click during the burst keeps it running.
        public void PlayAddEffect() => addEffect.Play();

        void OnDestroy() => list?.Dispose();
    }
}
