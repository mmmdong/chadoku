using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using UnityEngine;
using UnityEngine.UI;

namespace UIFramework
{
    /// <summary>
    /// Role-based access to a StatefulComponent for View implementations.
    /// Roles are ints; any enum works too (the package ships no role enums, consumers own them).
    /// Lookups read the component's public lists and throw InvalidOperationException on a missing role.
    /// </summary>
    public static class StatefulComponentRoles
    {
        public static Observable<Unit> OnClickAsObservable(this StatefulComponent c, int role) =>
            Find(c, c.Buttons, role, r => r.Role, "button").Button.OnClickAsObservable();

        public static Observable<Unit> OnClickAsObservable<TRole>(this StatefulComponent c, TRole role) where TRole : struct, Enum =>
            c.OnClickAsObservable(Convert.ToInt32(role));

        /// <summary>Emits on change only (no current value on subscribe).</summary>
        public static Observable<bool> OnToggleAsObservable(this StatefulComponent c, int role) =>
            c.GetToggleByRole(role).onValueChanged.AsObservable();

        public static Observable<bool> OnToggleAsObservable<TRole>(this StatefulComponent c, TRole role) where TRole : struct, Enum =>
            c.OnToggleAsObservable(Convert.ToInt32(role));

        /// <summary>Use instead of GetItem&lt;ToggleReference&gt;, which always returns null in StatefulUI 1.0.8.</summary>
        public static Toggle GetToggleByRole(this StatefulComponent c, int role) =>
            Find(c, c.Toggles, role, r => r.Role, "toggle").Toggle;

        public static Toggle GetToggleByRole<TRole>(this StatefulComponent c, TRole role) where TRole : struct, Enum =>
            c.GetToggleByRole(Convert.ToInt32(role));

        public static void SetTextByRole(this StatefulComponent c, int role, object value) =>
            Find(c, c.Texts, role, r => r.Role, "text").SetText(value);

        public static void SetTextByRole<TRole>(this StatefulComponent c, TRole role, object value) where TRole : struct, Enum =>
            c.SetTextByRole(Convert.ToInt32(role), value);

        public static void SetImageByRole(this StatefulComponent c, int role, Sprite sprite) =>
            Find(c, c.Images, role, r => r.Role, "image").Image.sprite = sprite;

        public static void SetImageByRole<TRole>(this StatefulComponent c, TRole role, Sprite sprite) where TRole : struct, Enum =>
            c.SetImageByRole(Convert.ToInt32(role), sprite);

        /// <summary>Applies the state and completes when its animations end (realtime, like StatefulUI's animation clock).</summary>
        public static async UniTask SetStateAsync(this StatefulComponent c, int role, CancellationToken ct = default)
        {
            var state = Find(c, c.States, role, r => r.Role, "state");
            ct.ThrowIfCancellationRequested();
            var duration = c.ApplyState(state);
            if (duration > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(duration), DelayType.Realtime, PlayerLoopTiming.Update, ct);
        }

        public static UniTask SetStateAsync<TRole>(this StatefulComponent c, TRole role, CancellationToken ct = default) where TRole : struct, Enum =>
            c.SetStateAsync(Convert.ToInt32(role), ct);

        static T Find<T>(StatefulComponent c, List<T> list, int role, Func<T, int> roleOf, string kind)
        {
            if (list != null)
                foreach (var item in list)
                    if (roleOf(item) == role)
                        return item;
            throw new InvalidOperationException($"{c.name}: no {kind} with role {role}");
        }
    }
}
