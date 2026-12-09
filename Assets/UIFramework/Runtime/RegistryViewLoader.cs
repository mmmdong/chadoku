using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace UIFramework
{
    /// <summary>
    /// Default <see cref="IViewLoader"/>: instantiates registry prefabs synchronously. Non-pooled views are
    /// deactivated and destroyed on release; pooled entries reuse instances up to <see cref="ViewRegistry.Entry.maxSize"/>.
    /// </summary>
    public sealed class RegistryViewLoader : IViewLoader, IDisposable
    {
        readonly ViewRegistry registry;
        readonly Dictionary<ViewRegistry.Entry, ObjectPool<GameObject>> pools = new Dictionary<ViewRegistry.Entry, ObjectPool<GameObject>>();

        public RegistryViewLoader(ViewRegistry registry)
        {
            this.registry = registry;
        }

        public UniTask<GameObject> LoadAsync(Type viewType, Transform parent, CancellationToken ct)
        {
            var entry = registry.Find(viewType)
                ?? throw new InvalidOperationException($"No prefab in '{registry.name}' has a {viewType.Name} component on its root.");
            if (!entry.pooled) return UniTask.FromResult(Object.Instantiate(entry.prefab, parent, false));
            var pool = Pool(entry);
            var go = pool.Get();
            while (go == null) go = pool.Get(); // skip instances destroyed while pooled, e.g. with their parent
            go.transform.SetParent(parent, false);
            return UniTask.FromResult(go);
        }

        public void Release(Type viewType, GameObject instance)
        {
            if (instance == null) return; // already destroyed, e.g. by a scene unload
            var entry = registry.Find(viewType);
            if (entry != null && entry.pooled)
            {
                Pool(entry).Release(instance);
                return;
            }
            instance.SetActive(false); // Destroy is deferred; an inactive view never blocks raycasts meanwhile
            Object.Destroy(instance);
        }

        public void Dispose()
        {
            foreach (var pool in pools.Values) pool.Clear();
            pools.Clear();
        }

        ObjectPool<GameObject> Pool(ViewRegistry.Entry entry)
        {
            if (!pools.TryGetValue(entry, out var pool))
            {
                pool = new ObjectPool<GameObject>(
                    () => Object.Instantiate(entry.prefab),
                    g => { if (g != null) g.SetActive(true); },
                    g => g.SetActive(false),
                    g => { if (g != null) Object.Destroy(g); },
                    maxSize: entry.maxSize);
                pools.Add(entry, pool);
            }
            return pool;
        }
    }
}
