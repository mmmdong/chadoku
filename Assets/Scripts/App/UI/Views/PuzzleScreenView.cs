using System.Collections.Generic;
using System.Linq;
using Coffee.UIExtensions;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Nyangjari.Core;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class PuzzleScreenView : MonoBehaviour, IPuzzleScreenView
    {
        static readonly ImageRole[] Hearts = { ImageRole.Heart0, ImageRole.Heart1, ImageRole.Heart2 };
        static readonly ImageRole[] RuleCards = { ImageRole.RuleLine, ImageRole.RuleRegion, ImageRole.RuleTouch }; // Rule order
        // X, cat, think tool buttons (HintKind order): the count, and the state that shows its badge, or the orange ad icon at 0.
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
        // Tutorial overlay (inactive outside the lesson): the dim = four rects around the board (dimEdges) plus a shade on every board
        // cell that is not lit (shade = template, parented to the cell so it always fits), the top speech bubble (mascot + rule) laid
        // over the rule cards, and the bottom bubble (what to do) over the tools.
        [SerializeField] GameObject tutorial;
        [SerializeField] RectTransform[] dimEdges; // top, bottom, left, right
        [SerializeField] Image shade, bubbleIcon;
        [SerializeField] RectTransform topBubble, bottomBubble;
        [SerializeField] LocalizeStringEvent topText, bottomText;

        readonly List<Image> regionIcons = new List<Image>();
        readonly List<GameObject> floats = new List<GameObject>(); // "완성!" labels still in the air
        IReadOnlyList<Color> regionColours;
        Sprite fullCat;

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<Unit> UndoClicked => stateful.OnClickAsObservable(ButtonRole.Undo);
        public Observable<Unit> ClearXClicked => stateful.OnClickAsObservable(ButtonRole.ClearX);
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

        public void SetClearX(bool any)
        {
            var button = stateful.GetButton(ButtonRole.ClearX).Button;
            button.interactable = any;
            var alpha = any ? 1f : .45f; // faded whole: the disabled tint turned the white card into a dark hole
            button.GetComponent<CanvasGroup>().alpha = alpha;
            ScreenFadeIn.FadeOutlines(button, alpha); // the outline copies under the card would show through it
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

        // The rule cards and the region row: the lesson's top bubble tells the rules instead.
        Transform RuleRow => stateful.GetImage(ImageRole.RuleLine).Image.transform.parent;
        Transform RegionRow => stateful.GetImage(ImageRole.RegionIcon).Image.transform.parent;

        // The tool row (undo, clear X + the three hints).
        GameObject Tools => stateful.GetButton(ButtonRole.Undo).Button.transform.parent.gameObject;

        public void ShowTools(bool on) => Tools.SetActive(on);

        public void SetTutorialMode(bool on)
        {
            tutorial.SetActive(on);
            ShowTools(!on); // the lesson brings the tools in with its hint step
            foreach (var row in new[] { RuleRow, RegionRow })
            {
                var group = row.TryGetComponent<CanvasGroup>(out var g) ? g : row.gameObject.AddComponent<CanvasGroup>(); // not ??: Unity's fake null
                group.alpha = on ? 0f : 1f; // hidden, not inactive: the board keeps its place in the layout
            }
            Spotlight(null); // also takes the shades off the cells, which the next level reuses
            if (on) Say(null, null, null);
        }

        public void SetTutorialStep(int step, int total) => stateful.Label(TextRole.SizeLabel).SetKey("tut_step", step, total); // 연습 {0}/{1}

        public void Say(Sprite icon, string topKey, string bottomKey)
        {
            Show(topBubble, topKey, topText);
            Show(bottomBubble, bottomKey, bottomText);
            if (icon != null) bubbleIcon.sprite = icon;
            Fit();
        }

        void Show(RectTransform bubble, string key, LocalizeStringEvent text)
        {
            bubble.gameObject.SetActive(key != null);
            if (key == null) return;
            text.SetKey(key);
            bubble.DOKill(true);
            bubble.localScale = Vector3.one;
            if (!IdleMotion.Still) bubble.DOPunchScale(Vector3.one * .06f, .35f, 6).SetUpdate(true).SetLink(bubble.gameObject);
        }

        readonly List<Image> shades = new List<Image>(); // index = cell

        public void Spotlight(IReadOnlyList<int> cells)
        {
            foreach (var edge in dimEdges) edge.gameObject.SetActive(cells != null);
            var count = cells == null ? 0 : board.Board.Grid.Cells;
            while (shades.Count < count)
            {
                var s = Instantiate(shade, board.Fill(shades.Count).rectTransform, false);
                var rt = s.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                shades.Add(s);
            }
            for (var i = 0; i < shades.Count; i++)
                shades[i].gameObject.SetActive(i < count && !cells.Contains(i));
            Fit();
        }

        // Re-fitted every frame while the lesson shows: the layout under it can change (safe area, rotation, the captures' two sizes).
        void LateUpdate()
        {
            if (tutorial.activeSelf) Fit();
        }

        // The dim's four rects around the cells (the board frame is dimmed too), and the top bubble from the rule cards' top edge down
        // to just above the board frame (2400 has a shelf above).
        void Fit()
        {
            var screen = ((RectTransform)tutorial.transform).rect;
            var topLeft = Local(board.Fill(0).rectTransform, 1);
            var bottomRight = Local(board.Fill(board.Board.Grid.Cells - 1).rectTransform, 3);
            if (dimEdges[0].gameObject.activeSelf)
            {
                Place(dimEdges[0], screen.xMin, topLeft.y, screen.xMax, screen.yMax);
                Place(dimEdges[1], screen.xMin, screen.yMin, screen.xMax, bottomRight.y);
                Place(dimEdges[2], screen.xMin, bottomRight.y, topLeft.x, topLeft.y);
                Place(dimEdges[3], bottomRight.x, bottomRight.y, screen.xMax, topLeft.y);
            }
            if (!topBubble.gameObject.activeSelf) return;
            var top = Local((RectTransform)RuleRow, 1).y;
            var bottom = topLeft.y + 40f;
            topBubble.localPosition = new Vector3(0f, (top + bottom) / 2f);
            topBubble.sizeDelta = new Vector2(topBubble.sizeDelta.x, top - bottom);
        }

        static void Place(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.localPosition = new Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f);
            rt.sizeDelta = new Vector2(xMax - xMin, yMax - yMin);
        }

        // A corner of target in the tutorial root's space: 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right (GetWorldCorners order).
        Vector3 Local(RectTransform target, int corner)
        {
            target.GetWorldCorners(corners);
            return tutorial.transform.InverseTransformPoint(corners[corner]);
        }

        readonly Vector3[] corners = new Vector3[4];

        public void HideHintBadges()
        {
            foreach (var role in HintButtons)
            {
                var button = stateful.GetButton(role).Button.transform;
                button.Find("Badge").gameObject.SetActive(false);
                button.Find("Play").gameObject.SetActive(false);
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
