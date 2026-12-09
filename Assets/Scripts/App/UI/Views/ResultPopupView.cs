using R3;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class ResultPopupView : MonoBehaviour, IResultPopupView
    {
        [SerializeField] Button doubleButton, nextButton, lobbyButton;
        [SerializeField] Image cat;
        [SerializeField] RectTransform boxFill; // stretched in its bar; anchorMax.x = progress
        [SerializeField] LocalizeStringEvent title; // "result_title" (set per mode by SetTitle): 레벨 {0} 클리어!
        [SerializeField] LocalizeStringEvent coins; // "result_coins": +{0} 코인
        [SerializeField] LocalizeStringEvent stats; // "result_stats": 시간 {0} · 실수 {1}회
        [SerializeField] LocalizeStringEvent box;   // "result_box": 고양이 상자까지 {0}레벨

        public Observable<Unit> DoubleClicked => doubleButton.OnClickAsObservable();
        public Observable<Unit> NextClicked => nextButton.OnClickAsObservable();
        public Observable<Unit> LobbyClicked => lobbyButton.OnClickAsObservable();

        public void SetTitle(string key, object[] args) => title.SetKey(key, args);
        public void SetCat(Sprite sprite) => cat.sprite = sprite;
        public void SetCoins(int value) => coins.Format(value);
        public void SetStats(string time, int mistakes) => stats.Format(time, mistakes);
        public void SetDoubleAvailable(bool available) => doubleButton.gameObject.SetActive(available);

        public void SetBox(int levelsLeft, float progress)
        {
            box.Format(levelsLeft);
            boxFill.anchorMax = new Vector2(progress, 1f);
        }

        public void SetMode(bool showBox, bool showNext, string lobbyKey)
        {
            box.gameObject.SetActive(showBox);
            boxFill.transform.parent.gameObject.SetActive(showBox);
            nextButton.gameObject.SetActive(showNext);
            if (lobbyKey != null) lobbyButton.GetComponentInChildren<LocalizeStringEvent>().SetKey(lobbyKey);
        }
    }
}
