using System.Collections.Generic;
using Coffee.UIExtensions;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Nyangjari.Core;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class PuzzleScreenView : MonoBehaviour, IPuzzleScreenView
    {
        static readonly ImageRole[] Hearts = { ImageRole.Heart0, ImageRole.Heart1, ImageRole.Heart2 };
        static readonly ImageRole[] RuleCards = { ImageRole.RuleLine, ImageRole.RuleRegion, ImageRole.RuleTouch }; // Rule order
        // X, cat, think tool buttons (HintKind order): the count, and the state that shows its badge, or the orange ▶ at 0.
        static readonly TextRole[] HintCounts = { TextRole.XHintCount, TextRole.CatHintCount, TextRole.ThinkCount };
        static readonly StateRole[] HintStocked = { StateRole.XHintStocked, StateRole.CatHintStocked, StateRole.ThinkStocked };
        static readonly StateRole[] HintEmpty = { StateRole.XHintEmpty, StateRole.CatHintEmpty, StateRole.ThinkEmpty };
        static readonly ButtonRole[] HintButtons = { ButtonRole.XHint, ButtonRole.CatHint, ButtonRole.Think };

        [SerializeField] StatefulComponent stateful;
        [SerializeField] BoardView board;
        [SerializeField] Sprite heartFull, heartEmpty;
        [SerializeField] Sprite catHead;
        [SerializeField] Toast toast;
        [SerializeField] Color ruleBrokenColor = new Color(1f, .62f, .58f);
        // Tutorial (inactive, last children of the screen root): the paw, its pivot on the touching toe, and the press ripple.
        [SerializeField] RectTransform paw, ring;

        readonly List<Image> regionIcons = new List<Image>();
        readonly List<GameObject> floats = new List<GameObject>(); // "완성!" labels still in the air
        IReadOnlyList<Color> regionColours;
        Sprite fullCat;

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<Unit> UndoClicked => stateful.OnClickAsObservable(ButtonRole.Undo);
        public Observable<Unit> XHintClicked => stateful.OnClickAsObservable(ButtonRole.XHint);
        public Observable<Unit> CatHintClicked => stateful.OnClickAsObservable(ButtonRole.CatHint);
        public Observable<Unit> ThinkClicked => stateful.OnClickAsObservable(ButtonRole.Think);
        public BoardView Board => board;

        public void SetLevel(string key, object[] args, bool hard)
        {
            stateful.Label(TextRole.LevelLabel).SetKey(key, args); // "puzzle_level" (set per mode): 레벨 {0}
            stateful.GetObject(ObjectRole.HardBadge).Object.SetActive(hard);
        }

        public void SetSize(int size, int k)
        {
            // "puzzle_size" / "puzzle_size_k2": {0}×{0} · 고양이 {1}마리 / {2}마리씩
            stateful.Label(TextRole.SizeLabel).SetKey(k == 2 ? "puzzle_size_k2" : "puzzle_size", size, size * k, k);
            stateful.Label(TextRole.LineRule).SetKey(k == 2 ? "rule_line_k2" : "rule_line");
            stateful.Label(TextRole.RegionRule).SetKey(k == 2 ? "rule_region_k2" : "rule_region");
        }

        public void SetHearts(int count)
        {
            for (var i = 0; i < Hearts.Length; i++) stateful.SetImageByRole(Hearts[i], i < count ? heartFull : heartEmpty);
        }

        public void SetHintBadges(int x, int cat, int think)
        {
            var counts = new[] { x, cat, think };
            for (var i = 0; i < counts.Length; i++)
            {
                stateful.SetStateAsync(counts[i] > 0 ? HintStocked[i] : HintEmpty[i]).Forget();
                stateful.SetTextByRole(HintCounts[i], counts[i]);
            }
        }

        public void SetThinkBanner(string key, params object[] args)
        {
            stateful.GetObject(ObjectRole.ThinkBanner).Object.SetActive(key != null);
            if (key != null) stateful.Label(TextRole.ThinkReason).SetKey(key, args); // "think_T<n>"
        }

        public void SetRegions(IReadOnlyList<Color> colours, Sprite cat)
        {
            regionColours = colours;
            fullCat = cat;
            var template = stateful.GetImage(ImageRole.RegionIcon).Image; // inactive template in the region row
            while (regionIcons.Count < colours.Count) regionIcons.Add(Instantiate(template, template.transform.parent));
            for (var i = 0; i < regionIcons.Count; i++)
            {
                regionIcons[i].gameObject.SetActive(i < colours.Count);
                regionIcons[i].name = "Region" + i;
                if (i < colours.Count) SetRegionFull(i, false);
            }
        }

        public void SetRegionFull(int region, bool full)
        {
            var icon = regionIcons[region];
            var pop = full && icon.sprite != fullCat;
            icon.transform.DOKill(true);
            icon.sprite = full ? fullCat : catHead;
            icon.color = full ? Color.white : regionColours[region];
            if (pop) icon.transform.DOPunchScale(Vector3.one * .5f, .4f, 6).SetUpdate(true).SetLink(icon.gameObject);
        }

        public void FloatClear(IReadOnlyList<int> cells, bool centre)
        {
            var at = board.CellCentre(cells[cells.Count - 1]);
            if (centre)
            {
                at = Vector3.zero;
                foreach (var cell in cells) at += board.CellCentre(cell);
                at /= cells.Count;
            }
            var template = (RectTransform)stateful.GetObject(ObjectRole.ClearFx).Object.transform; // inactive: pill + "fx_clear" + sparkle burst
            var fx = Instantiate(template, template.parent);
            fx.gameObject.SetActive(true);
            fx.position = at;
            var limit = (((RectTransform)fx.parent).rect.width - fx.rect.width) / 2f - 20f; // a row's end label stays on screen
            fx.anchoredPosition = new Vector2(Mathf.Clamp(fx.anchoredPosition.x, -limit, limit), fx.anchoredPosition.y);
            fx.localScale = Vector3.one * .5f;
            fx.GetComponentInChildren<UIParticle>().Play();
            floats.Add(fx.gameObject);
            var group = fx.GetComponent<CanvasGroup>();
            DOTween.Sequence().SetUpdate(true).SetLink(fx.gameObject).OnUpdate(() => ScreenFadeIn.FadeOutlines(fx, group.alpha))
                .Append(fx.DOScale(1f, .25f).SetEase(Ease.OutBack))
                .Join(fx.DOAnchorPosY(fx.anchoredPosition.y + 80f, .9f).SetEase(Ease.OutQuad))
                .Insert(.6f, group.DOFade(0f, .3f))
                .OnComplete(() =>
                {
                    floats.Remove(fx.gameObject);
                    Destroy(fx.gameObject);
                });
        }

        public void ClearFloats()
        {
            foreach (var fx in floats) Destroy(fx);
            floats.Clear();
        }

        public void ShakeRule(Rule rule)
        {
            var card = stateful.GetImage(RuleCards[(int)rule]).Image;
            card.DOKill(true);
            card.rectTransform.DOKill(true);
            card.DOColor(ruleBrokenColor, .15f).SetLoops(4, LoopType.Yoyo).SetUpdate(true).SetLink(card.gameObject);
            card.rectTransform.DOPunchAnchorPos(new Vector2(18f, 0f), .5f, 12).SetUpdate(true).SetLink(card.gameObject);
        }

        public void ShowToast(Sprite icon, string key, params object[] args) => toast.Show(icon, key, args);

        public void SetTutorialStep(int step, int total, Rule rule)
        {
            stateful.Label(TextRole.SizeLabel).SetKey("tut_step", step, total); // 연습 {0}/{1}
            for (var i = 0; i < RuleCards.Length; i++)
            {
                var card = stateful.GetImage(RuleCards[i]).Image.transform;
                var group = card.TryGetComponent<CanvasGroup>(out var g) ? g : card.gameObject.AddComponent<CanvasGroup>(); // not ??: Unity's fake null
                var lit = rule == Rule.None || (int)rule == i;
                group.alpha = lit ? 1f : .35f;
                card.DOKill();
                card.localScale = Vector3.one;
                if (lit && rule != Rule.None && !IdleMotion.Still)
                    card.DOScale(1.06f, .5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(card.gameObject);
            }
        }

        Sequence pawLoop;

        public void Point(IReadOnlyList<int> cells, PawGesture gesture)
        {
            pawLoop?.Kill();
            paw.gameObject.SetActive(cells != null);
            ring.gameObject.SetActive(false);
            if (cells == null) return;
            // Screen-root local positions: they hold while the whole screen slides in.
            var at = new Vector3[cells.Count];
            for (var i = 0; i < at.Length; i++) at[i] = paw.parent.InverseTransformPoint(board.CellCentre(cells[i]));
            var group = paw.GetComponent<CanvasGroup>();
            paw.localPosition = at[0] + Vector3.down * 60f;
            paw.localScale = Vector3.one;
            group.alpha = 0f;
            pawLoop = DOTween.Sequence().SetUpdate(true).SetLink(paw.gameObject).SetLoops(-1)
                .Append(paw.DOLocalMove(at[0], .35f).SetEase(Ease.OutQuad))
                .Join(group.DOFade(1f, .25f));
            if (gesture == PawGesture.Drag)
            {
                Press(at[0]);
                for (var i = 1; i < at.Length; i++) pawLoop.Append(paw.DOLocalMove(at[i], .3f).SetEase(Ease.InOutSine));
                pawLoop.Append(paw.DOScale(1f, .1f));
            }
            else
            {
                Press(at[0]);
                pawLoop.Append(paw.DOScale(1f, .1f));
                if (gesture == PawGesture.DoubleTap)
                {
                    Press(at[0]);
                    pawLoop.Append(paw.DOScale(1f, .1f));
                }
            }
            pawLoop.AppendInterval(.5f).Append(group.DOFade(0f, .2f)).AppendInterval(.3f);
            if (IdleMotion.Still) pawLoop.Goto(.4f); // captures: the paw resting on the first cell

            // A press: the paw squashes while a ripple ring spreads from the touch point.
            void Press(Vector3 point)
            {
                pawLoop.Append(paw.DOScale(.85f, .1f)).AppendCallback(() =>
                {
                    ring.localPosition = point;
                    ring.localScale = Vector3.one * .3f;
                    ring.gameObject.SetActive(true);
                    var image = ring.GetComponent<Image>();
                    image.DOKill();
                    ring.DOKill(); // a double tap's second ring restarts the first
                    image.color = Color.white;
                    image.DOFade(0f, .45f).SetUpdate(true).SetLink(ring.gameObject);
                    ring.DOScale(1.2f, .45f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(ring.gameObject);
                });
            }
        }

        public void Nudge(HintKind kind)
        {
            var t = stateful.GetButton(HintButtons[(int)kind]).Button.transform;
            t.DOKill(true);
            DOTween.Sequence().SetTarget(t).SetUpdate(true).SetLink(t.gameObject)
                .Append(t.DOPunchRotation(new Vector3(0f, 0f, 14f), .6f, 8, .6f)).Join(t.DOPunchScale(Vector3.one * .12f, .6f, 6, .6f))
                .AppendInterval(.15f)
                .Append(t.DOPunchRotation(new Vector3(0f, 0f, 14f), .6f, 8, .6f)).Join(t.DOPunchScale(Vector3.one * .12f, .6f, 6, .6f));
        }
    }
}
