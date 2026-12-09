using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

namespace UIFramework
{
    /// <summary>
    /// Screen stack plus modal popup stack. Every opened view gets a child scope holding the view, the optional
    /// popup arg and result, and its Scoped presenter; closing the view disposes the scope.
    /// </summary>
    public sealed class Navigator : IDisposable
    {
        sealed class Entry
        {
            public Type Key;
            public GameObject Instance;
            public IScopedObjectResolver Scope;
            public bool Closed;
            public Action Dismiss; // popup: Complete(default)
            public Action Cancel;  // popup: Cancel()
        }

        readonly IObjectResolver resolver;
        readonly IViewLoader loader;
        readonly UILayers layers;
        readonly Dictionary<Type, Type> presenterTypes = new Dictionary<Type, Type>();
        readonly List<Entry> screens = new List<Entry>();
        readonly List<Entry> popups = new List<Entry>();
        bool disposed;
        // Limitation: counts in-flight loads so Back can ignore them; concurrent opens are not serialized.
        int pendingOpens;

        public Navigator(IObjectResolver resolver, IViewLoader loader, UILayers layers, IEnumerable<ViewBinding> bindings)
        {
            this.resolver = resolver;
            this.loader = loader;
            this.layers = layers;
            foreach (var binding in bindings) presenterTypes[binding.View] = binding.Presenter;
        }

        public int ScreenCount => screens.Count;
        public int PopupCount => popups.Count;

        /// <summary>Opens the screen fully, then hides the previous one. A cancelled or failed push leaves the previous screen visible.</summary>
        public async UniTask PushAsync<TView>(CancellationToken ct = default) where TView : class, IScreenView
        {
            var entry = await OpenAsync<TView>(layers.Screens, null, ct);
            if (screens.Count > 0) screens[screens.Count - 1].Instance.SetActive(false);
            screens.Add(entry);
        }

        public UniTask PopAsync(CancellationToken ct = default)
        {
            if (disposed) throw new ObjectDisposedException(nameof(Navigator));
            ct.ThrowIfCancellationRequested();
            if (screens.Count == 0) return UniTask.CompletedTask;
            var top = screens[screens.Count - 1];
            screens.RemoveAt(screens.Count - 1);
            try { Close(top); }
            finally { if (screens.Count > 0) screens[screens.Count - 1].Instance.SetActive(true); }
            return UniTask.CompletedTask;
        }

        public UniTask<TResult> ShowPopupAsync<TView, TResult>(CancellationToken ct = default) where TView : class, IPopupView
            => ShowPopupCoreAsync<TView, TResult>(null, ct);

        public UniTask<TResult> ShowPopupAsync<TView, TArg, TResult>(TArg arg, CancellationToken ct = default) where TView : class, IPopupView
        {
            if (arg == null) throw new ArgumentNullException(nameof(arg));
            return ShowPopupCoreAsync<TView, TResult>(b => b.RegisterInstance<TArg>(arg), ct);
        }

        /// <summary>
        /// Closes the top popup (its awaiter gets default(TResult)), otherwise pops the top screen.
        /// Returns false on the root screen, after Dispose, or while an open is pending.
        /// </summary>
        public async UniTask<bool> BackAsync(CancellationToken ct = default)
        {
            if (disposed || pendingOpens > 0) return false;
            if (popups.Count > 0)
            {
                var top = popups[popups.Count - 1];
                popups.RemoveAt(popups.Count - 1);
                try { Close(top); }
                finally { top.Dismiss(); }
                return true;
            }
            if (screens.Count <= 1) return false;
            await PopAsync(ct);
            return true;
        }

        /// <summary>Closes every view top-down and cancels pending popup awaiters (OperationCanceledException).</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            var ps = popups.ToArray();
            popups.Clear();
            for (var i = ps.Length - 1; i >= 0; i--)
            {
                try { Close(ps[i]); }
                catch (Exception e) { Debug.LogException(e); }
                finally { ps[i].Cancel(); }
            }

            var ss = screens.ToArray();
            screens.Clear();
            for (var i = ss.Length - 1; i >= 0; i--)
            {
                try { Close(ss[i]); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        void Close(Entry entry)
        {
            if (entry.Closed) return;
            entry.Closed = true;
            try { entry.Scope?.Dispose(); }
            finally { loader.Release(entry.Key, entry.Instance); }
        }

        async UniTask<TResult> ShowPopupCoreAsync<TView, TResult>(Action<IContainerBuilder> registerArg, CancellationToken ct)
            where TView : class, IPopupView
        {
            var result = new PopupResult<TResult>();
            var entry = await OpenAsync<TView>(layers.Popups, b =>
            {
                registerArg?.Invoke(b);
                b.RegisterInstance(result);
            }, ct);
            entry.Dismiss = () => result.Complete(default);
            entry.Cancel = result.Cancel;
            popups.Add(entry);
            try
            {
                return await result.Task.AttachExternalCancellation(ct);
            }
            finally
            {
                popups.Remove(entry); // before Close, so a throwing presenter Dispose never leaves a stale entry
                Close(entry);
            }
        }

        async UniTask<Entry> OpenAsync<TView>(Transform parent, Action<IContainerBuilder> extra, CancellationToken ct)
            where TView : class, IView
        {
            if (disposed) throw new ObjectDisposedException(nameof(Navigator));
            ct.ThrowIfCancellationRequested();
            var key = typeof(TView);
            if (!presenterTypes.TryGetValue(key, out var presenterType))
                throw new InvalidOperationException($"No presenter registered for {key.Name}. Call builder.RegisterView<{key.Name}, TPresenter>().");

            GameObject go;
            pendingOpens++;
            try { go = await loader.LoadAsync(key, parent, ct); }
            finally { pendingOpens--; }

            if (disposed)
            {
                // OCE, not ODE: a .Forget() caller mid-teardown must stay silent (UniTask swallows only OCE).
                loader.Release(key, go);
                throw new OperationCanceledException("Navigator was disposed while " + key.Name + " was loading.");
            }

            IScopedObjectResolver scope = null;
            try
            {
                ct.ThrowIfCancellationRequested();
                if (!go.TryGetComponent<TView>(out var view))
                    throw new InvalidOperationException($"View '{go.name}' has no {key.Name} component on its root.");
                scope = resolver.CreateScope(b =>
                {
                    b.RegisterInstance<TView>(view);
                    extra?.Invoke(b);
                    b.Register(presenterType, Lifetime.Scoped);
                });
                ((Presenter)scope.Resolve(presenterType)).Initialize();
                go.transform.SetAsLastSibling();
                go.SetActive(true);
            }
            catch
            {
                scope?.Dispose();
                loader.Release(key, go);
                throw;
            }
            return new Entry { Key = key, Instance = go, Scope = scope };
        }
    }
}
