using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>
    /// Button feel, next to a Button: a press squashes it to 0.92, the release springs it back (OutBack). A non-interactable button
    /// does not move. Optional <see cref="pulse"/>: a gentle breathing scale while untouched (the Lobby start button).
    /// A click (not a drag that started on it) plays the click sound (<see cref="Sfx.Click"/>).
    /// Clicks from code (<c>onClick.Invoke</c>) send no pointer events and never move it. Disabled = back at scale 1.
    /// </summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [SerializeField] float pulse; // > 0: loops scale 1 → 1 + pulse while not pressed

        Selectable button;
        Tween tween;
        bool pressed;
        bool armed; // interactable when pressed: the click still sounds when the click itself disables the button (X 다 지우기)

        void Awake() => button = GetComponent<Selectable>();

        void OnEnable() => Pulse();

        void OnDisable()
        {
            tween?.Kill();
            pressed = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e)
        {
            armed = button == null || button.IsInteractable();
            if (!armed) return;
            pressed = true;
            tween?.Kill();
            tween = transform.DOScale(.92f, .08f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!pressed) return;
            pressed = false;
            tween?.Kill();
            tween = transform.DOScale(1f, .3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject).OnComplete(Pulse);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (armed) Sfx.Click(); // Button runs first (component order): its click may already have disabled it
        }

        void Pulse()
        {
            if (pulse <= 0f || IdleMotion.Still) return;
            tween = transform.DOScale(1f + pulse, .9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        }
    }
}
