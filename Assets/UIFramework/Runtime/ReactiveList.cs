using System;
using System.Collections;
using System.Collections.Generic;
using R3;

namespace UIFramework
{
    public enum ListChangeKind { Add, Insert, Remove, Replace, Reset }

    public readonly struct ListChange<T>
    {
        public ListChange(ListChangeKind kind, int index, T item)
        {
            Kind = kind;
            Index = index;
            Item = item;
        }

        public ListChangeKind Kind { get; }
        /// <summary>Index of the change; -1 for Reset.</summary>
        public int Index { get; }
        /// <summary>New item (Add/Insert/Replace), removed item (Remove) or default (Reset).</summary>
        public T Item { get; }
    }

    /// <summary>A list that emits exactly one <see cref="ListChange{T}"/> per mutating operation.</summary>
    public sealed class ReactiveList<T> : IReadOnlyList<T>, IDisposable
    {
        readonly List<T> items = new List<T>();
        readonly Subject<ListChange<T>> changes = new Subject<ListChange<T>>();

        public Observable<ListChange<T>> Changes => changes;
        public int Count => items.Count;

        public T this[int index]
        {
            get => items[index];
            set
            {
                items[index] = value;
                changes.OnNext(new ListChange<T>(ListChangeKind.Replace, index, value));
            }
        }

        public void Add(T item)
        {
            items.Add(item);
            changes.OnNext(new ListChange<T>(ListChangeKind.Add, items.Count - 1, item));
        }

        public void Insert(int index, T item)
        {
            items.Insert(index, item);
            changes.OnNext(new ListChange<T>(ListChangeKind.Insert, index, item));
        }

        public void RemoveAt(int index)
        {
            var item = items[index];
            items.RemoveAt(index);
            changes.OnNext(new ListChange<T>(ListChangeKind.Remove, index, item));
        }

        public bool Remove(T item)
        {
            var index = items.IndexOf(item);
            if (index < 0) return false;
            RemoveAt(index);
            return true;
        }

        public int IndexOf(T item) => items.IndexOf(item);

        /// <summary>Always emits one Reset, even when already empty.</summary>
        public void Clear()
        {
            items.Clear();
            changes.OnNext(new ListChange<T>(ListChangeKind.Reset, -1, default));
        }

        public IEnumerator<T> GetEnumerator() => items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose() => changes.Dispose();
    }
}
