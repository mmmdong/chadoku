using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using VContainer;

namespace UIFramework
{
    /// <summary>Marker for a view. Implement it on a MonoBehaviour on the prefab ROOT.</summary>
    public interface IView { }
    public interface IScreenView : IView { }
    public interface IPopupView : IView { }

    /// <summary>
    /// Plain C# presenter, resolved as Lifetime.Scoped in the opened view's child scope and disposed when the view closes.
    /// </summary>
    public abstract class Presenter : IDisposable
    {
        protected CompositeDisposable Disposables { get; } = new CompositeDisposable();

        /// <summary>Called by the Navigator after resolve. Must set EVERY display field (views may be pooled).</summary>
        public abstract void Initialize();

        public virtual void Dispose() => Disposables.Dispose();
    }

    /// <summary>Injected into a popup's scope; the presenter completes it to close the popup with a value.</summary>
    public sealed class PopupResult<TResult>
    {
        readonly UniTaskCompletionSource<TResult> source = new UniTaskCompletionSource<TResult>();

        /// <summary>Completes the popup. Later calls are ignored.</summary>
        public void Complete(TResult value) => source.TrySetResult(value);

        internal void Cancel() => source.TrySetCanceled();
        internal UniTask<TResult> Task => source.Task;
    }

    public interface IViewLoader
    {
        /// <summary>Returns an instance parented under <paramref name="parent"/>. Must complete or honour <paramref name="ct"/>.</summary>
        UniTask<GameObject> LoadAsync(Type viewType, Transform parent, CancellationToken ct);

        /// <summary>Must tolerate an already destroyed instance.</summary>
        void Release(Type viewType, GameObject instance);
    }

    public sealed class UILayers
    {
        public UILayers(Transform screens, Transform popups)
        {
            Screens = screens;
            Popups = popups;
        }

        public Transform Screens { get; }
        public Transform Popups { get; }
    }

    public sealed class ViewBinding
    {
        public ViewBinding(Type view, Type presenter)
        {
            View = view;
            Presenter = presenter;
        }

        public Type View { get; }
        public Type Presenter { get; }
    }

    public static class UIFrameworkContainerBuilderExtensions
    {
        /// <summary>Maps a view interface to the presenter the Navigator creates for it.</summary>
        public static void RegisterView<TView, TPresenter>(this IContainerBuilder builder)
            where TView : class, IView
            where TPresenter : Presenter
        {
            var binding = new ViewBinding(typeof(TView), typeof(TPresenter));
            // Transient factory, not RegisterInstance: VContainer rejects two Singleton registrations of the same
            // implementation type in one collection ("Conflict implementation type").
            builder.Register(_ => binding, Lifetime.Transient);
        }
    }
}
