using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public sealed class LobbyScreenView : MonoBehaviour, ILobbyScreenView
    {
        [SerializeField] StatefulComponent stateful;
        [SerializeField] RoomView room;

        int shownCoins = -1;

        public Observable<Unit> PlayClicked => stateful.OnClickAsObservable(ButtonRole.Play);
        public Observable<Unit> DailyClicked => stateful.OnClickAsObservable(ButtonRole.Daily);
        public Observable<Unit> EventClicked => stateful.OnClickAsObservable(ButtonRole.Event);
        public Observable<Unit> TwoCatClicked => stateful.OnClickAsObservable(ButtonRole.TwoCat);
        public Observable<Unit> CollectionClicked => stateful.OnClickAsObservable(ButtonRole.Collection);
        public Observable<Unit> ShopClicked => stateful.OnClickAsObservable(ButtonRole.Shop);
        public Observable<Unit> RoomClicked => stateful.OnClickAsObservable(ButtonRole.Room);
        public Observable<Unit> SettingsClicked => stateful.OnClickAsObservable(ButtonRole.Settings);
        public RoomView Room => room;

        public void SetCoins(int coins) => stateful.GetText(TextRole.Coins).TMP.SetCoins(coins, ref shownCoins);

        public void SetLevel(int level, bool hard)
        {
            stateful.Label(TextRole.PlayLabel).Format(level); // "lobby_play": 레벨 {0} 시작
            stateful.GetObject(ObjectRole.HardBadge).Object.SetActive(hard);
        }

        public void SetCollection(int owned, int total) => stateful.Label(TextRole.CollectionLabel).Format(owned, total); // "lobby_collection": 고양이 방 · 컬렉션 {0}/{1}

        public void SetStreak(int days) => stateful.Label(TextRole.StreakLabel).Format(days); // "lobby_streak": 연속 접속 {0}일째

        // A locked tile is faded, shows its Lock instead of its Icon and drops its outline (it would show through the fade).
        public void SetLocks(bool daily, bool eventMode, bool twoCat)
        {
            stateful.SetStateAsync(daily ? StateRole.DailyLocked : StateRole.DailyUnlocked).Forget();
            stateful.SetStateAsync(eventMode ? StateRole.EventLocked : StateRole.EventUnlocked).Forget();
            stateful.SetStateAsync(twoCat ? StateRole.TwoCatLocked : StateRole.TwoCatUnlocked).Forget();
        }

        public void SetDailyDot(bool visible) => stateful.GetObject(ObjectRole.DailyDot).Object.SetActive(visible);

        public void SetCollectionDot(bool visible) => stateful.GetObject(ObjectRole.CollectionDot).Object.SetActive(visible);
    }
}
