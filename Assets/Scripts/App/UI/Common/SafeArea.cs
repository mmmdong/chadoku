using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>Fits this RectTransform to Screen.safeArea (or <see cref="DebugOverride"/>).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        /// <summary>Normalized (0..1) safe rect used instead of Screen.safeArea; CaptureTests simulates a notch with it.</summary>
        public static Rect? DebugOverride;

        Rect applied;

        void Update()
        {
            var s = Screen.safeArea;
            var r = DebugOverride ?? new Rect(s.x / Screen.width, s.y / Screen.height, s.width / Screen.width, s.height / Screen.height);
            if (r == applied) return;
            applied = r;
            var rt = (RectTransform)transform;
            rt.anchorMin = r.min;
            rt.anchorMax = r.max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
