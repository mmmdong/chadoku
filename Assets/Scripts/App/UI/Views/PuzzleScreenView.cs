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
        [SerializeField] LocalizeStringEvent progressLabel; // "puzzle_progress": 고양이 {0}/{1} · 실수 {2}
        [SerializeField] GameObject hardBadge;
        [SerializeField] Image[] hearts;
        [SerializeField] Sprite heartFull, heartEmpty;
        [SerializeField] GameObject xHintBadge;
        [SerializeField] TMP_Text xHintCount;
        [SerializeField] GameObject xHintPlay;              // orange ▶ while no free/stock X hint is left
        [SerializeField] GameObject thinkBanner;
        [SerializeField] LocalizeStringEvent thinkText;     // "think_T<n>"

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

        public void SetSize(int size, int k) => sizeLabel.SetKey(k == 2 ? "puzzle_size_k2" : "puzzle_size", size, size * k, k);

        public void SetHearts(int count)
        {
            for (var i = 0; i < hearts.Length; i++) hearts[i].sprite = i < count ? heartFull : heartEmpty;
        }

        public void SetProgress(int cats, int total, int mistakes) => progressLabel.Format(cats, total, mistakes);

        public void SetXHintBadge(int count)
        {
            xHintBadge.SetActive(count > 0);
            xHintPlay.SetActive(count <= 0);
            xHintCount.text = count.ToString();
        }

        public void SetThinkBanner(string key)
        {
            thinkBanner.SetActive(key != null);
            progressLabel.gameObject.SetActive(key == null); // the banner takes the progress line's place
            if (key != null) thinkText.SetKey(key);
        }
    }
}
