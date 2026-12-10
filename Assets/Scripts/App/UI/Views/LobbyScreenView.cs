using R3;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class LobbyScreenView : MonoBehaviour, ILobbyScreenView
    {
        [SerializeField] TMP_Text coinsText;
        [SerializeField] Button playButton, dailyButton, eventButton, twoCatButton, collectionButton, shopButton, roomButton, settingsButton;
        [SerializeField] LocalizeStringEvent playLabel;       // "lobby_play": 레벨 {0} 시작
        [SerializeField] LocalizeStringEvent collectionLabel; // "lobby_collection": 고양이 방 · 컬렉션 {0}/{1}
        [SerializeField] LocalizeStringEvent streakLabel;     // "lobby_streak": 연속 접속 {0}일째
        [SerializeField] GameObject hardBadge;
        [SerializeField] RoomView room;

        int shownCoins = -1;

        public Observable<Unit> PlayClicked => playButton.OnClickAsObservable();
        public Observable<Unit> DailyClicked => dailyButton.OnClickAsObservable();
        public Observable<Unit> EventClicked => eventButton.OnClickAsObservable();
        public Observable<Unit> TwoCatClicked => twoCatButton.OnClickAsObservable();
        public Observable<Unit> CollectionClicked => collectionButton.OnClickAsObservable();
        public Observable<Unit> ShopClicked => shopButton.OnClickAsObservable();
        public Observable<Unit> RoomClicked => roomButton.OnClickAsObservable();
        public Observable<Unit> SettingsClicked => settingsButton.OnClickAsObservable();
        public RoomView Room => room;

        public void SetCoins(int coins) => coinsText.SetCoins(coins, ref shownCoins);

        public void SetLevel(int level, bool hard)
        {
            playLabel.Format(level);
            hardBadge.SetActive(hard);
        }

        public void SetCollection(int owned, int total) => collectionLabel.Format(owned, total);

        public void SetStreak(int days) => streakLabel.Format(days);

        // Tiles are built as Tile(Button, CanvasGroup) > Icon, Label, Lock, [Dot].
        public void SetLocks(bool daily, bool eventMode, bool twoCat)
        {
            SetLock(dailyButton, daily);
            SetLock(eventButton, eventMode);
            SetLock(twoCatButton, twoCat);
        }

        public void SetDailyDot(bool visible) => dailyButton.transform.Find("Dot").gameObject.SetActive(visible);

        public void SetCollectionDot(bool visible) => collectionButton.transform.Find("Dot").gameObject.SetActive(visible);

        static void SetLock(Button tile, bool locked)
        {
            tile.GetComponent<CanvasGroup>().alpha = locked ? 0.6f : 1f;
            tile.GetComponent<Outline>().enabled = !locked; // faded, the outline would show through the tile
            tile.transform.Find("Lock").gameObject.SetActive(locked);
            tile.transform.Find("Icon").gameObject.SetActive(!locked);
        }
    }
}
