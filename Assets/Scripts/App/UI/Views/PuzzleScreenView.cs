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

        [SerializeField] StatefulComponent stateful;
        [SerializeField] BoardView board;
        [SerializeField] Sprite heartFull, heartEmpty;
        [SerializeField] Sprite catHead;
        [SerializeField] Toast toast;
        [SerializeField] Color ruleBrokenColor = new Color(1f, .62f, .58f);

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
    }
}
