using R3;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class FailPopupView : MonoBehaviour, IFailPopupView
    {
        [SerializeField] Button reviveButton, coinsButton, restartButton;
        [SerializeField] LocalizeStringEvent progress;  // "fail_progress": 고양이 {0}/{1}마리 찾았어요
        [SerializeField] LocalizeStringEvent coinLabel; // "fail_coins": 코인 {0}으로 이어하기

        public Observable<Unit> ReviveClicked => reviveButton.OnClickAsObservable();
        public Observable<Unit> CoinsClicked => coinsButton.OnClickAsObservable();
        public Observable<Unit> RestartClicked => restartButton.OnClickAsObservable();

        public void SetProgress(int cats, int total) => progress.Format(cats, total);

        public void SetCoinContinue(int cost, bool affordable)
        {
            coinLabel.Format(cost);
            coinsButton.interactable = affordable;
            coinsButton.GetComponent<Outline>().enabled = affordable; // the disabled tint is see-through
        }
    }
}
