using Coffee.UIExtensions;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Components;

namespace Nyangjari.App
{
    public sealed class ResultPopupView : MonoBehaviour, IResultPopupView
    {
        [SerializeField] StatefulComponent stateful;
        [SerializeField] UIParticle cheerBurst; // confetti around the cat when the popup opens

        LocalizeStringEvent coins; // "result_coins": +{0} 코인
        int shownCoins; // the number on screen while it counts

        void Awake() => coins = stateful.Label(TextRole.Coins);

        public Observable<Unit> DoubleClicked => stateful.OnClickAsObservable(ButtonRole.Double);
        public Observable<Unit> NextClicked => stateful.OnClickAsObservable(ButtonRole.Next);
        public Observable<Unit> LobbyClicked => stateful.OnClickAsObservable(ButtonRole.Lobby);

        public void SetTitle(string key, object[] args) => stateful.Label(TextRole.Title).SetKey(key, args); // "result_title" (set per mode): 레벨 {0} 클리어!

        public void SetGrade(string titleKey, string lineKey)
        {
            stateful.Label(TextRole.Grade).SetKey(titleKey);    // "grade_<tier>"
            stateful.Label(TextRole.GradeLine).SetKey(lineKey); // "grade_<tier>_line"
        }

        public void SetCat(Sprite sprite)
        {
            stateful.SetImageByRole(ImageRole.Cat, sprite);
            cheerBurst.Clear(); // a pooled popup closed mid-burst is only paused: Play() alone would resume the old tail
            cheerBurst.Play();
        }

        /// <summary>Counts up to <paramref name="value"/>: from 0 when the popup opens, from the old amount when doubled.</summary>
        public void SetCoins(int value)
        {
            coins.DOKill();
            ShowCoins(IdleMotion.Still ? value : shownCoins);
            if (value == shownCoins) return;
            DOTween.To(() => shownCoins, v => { if (v != shownCoins) ShowCoins(v); }, value, .6f)
                .SetDelay(.2f).SetEase(Ease.OutQuad).SetTarget(coins).SetUpdate(true).SetLink(gameObject);
        }

        void ShowCoins(int value)
        {
            shownCoins = value;
            coins.Format(value);
        }

        void OnDisable()
        {
            coins.DOKill();
            shownCoins = 0; // a pooled popup counts from 0 again next time
        }

        public void SetStats(string time, int mistakes) => stateful.Label(TextRole.Stats).Format(time, mistakes); // "result_stats": 시간 {0} · 실수 {1}회
        public void SetDoubleAvailable(bool available) => stateful.GetButton(ButtonRole.Double).Button.gameObject.SetActive(available);

        public void SetBox(int levelsLeft, float progress)
        {
            stateful.Label(TextRole.BoxLabel).Format(levelsLeft); // "result_box": 고양이 상자까지 {0}레벨
            ((RectTransform)stateful.GetObject(ObjectRole.BoxFill).Object.transform).anchorMax = new Vector2(progress, 1f); // stretched in its bar
        }

        public void SetMode(bool showBox, bool showNext, string lobbyKey)
        {
            stateful.SetStateAsync(showBox ? StateRole.BoxProgressShown : StateRole.BoxProgressHidden).Forget();
            stateful.GetButton(ButtonRole.Next).Button.gameObject.SetActive(showNext);
            if (lobbyKey != null) stateful.Label(TextRole.LobbyLabel).SetKey(lobbyKey);
        }
    }
}
