using System;
using System.Collections.Generic;
using DG.Tweening;
using R3;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public interface ILobbyScreenView : IScreenView
    {
        Observable<Unit> PlayClicked { get; }
        Observable<Unit> DailyClicked { get; }
        Observable<Unit> EventClicked { get; }
        Observable<Unit> TwoCatClicked { get; }
        Observable<Unit> CollectionClicked { get; }
        Observable<Unit> ShopClicked { get; }
        Observable<Unit> RoomClicked { get; }
        Observable<Unit> SettingsClicked { get; }
        RoomView Room { get; }
        void SetCoins(int coins);
        void SetLevel(int level, bool hard);
        void SetCollection(int owned, int total);
        void SetStreak(int days);
        /// <summary>Locked modes show the padlock; their button still fires so the presenter can explain.</summary>
        void SetLocks(bool daily, bool eventMode, bool twoCat);
        void SetDailyDot(bool visible);
        /// <summary>Badge on the Collection tile: a cat box is waiting.</summary>
        void SetCollectionDot(bool visible);
    }

    public interface IPuzzleScreenView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<Unit> UndoClicked { get; }
        Observable<Unit> ClearXClicked { get; }
        Observable<Unit> XHintClicked { get; }
        Observable<Unit> CatHintClicked { get; }
        Observable<Unit> ThinkClicked { get; }
        BoardView Board { get; }
        /// <summary>Title by mode: <paramref name="key"/> is a UI-table key ("puzzle_level", "puzzle_daily", ...), <paramref name="args"/> its arguments.</summary>
        void SetLevel(string key, object[] args, bool hard);
        /// <summary>Also words the rule cards for <paramref name="k"/> cats per unit.</summary>
        void SetSize(int size, int k);
        void SetHearts(int hearts);
        /// <summary>"X 다 지우기" is pressable only while the board shows an X.</summary>
        void SetClearX(bool any);
        /// <summary>Count badges of the X, cat and think tool buttons; 0 shows the orange ad icon instead.</summary>
        void SetHintBadges(int x, int cat, int think);
        /// <summary>Shows the localized one-line Think reason (<paramref name="key"/> = "think_T&lt;n&gt;", <paramref name="args"/> its unit names); null hides it.</summary>
        void SetThinkBanner(string key, params object[] args);
        /// <summary>One cat-head icon per region, tinted with its board colour (index = region).</summary>
        void SetRegions(IReadOnlyList<Color> colours, Sprite cat);
        /// <summary>A full region (K cats) shows <c>SetRegions</c>' cat instead of the head, popping when it fills.</summary>
        void SetRegionFull(int region, bool full);
        /// <summary>A floating "완성!" over a completed unit: at its last cell (a row's right end, a column's bottom), or at the cells' centre (<paramref name="centre"/>, regions).</summary>
        void FloatClear(IReadOnlyList<int> cells, bool centre);
        /// <summary>Removes the "완성!" labels still floating, e.g. before an end popup opens over the board.</summary>
        void ClearFloats();
        /// <summary>Shakes and red-tints the rule card a wrong cat broke.</summary>
        void ShakeRule(Nyangjari.Core.Rule rule);
        /// <summary>The lesson overlay on (rule cards and region row hidden; dim, bubbles and OK reset) or off (back to a normal level).</summary>
        void SetTutorialMode(bool on);
        /// <summary>Tutorial: "연습 {step}/{total}" in place of the size line.</summary>
        void SetTutorialStep(int step, int total);
        /// <summary>Tutorial bubbles: the mascot (<paramref name="icon"/>, null keeps it) and the rule on top, what to do at the bottom over the
        /// tools; a null key hides that bubble.</summary>
        void Say(Sprite icon, string topKey, string bottomKey);
        /// <summary>Tutorial: darkens the screen except these board cells; null takes the dim away.</summary>
        void Spotlight(IReadOnlyList<int> cells);
        /// <summary>Tutorial: the tool buttons without their count badges and orange ad icon (the lesson's hints are free).</summary>
        void HideHintBadges();
        /// <summary>The tool row; the tutorial hides it (SetTutorialMode) until its hint step.</summary>
        void ShowTools(bool on);
        /// <summary>Tutorial: the paw shows <paramref name="gesture"/> on <paramref name="cells"/> (drag = along them), looping; null hides it.</summary>
        void Point(IReadOnlyList<int> cells, PawGesture gesture);
        /// <summary>Idle nudge: wiggles that tool button.</summary>
        void Nudge(Nyangjari.Core.HintKind kind);
        void ShowToast(Sprite icon, string key, params object[] args);
    }

    public enum PawGesture { Tap, DoubleTap, Drag }

    /// <summary>Result popup arg: one cleared level.</summary>
    public sealed class ClearResult
    {
        public int Coins, Seconds, Mistakes, Hints;
        public GameMode Mode;
        /// <summary>Result title (UI-table key + arguments), by mode.</summary>
        public string TitleKey;
        public object[] TitleArgs;
        /// <summary>False hides "다음 레벨" (Daily, the last level of a list).</summary>
        public bool HasNext;
    }

    /// <summary>Back closes the popup with default = Lobby.</summary>
    public enum ResultChoice { Lobby, Next }

    /// <summary>The popup grants the 2× bonus itself (gate + commit) and stays open.</summary>
    public interface IResultPopupView : IPopupView
    {
        Observable<Unit> DoubleClicked { get; }
        Observable<Unit> NextClicked { get; }
        Observable<Unit> LobbyClicked { get; }
        void SetTitle(string key, object[] args);
        /// <summary>The clear grade under the title: its name and one-line comment (UI-table keys).</summary>
        void SetGrade(string titleKey, string lineKey);
        void SetCat(Sprite cat);
        void SetCoins(int coins);
        void SetStats(string time, int mistakes);
        void SetDoubleAvailable(bool available);
        void SetBox(int levelsLeft, float progress);
        /// <summary>Non-Main modes: no box bar; "다음" only while there is a next level; the Lobby button reads <paramref name="lobbyKey"/> (null = unchanged).</summary>
        void SetMode(bool showBox, bool showNext, string lobbyKey);
    }

    /// <summary>Back closes the popup with default = Restart. Revive and Coins mean the gate/payment already succeeded.</summary>
    public enum FailChoice { Restart, Revive, Coins }

    /// <summary>Arg: the failed Board.</summary>
    public interface IFailPopupView : IPopupView
    {
        Observable<Unit> ReviveClicked { get; }
        Observable<Unit> CoinsClicked { get; }
        Observable<Unit> RestartClicked { get; }
        void SetProgress(int cats, int total);
        void SetCoinContinue(int cost, bool affordable);
    }

    /// <summary>Message popup arg. <c>CoinCost</c> 0 hides the coin button, <c>ShowReward</c> adds the orange ▶ button; with neither the popup is an info box with OK.</summary>
    public sealed class MessageArgs
    {
        public string TitleKey, BodyKey;
        public object[] Args;
        public int CoinCost;
        public bool CanAfford = true, ShowReward;
        /// <summary>Optional picture above the buttons (info box only), e.g. a reward cat.</summary>
        public Sprite Icon;
    }

    /// <summary>Back closes the popup with default = Cancel. Reward means the gate already succeeded; Coins leaves the payment to the caller.</summary>
    public enum MessageChoice { Cancel = 0, Coins, Reward, Ok }

    public interface IMessagePopupView : IPopupView
    {
        Observable<Unit> CoinsClicked { get; }
        Observable<Unit> RewardClicked { get; }
        Observable<Unit> CancelClicked { get; }
        void Show(MessageArgs message);
    }

    /// <summary>Order = the toggle rows top to bottom.</summary>
    public enum SettingToggle { AutoX, Colorblind, Haptics, Notifications, Sound }

    /// <summary>Language buttons (<c>LanguageClicked</c> = locale code "ko"/"en"/"ja") and one toggle per <see cref="SettingToggle"/>.</summary>
    public interface ISettingsScreenView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<string> LanguageClicked { get; }
        Observable<(SettingToggle, bool)> ToggleChanged { get; }
        /// <summary>"규칙 다시 배우기": replays the tutorial.</summary>
        Observable<Unit> TutorialClicked { get; }
        /// <summary>Highlights the current language button.</summary>
        void SetLanguage(string code);
        /// <summary>Sets a toggle without raising <c>ToggleChanged</c>.</summary>
        void SetToggle(SettingToggle toggle, bool on);
        void SetVersion(string version);
    }

    /// <summary>Back closes the popup with default = Later. Open means at least one box was opened (gate, roll and commit all happened in the popup).</summary>
    public enum BoxChoice { Later = 0, Open }

    /// <summary>Cat box. No arg: the popup opens boxes itself while <c>boxesPending</c> lasts and shows each result.</summary>
    public interface IBoxPopupView : IPopupView
    {
        Observable<Unit> OpenClicked { get; }
        Observable<Unit> LaterClicked { get; }
        /// <summary>Closed-box state: the box icon, "열기 ▶" and "나중에".</summary>
        void SetBox(Sprite box);
        /// <summary>Result: a new cat (<paramref name="catKey"/>/<paramref name="rarityKey"/> are UI-table keys) or, with a null <paramref name="cat"/>, the coin refund.</summary>
        /// <returns>The shake, burst and reveal animation; the presenter waits for it (<c>IsActive</c>) before offering the next box.</returns>
        Tween Reveal(Sprite cat, string catKey, string rarityKey, int refund);
        /// <summary>Shown while another box is pending.</summary>
        void SetOpenAvailable(bool available);
    }

    /// <summary>Generic tile: the Collection, Shop and level-list ListView grids and the Room's item row.</summary>
    public sealed class TileData
    {
        /// <summary>Payload for the presenter (cat index, furniture index, level number).</summary>
        public int Id;
        public Sprite Icon;
        /// <summary>UI-table keys; null hides the text. Status is a small caption (rarity, "owned").</summary>
        public string LabelKey, StatusKey;
        /// <summary>Arguments of the label string (e.g. a level number).</summary>
        public object[] LabelArgs;
        /// <summary>&gt; 0 shows the coin price.</summary>
        public int Price;
        /// <summary>Card colour (rarity).</summary>
        public Color Tint = Color.white;
        public bool Selected;
        /// <summary>Not found yet: cream silhouette with "?", "누구일까요?" and the rarity.</summary>
        public bool Locked;
    }

    public interface ICollectionScreenView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<Unit> OpenBoxClicked { get; }
        Observable<TileData> TileClicked { get; }
        IDisposable BindTiles(ReactiveList<TileData> tiles);
        void SetHeader(int owned, int total);
        /// <summary>0 hides the "상자 열기" button.</summary>
        void SetBoxes(int pending);
    }

    public enum ShopTab { Furniture, Hints }

    /// <summary>Furniture tab = a ListView of 24 tiles; hints tab = one buy row per hint pack (X, cat, think). Coins only.</summary>
    public interface IShopScreenView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<ShopTab> TabClicked { get; }
        Observable<TileData> TileClicked { get; }
        Observable<Nyangjari.Core.HintKind> BuyHintsClicked { get; }
        IDisposable BindTiles(ReactiveList<TileData> tiles);
        void SetCoins(int coins);
        void SetTab(ShopTab tab);
        /// <summary>Pack size/cost for that kind's row, current stock, and whether its buy button is enabled.</summary>
        void SetHints(Nyangjari.Core.HintKind kind, int packSize, int cost, int stock, bool affordable);
    }

    /// <summary>Live RoomView on top, 8 slot tabs, then 3 fixed item tiles for the selected slot.</summary>
    public interface IRoomScreenView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<int> SlotClicked { get; }
        Observable<TileData> TileClicked { get; }
        RoomView Room { get; }
        void SetCoins(int coins);
        void SetSlot(int slot);
        /// <summary>The 3 items of the selected slot (TileData.Id = furniture id).</summary>
        void SetItems(IReadOnlyList<TileData> items);
    }

    /// <summary>Back + a ListView of level tiles (TileData.Id = level number): the Event and Two-Cat screens.</summary>
    public interface ILevelListView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<TileData> TileClicked { get; }
        IDisposable BindTiles(ReactiveList<TileData> tiles);
    }

    /// <summary>One calendar slot. <c>Date</c> 0 = a blank slot outside the month.</summary>
    public struct DayCell
    {
        public int Date, Day;
        public bool Stamped, Today;
        /// <summary>Free = today, NeedsGate = past (orange ▶), Locked = future (dim).</summary>
        public Nyangjari.Core.DailyAccess Access;
    }

    /// <summary>Month grid of 42 slots (Sunday first). Cell buttons are named <c>Day_yyyymmdd</c> (blank ones <c>Day_Empty</c>).</summary>
    public interface IDailyScreenView : IScreenView
    {
        Observable<Unit> BackClicked { get; }
        Observable<Unit> PrevClicked { get; }
        Observable<Unit> NextClicked { get; }
        Observable<int> DayClicked { get; }
        void SetMonth(int year, int month, bool canPrev, bool canNext);
        void SetDays(IReadOnlyList<DayCell> cells);
    }

    public interface IEventScreenView : ILevelListView
    {
        void SetHeader(Sprite banner, int theme, int daysLeft, int cleared, int total);
        /// <summary>The limited cat promised for finishing the week (<paramref name="catKey"/> = "cat_NN").</summary>
        void SetReward(Sprite cat, string catKey);
    }

    public interface ITwoCatScreenView : ILevelListView
    {
        void SetProgress(int cleared, int total);
    }
}
