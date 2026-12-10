using DG.Tweening;
using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>
    /// Keeps a character (or a badge) alive while shown: an optional intro, breathing from the bottom centre (width and height
    /// swell in turn) and an accent every few seconds at random. Runs on enable; on disable everything stops and the rect is back at rest
    /// (scale 1, no rotation, its laid-out position), so pooled views never keep a half-played pose.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class IdleMotion : MonoBehaviour
    {
        public enum Intro { None, Jump, Pop }
        public enum Accent { None, Hop, Tilt, Shake, Wobble }

        /// <summary>Test seam: CaptureTests sets this so idle loops, the Lobby pulse, the Think outline pulse and the Result coin count
        /// hold still and captured frames are the same every run. One-shot feedback still plays.</summary>
        public static bool Still;

        [SerializeField] Intro intro;
        [SerializeField] bool breathe = true;
        [SerializeField] Accent accent = Accent.Hop;
        [SerializeField] float every = 4f;    // mean seconds between accents, randomised ±40%
        [SerializeField] float strength = 1f; // scales hop height, breath, angles and shake

        RectTransform rt;
        Vector2 home;

        /// <summary>The accent from the next enable on (a rocking box becomes a hopping cat).</summary>
        public Accent AccentKind { get => accent; set => accent = value; }

        void Awake()
        {
            // Breathing and tilting grow from the feet: move the pivot to the bottom centre, keeping the rect where it is.
            rt = (RectTransform)transform;
            Vector2 min = rt.offsetMin, max = rt.offsetMax;
            rt.pivot = new Vector2(.5f, 0f);
            rt.offsetMin = min;
            rt.offsetMax = max;
            home = rt.anchoredPosition;
        }

        void OnEnable()
        {
            if (Still) return;
            var s = Seq();
            if (intro == Intro.Jump)
            {
                rt.localScale = Vector3.one * .6f;
                s.Append(rt.DOScale(1f, .4f).SetEase(Ease.OutBack))
                    .Join(rt.DOAnchorPosY(home.y + 70f * strength, .2f).SetEase(Ease.OutQuad).SetLoops(4, LoopType.Yoyo));
            }
            else if (intro == Intro.Pop)
            {
                rt.localScale = Vector3.zero;
                s.Append(rt.DOScale(1f, .35f).SetEase(Ease.OutBack));
            }
            s.OnComplete(() =>
            {
                if (breathe)
                    rt.DOScale(new Vector3(1f - .03f * strength, 1f + .03f * strength, 1f), 1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                        .SetDelay(Random.value).SetUpdate(true).SetLink(gameObject);
                Schedule();
            });
        }

        void OnDisable()
        {
            rt.DOKill();
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = home;
        }

        Sequence Seq() => DOTween.Sequence().SetTarget(rt).SetUpdate(true).SetLink(gameObject);

        void Schedule()
        {
            if (accent == Accent.None) return;
            var s = Seq().AppendInterval(every * Random.Range(.6f, 1.4f));
            switch (accent)
            {
                case Accent.Hop:
                    s.Append(rt.DOAnchorPosY(home.y + 24f * strength, .18f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
                    break;
                case Accent.Tilt: // a slow head tilt that swings back
                    s.Append(rt.DOPunchRotation(new Vector3(0f, 0f, 10f * strength), 1f, 2, .5f));
                    break;
                case Accent.Shake: // a sob: a quick sideways tremble
                    s.Append(rt.DOPunchAnchorPos(new Vector2(8f * strength, 0f), .6f, 14, .4f));
                    break;
                case Accent.Wobble: // a parcel rocking on the floor
                    s.Append(rt.DOPunchRotation(new Vector3(0f, 0f, 12f * strength), .7f, 8, .8f));
                    break;
            }
            s.OnComplete(Schedule);
        }
    }
}
