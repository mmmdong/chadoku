using DG.Tweening;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>
    /// A short message (icon + localized text) that slides up and fades in, holds, then fades out and deactivates.
    /// Never blocks input. Showing again while one is up restarts it with the new message.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Toast : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] LocalizeStringEvent text;
        [SerializeField] float hold = 1.6f;

        Vector2 home;
        Tween tween;

        void Awake() => home = ((RectTransform)transform).anchoredPosition;

        public void Show(Sprite sprite, string key, params object[] args)
        {
            gameObject.SetActive(true); // first: the string event only refreshes while enabled
            icon.sprite = sprite;
            text.SetKey(key, args);
            var rect = (RectTransform)transform;
            var group = GetComponent<CanvasGroup>();
            tween?.Kill();
            group.alpha = 0f;
            rect.anchoredPosition = home + Vector2.down * 30f;
            icon.transform.localScale = Vector3.one;
            tween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject).OnUpdate(() => ScreenFadeIn.FadeOutlines(this, group.alpha))
                .Append(group.DOFade(1f, .25f))
                .Join(rect.DOAnchorPos(home, .3f).SetEase(Ease.OutBack))
                .Insert(.15f, icon.transform.DOPunchScale(Vector3.one * .35f, .45f, 6)) // the icon pops as it lands
                .AppendInterval(hold)
                .Append(group.DOFade(0f, .3f))
                .OnComplete(() => gameObject.SetActive(false));
        }
    }
}
