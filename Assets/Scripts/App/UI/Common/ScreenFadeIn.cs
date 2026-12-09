using DG.Tweening;
using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>
    /// Fades a view in whenever it is shown: screens also slide up a little, popups (<see cref="panel"/> set) scale their panel 0.9 → 1.
    /// No exit animation: the loader destroys or pools views at once.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFadeIn : MonoBehaviour
    {
        [SerializeField] float duration = 0.2f;
        [SerializeField] float slide = 40f;
        [SerializeField] RectTransform panel; // popups: the content panel that scales in

        RectTransform rect;
        Vector2 home;
        Tween tween;

        void Awake()
        {
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
        }

        void OnEnable()
        {
            tween?.Kill(true);
            var group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            s.Join(group.DOFade(1f, duration));
            if (panel != null)
            {
                panel.localScale = Vector3.one * .9f;
                s.Join(panel.DOScale(1f, duration).SetEase(Ease.OutBack));
            }
            else
            {
                rect.anchoredPosition = home + Vector2.down * slide;
                s.Join(rect.DOAnchorPos(home, duration).SetEase(Ease.OutQuad));
            }
            tween = s;
        }
    }
}
