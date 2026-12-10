using System.Collections.Generic;
using DG.Tweening;
using Nyangjari.Core;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class PuzzleScreenView : MonoBehaviour, IPuzzleScreenView
    {
        [SerializeField] Button backButton, undoButton, xHintButton, catHintButton, thinkButton;
        [SerializeField] BoardView board;
        [SerializeField] LocalizeStringEvent levelLabel;    // "puzzle_level" (set per mode by SetLevel): 레벨 {0}
        [SerializeField] LocalizeStringEvent sizeLabel;     // "puzzle_size" / "puzzle_size_k2": {0}×{0} · 고양이 {1}마리 / {2}마리씩
        [SerializeField] GameObject hardBadge;
        [SerializeField] Image[] hearts;
        [SerializeField] Sprite heartFull, heartEmpty;
        // X, cat, think tool buttons: the count badge, its number, and the orange ▶ shown instead at 0.
        [SerializeField] GameObject[] hintBadges;
        [SerializeField] TMP_Text[] hintCounts;
        [SerializeField] GameObject[] hintPlays;
        [SerializeField] GameObject thinkBanner;
        [SerializeField] LocalizeStringEvent thinkText;     // "think_T<n>"
        [SerializeField] Image[] ruleCards;                 // Rule order: line, region, touch
        [SerializeField] LocalizeStringEvent lineRule, regionRule; // "rule_line(_k2)", "rule_region(_k2)"
        [SerializeField] Image regionIcon;                  // inactive template in the region row
        [SerializeField] Sprite catHead;
        [SerializeField] RectTransform clearFx;             // inactive template: pill + "fx_clear"
        [SerializeField] Toast toast;
        [SerializeField] Color ruleBrokenColor = new Color(1f, .62f, .58f);

        readonly List<Image> regionIcons = new List<Image>();
        readonly List<GameObject> floats = new List<GameObject>(); // "완성!" labels still in the air
        IReadOnlyList<Color> regionColours;
        Sprite fullCat;

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<Unit> UndoClicked => undoButton.OnClickAsObservable();
        public Observable<Unit> XHintClicked => xHintButton.OnClickAsObservable();
        public Observable<Unit> CatHintClicked => catHintButton.OnClickAsObservable();
        public Observable<Unit> ThinkClicked => thinkButton.OnClickAsObservable();
        public BoardView Board => board;

        public void SetLevel(string key, object[] args, bool hard)
        {
            levelLabel.SetKey(key, args);
            hardBadge.SetActive(hard);
        }

        public void SetSize(int size, int k)
        {
            sizeLabel.SetKey(k == 2 ? "puzzle_size_k2" : "puzzle_size", size, size * k, k);
            lineRule.SetKey(k == 2 ? "rule_line_k2" : "rule_line");
            regionRule.SetKey(k == 2 ? "rule_region_k2" : "rule_region");
        }

        public void SetHearts(int count)
        {
            for (var i = 0; i < hearts.Length; i++) hearts[i].sprite = i < count ? heartFull : heartEmpty;
        }

        public void SetHintBadges(int x, int cat, int think)
        {
            var counts = new[] { x, cat, think };
            for (var i = 0; i < counts.Length; i++)
            {
                hintBadges[i].SetActive(counts[i] > 0);
                hintPlays[i].SetActive(counts[i] <= 0);
                hintCounts[i].text = counts[i].ToString();
            }
        }

        public void SetThinkBanner(string key, params object[] args)
        {
            thinkBanner.SetActive(key != null);
            if (key != null) thinkText.SetKey(key, args);
        }

        public void SetRegions(IReadOnlyList<Color> colours, Sprite cat)
        {
            regionColours = colours;
            fullCat = cat;
            while (regionIcons.Count < colours.Count) regionIcons.Add(Instantiate(regionIcon, regionIcon.transform.parent));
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
            var fx = Instantiate(clearFx, clearFx.parent);
            fx.gameObject.SetActive(true);
            fx.position = at;
            var limit = (((RectTransform)fx.parent).rect.width - fx.rect.width) / 2f - 20f; // a row's end label stays on screen
            fx.anchoredPosition = new Vector2(Mathf.Clamp(fx.anchoredPosition.x, -limit, limit), fx.anchoredPosition.y);
            fx.localScale = Vector3.one * .5f;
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
            var card = ruleCards[(int)rule];
            card.DOKill(true);
            card.rectTransform.DOKill(true);
            card.DOColor(ruleBrokenColor, .15f).SetLoops(4, LoopType.Yoyo).SetUpdate(true).SetLink(card.gameObject);
            card.rectTransform.DOPunchAnchorPos(new Vector2(18f, 0f), .5f, 12).SetUpdate(true).SetLink(card.gameObject);
        }

        public void ShowToast(Sprite icon, string key, params object[] args) => toast.Show(icon, key, args);
    }
}
