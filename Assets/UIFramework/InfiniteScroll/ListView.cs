using System;
using Gpm.Ui;
using R3;
using UnityEngine;

namespace UIFramework
{
    /// <summary>
    /// Implement on a MonoBehaviour on the item prefab ROOT, next to <see cref="ListItem"/>.
    /// Bind must not rely on Awake/Start: GPM binds a fresh clone before activating it.
    /// </summary>
    public interface IListItemView<in T>
    {
        void Bind(T item);
    }

    /// <summary>
    /// Binding-only adapter from a <see cref="ReactiveList{T}"/> to a GPM InfiniteScroll. GPM's data list is the store:
    /// each change maps 1:1 onto InsertData/RemoveData/UpdateData/ClearData by data index (== list index).
    /// SetFilter is unsupported on a ListView-managed scroll: ClearData (Bind, Reset) drops it.
    /// </summary>
    public sealed class ListView<T> : IDisposable
    {
        readonly InfiniteScroll scroll;
        readonly Subject<(int Index, T Item)> clicked = new Subject<(int Index, T Item)>();
        IDisposable binding;

        public ListView(Component scrollHost)
        {
            if (scrollHost == null) throw new ArgumentNullException(nameof(scrollHost));
            scroll = scrollHost.GetComponent<InfiniteScroll>();
            if (scroll == null) throw new InvalidOperationException($"'{scrollHost.name}' has no Gpm.Ui.InfiniteScroll component.");
            scroll.AddSelectCallback(OnSelect);
        }

        public Observable<(int Index, T Item)> ItemClicked => clicked;

        /// <summary>Replaces the content with <paramref name="list"/> and follows its changes. Disposes any previous binding.</summary>
        public IDisposable Bind(ReactiveList<T> list)
        {
            binding?.Dispose();
            scroll.ClearData();
            var data = new InfiniteScrollData[list.Count];
            for (var i = 0; i < data.Length; i++) data[i] = new ListItemData<T>(list[i]);
            scroll.InsertData(data);
            return binding = list.Changes.Subscribe(OnChange);
        }

        public void ScrollTo(int index) => scroll.MoveToFromDataIndex(index, InfiniteScroll.MoveToType.MOVE_TO_TOP);

        public void Dispose()
        {
            binding?.Dispose();
            binding = null;
            if (scroll != null) scroll.RemoveSelectCallback(OnSelect);
            clicked.Dispose();
        }

        void OnChange(ListChange<T> change)
        {
            switch (change.Kind)
            {
                case ListChangeKind.Add:
                case ListChangeKind.Insert:
                    scroll.InsertData(new ListItemData<T>(change.Item), change.Index);
                    break;
                case ListChangeKind.Remove:
                    scroll.RemoveData(change.Index);
                    break;
                case ListChangeKind.Replace:
                    var wrapper = (ListItemData<T>)scroll.GetData(change.Index);
                    wrapper.Value = change.Item;
                    scroll.UpdateData(wrapper);
                    break;
                case ListChangeKind.Reset:
                    scroll.ClearData();
                    break;
            }
        }

        void OnSelect(InfiniteScrollData data) => clicked.OnNext((scroll.GetDataIndex(data), ((ListItemData<T>)data).Value));
    }

    /// <summary>GPM data wrapper. Keeps reference Equals: GPM finds data by Equals.</summary>
    internal abstract class ListItemData : InfiniteScrollData
    {
        internal abstract void BindTo(GameObject item);
    }

    internal sealed class ListItemData<T> : ListItemData
    {
        internal T Value;

        internal ListItemData(T value) => Value = value;

        internal override void BindTo(GameObject item)
        {
            // Resolved per call, never cached in Awake: GPM binds a never-awakened clone.
            var view = item.GetComponent<IListItemView<T>>();
            if (view == null)
                throw new InvalidOperationException($"Item prefab '{item.name}' has no IListItemView<{typeof(T).Name}> on its root");
            view.Bind(Value);
        }
    }
}
