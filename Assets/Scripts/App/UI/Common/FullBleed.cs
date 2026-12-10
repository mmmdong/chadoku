using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>Extends a screen's full-stretch background past the <see cref="SafeArea"/> insets (notch, nav bar),
    /// so scenery fills the whole display. Offsets follow the screen, so slide-in transitions still move it.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FullBleed : MonoBehaviour
    {
        void LateUpdate()
        {
            var safe = GetComponentInParent<SafeArea>();
            if (safe == null) return;
            var s = (RectTransform)safe.transform;
            var size = ((RectTransform)s.parent).rect.size;
            var min = -Vector2.Scale(s.anchorMin, size);
            var max = Vector2.Scale(Vector2.one - s.anchorMax, size);
            var rt = (RectTransform)transform;
            if (rt.offsetMin != min) rt.offsetMin = min;
            if (rt.offsetMax != max) rt.offsetMax = max;
        }
    }
}
