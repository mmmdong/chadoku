using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public sealed class FailPopupView : MonoBehaviour, IFailPopupView
    {
        [SerializeField] StatefulComponent stateful;

        public Observable<Unit> ReviveClicked => stateful.OnClickAsObservable(ButtonRole.Revive);
        public Observable<Unit> CoinsClicked => stateful.OnClickAsObservable(ButtonRole.Coins);
        public Observable<Unit> RestartClicked => stateful.OnClickAsObservable(ButtonRole.Restart);

        public void SetProgress(int cats, int total) => stateful.Label(TextRole.Progress).Format(cats, total); // "fail_progress": 고양이 {0}/{1}마리 찾았어요

        public void SetCoinContinue(int cost, bool affordable)
        {
            stateful.Label(TextRole.CoinLabel).Format(cost); // "fail_coins": 코인 {0}으로 이어하기
            // Unaffordable also drops the outline: the disabled tint is see-through.
            stateful.SetStateAsync(affordable ? StateRole.CoinsAffordable : StateRole.CoinsUnaffordable).Forget();
        }
    }
}
