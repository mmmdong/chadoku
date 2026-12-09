using System;
using System.Collections.Generic;
using UnityEngine;

namespace UIFramework
{
    /// <summary>Maps view interfaces to prefabs: an entry matches when its prefab ROOT has a component of the view type.</summary>
    [CreateAssetMenu(menuName = "UIFramework/View Registry")]
    public sealed class ViewRegistry : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public GameObject prefab;
            public bool pooled;
            [Min(1)] public int maxSize = 1;
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>
        /// First entry whose prefab root has a <paramref name="viewType"/> component, or null.
        /// Limitation: a linear scan in list order, so the first match wins; meant for small registries.
        /// </summary>
        public Entry Find(Type viewType)
        {
            foreach (var entry in entries)
                if (entry != null && entry.prefab != null && entry.prefab.GetComponent(viewType) != null)
                    return entry;
            return null;
        }
    }
}
