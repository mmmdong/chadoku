using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Nyangjari.Core;
using R3;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UIFramework;

namespace Nyangjari.App
{
    /// <summary>Base for every presenter: <see cref="Ct"/> is cancelled when the view closes. Pass it to every await.</summary>
    public abstract class GamePresenter : Presenter
    {
        readonly CancellationTokenSource cts = new CancellationTokenSource();

        protected CancellationToken Ct => cts.Token;

        /// <summary>Button clicks go through <c>ThrottleFirst(ClickThrottle)</c>.</summary>
        protected static readonly TimeSpan ClickThrottle = TimeSpan.FromSeconds(0.4);

        /// <summary>Subscribes a button stream, throttled by <see cref="ClickThrottle"/>, for the presenter's lifetime.</summary>
        protected void OnClick<T>(Observable<T> click, Action<T> action) => Disposables.Add(click.ThrottleFirst(ClickThrottle).Subscribe(action));

        public override void Dispose()
        {
            cts.Cancel();
            base.Dispose();
        }
    }

    public sealed class LobbyScreenPresenter : GamePresenter
    {
        readonly ILobbyScreenView view;
        readonly Game game;
        readonly Navigator navigator;

        public LobbyScreenPresenter(ILobbyScreenView view, Game game, Navigator navigator)
        {
            this.view = view;
            this.game = game;
            this.navigator = navigator;
        }

        public override void Initialize()
        {
            Refresh();
            Disposables.Add(game.Changed.Subscribe(_ => Refresh()));
            OnClick(view.PlayClicked, _ =>
            {
                game.Play = new PlayRequest(GameMode.Main, MainLevel);
                navigator.PushAsync<IPuzzleScreenView>(Ct).Forget();
            });
            // Unlocked modes open their screen; locked ones explain when they open.
            var t = game.Config.tuning;
            Gate(view.DailyClicked, Unlocks.Daily, t.unlockDailyLevel, () => navigator.PushAsync<IDailyScreenView>(Ct).Forget());
            Gate(view.EventClicked, Unlocks.Event, t.unlockEventLevel, () => navigator.PushAsync<IEventScreenView>(Ct).Forget());
            Gate(view.TwoCatClicked, Unlocks.TwoCat, t.unlockTwoCatLevel, () => navigator.PushAsync<ITwoCatScreenView>(Ct).Forget());
            OnClick(view.CollectionClicked, _ => navigator.PushAsync<ICollectionScreenView>(Ct).Forget());
            OnClick(view.ShopClicked, _ => navigator.PushAsync<IShopScreenView>(Ct).Forget());
            OnClick(view.RoomClicked, _ => navigator.PushAsync<IRoomScreenView>(Ct).Forget());
            OnClick(view.SettingsClicked, _ => navigator.PushAsync<ISettingsScreenView>(Ct).Forget());
        }

        void Gate(Observable<Unit> click, Func<SaveData, GameConfig, bool> unlocked, int level, Action open) =>
            OnClick(click, _ =>
            {
                if (unlocked(game.Save, game.Config.tuning))
                {
                    open();
                    return;
                }
                navigator.ShowPopupAsync<IMessagePopupView, MessageArgs, MessageChoice>(
                    new MessageArgs { TitleKey = "lobby_locked_title", BodyKey = "lobby_locked_body", Args = new object[] { level } }, Ct).Forget();
            });

        // ponytail: past the last bundled level the button replays it; weekly packs (+100) will extend MainPack.
        int MainLevel => Math.Min(game.Save.nextLevel, game.MainPack.levels.Count);

        void Refresh()
        {
            var save = game.Save;
            view.SetCoins(save.coins);
            view.SetLevel(MainLevel, game.MainPack.levels[MainLevel - 1].tier == 2);
            view.SetCollection(save.ownedCats.Count, GameConfigAsset.CatCount);
            view.SetStreak(save.streakDays);
            view.SetCollectionDot(save.boxesPending > 0);
            view.Room.Render(save, game.Config);
            var t = game.Config.tuning;
            view.SetLocks(!Unlocks.Daily(save, t), !Unlocks.Event(save, t), !Unlocks.TwoCat(save, t));
            view.SetDailyDot(Unlocks.Daily(save, t) && !save.dailyStamps.Contains(Meta.ToInt(Game.Clock())));
        }
    }

    /// <summary>Language (the PlayerPref locale selector persists it) and the save's toggles (auto-X, colour-blind, haptics, notifications, sound).</summary>
    public sealed class SettingsScreenPresenter : GamePresenter
    {
        readonly ISettingsScreenView view;
        readonly Game game;
        readonly Navigator navigator;

        public SettingsScreenPresenter(ISettingsScreenView view, Game game, Navigator navigator)
        {
            this.view = view;
            this.game = game;
            this.navigator = navigator;
        }

        public override void Initialize()
        {
            var save = game.Save;
            view.SetToggle(SettingToggle.AutoX, save.autoX);
            view.SetToggle(SettingToggle.Colorblind, save.colorblind);
            view.SetToggle(SettingToggle.Haptics, save.haptics);
            view.SetToggle(SettingToggle.Notifications, save.notifications);
            view.SetToggle(SettingToggle.Sound, save.sound);
            view.SetLanguage(LocalizationSettings.SelectedLocale.Identifier.Code);
            view.SetVersion(Application.version);
            OnClick(view.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            OnClick(view.TutorialClicked, _ =>
            {
                game.Play = new PlayRequest(GameMode.Tutorial, 1);
                navigator.PushAsync<IPuzzleScreenView>(Ct).Forget();
            });
            Disposables.Add(view.LanguageClicked.Subscribe(code =>
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
                view.SetLanguage(code);
            }));
            Disposables.Add(view.ToggleChanged.Subscribe(t =>
            {
                switch (t.Item1)
                {
                    case SettingToggle.AutoX: save.autoX = t.Item2; break;
                    case SettingToggle.Colorblind: save.colorblind = t.Item2; break;
                    case SettingToggle.Haptics: save.haptics = t.Item2; break;
                    case SettingToggle.Notifications: save.notifications = t.Item2; break;
                    default: save.sound = t.Item2; break;
                }
                if (t.Item1 == SettingToggle.Sound) Sfx.Music(game.Config.bgm, t.Item2);
                if (t.Item1 == SettingToggle.Notifications)
                {
                    LocalNotifications.RequestPermission(t.Item2);
                    LocalNotifications.Reschedule(save, Game.Clock(), game.Config.tuning);
                }
                game.Commit();
            }));
        }
    }

    /// <summary>30 cats as ListView tiles: tap an owned one to wear it on the board. A pending box can be opened from the top.</summary>
    public sealed class CollectionScreenPresenter : GamePresenter
    {
        // Common / rare / limited card colours.
        static readonly Color[] RarityTint = { new Color(.91f, .94f, 1f), new Color(.86f, .80f, .98f), new Color(1f, .91f, .55f) };

        readonly ICollectionScreenView view;
        readonly Game game;
        readonly Navigator navigator;
        readonly ReactiveList<TileData> tiles = new ReactiveList<TileData>();

        public CollectionScreenPresenter(ICollectionScreenView view, Game game, Navigator navigator)
        {
            this.view = view;
            this.game = game;
            this.navigator = navigator;
        }

        public override void Initialize()
        {
            for (var i = 0; i < GameConfigAsset.CatCount; i++) tiles.Add(Build(i));
            Disposables.Add(tiles);
            Disposables.Add(view.BindTiles(tiles));
            RefreshHeader();
            Disposables.Add(game.Changed.Subscribe(_ => Refresh()));
            OnClick(view.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            OnClick(view.OpenBoxClicked, _ => navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>(Ct).Forget());
            Disposables.Add(view.TileClicked.Subscribe(tile =>
            {
                if (tile.Locked) return;
                game.Save.selectedSkin = tile.Id;
                game.Commit();
            }));
        }

        TileData Build(int cat)
        {
            var save = game.Save;
            var rarity = GameConfigAsset.RarityOf(cat);
            return new TileData
            {
                Id = cat,
                Icon = game.Config.catSprites[cat],
                LabelKey = $"cat_{cat:00}",
                StatusKey = "rarity_" + rarity.ToString().ToLowerInvariant(),
                Tint = RarityTint[(int)rarity],
                Locked = !save.ownedCats.Contains(cat),
                Selected = Math.Max(0, save.selectedSkin) == cat && save.ownedCats.Contains(cat),
            };
        }

        void Refresh()
        {
            for (var i = 0; i < tiles.Count; i++) tiles[i] = Build(i);
            RefreshHeader();
        }

        void RefreshHeader()
        {
            view.SetHeader(game.Save.ownedCats.Count, GameConfigAsset.CatCount);
            view.SetBoxes(game.Save.boxesPending);
        }
    }

    /// <summary>"열기 ▶" goes through the gate (G4: no timer), rolls, commits and reveals; "나중에" keeps the pending box.</summary>
    public sealed class BoxPopupPresenter : GamePresenter
    {
        readonly IBoxPopupView view;
        readonly PopupResult<BoxChoice> result;
        readonly Game game;
        readonly IRewardGate gate;
        readonly System.Random rng = new System.Random();
        bool opened;

        public BoxPopupPresenter(IBoxPopupView view, PopupResult<BoxChoice> result, Game game, IRewardGate gate)
        {
            this.view = view;
            this.result = result;
            this.game = game;
            this.gate = gate;
        }

        public override void Initialize()
        {
            view.SetBox(game.Config.icons.box);
            OnClick(view.OpenClicked, _ => OpenAsync().Forget());
            OnClick(view.LaterClicked, _ => result.Complete(opened ? BoxChoice.Open : BoxChoice.Later));
        }

        async UniTaskVoid OpenAsync()
        {
            if (!await gate.ShowAsync(RewardPlacement.BoxOpen, Ct)) return;
            var roll = CatBox.Open(game.Save, rng, game.Config.tuning);
            if (roll == null) return;
            game.Commit();
            opened = true;
            Sfx.Play(game.Config.sfxBox, game.Save.sound);
            var r = roll.Value;
            var reveal = r.cat >= 0
                ? view.Reveal(game.Config.catSprites[r.cat], $"cat_{r.cat:00}", "rarity_" + Meta.RarityOf(r.cat).ToString().ToLowerInvariant(), 0)
                : view.Reveal(null, null, null, r.refund);
            await UniTask.WaitWhile(() => reveal.IsActive(), cancellationToken: Ct);
            view.SetOpenAvailable(game.Save.boxesPending > 0);
        }
    }

    /// <summary>Shared by the Shop and the Room: furniture tiles and the coin purchase confirm.</summary>
    public abstract class FurniturePresenter : GamePresenter
    {
        protected readonly Game game;
        protected readonly Navigator navigator;

        protected FurniturePresenter(Game game, Navigator navigator)
        {
            this.game = game;
            this.navigator = navigator;
        }

        /// <summary>Tile for furniture id: price while unowned, else "보유", or "장착됨" with the selected outline.</summary>
        protected TileData FurnitureTile(int id)
        {
            var save = game.Save;
            var owned = save.ownedFurniture.Contains(id);
            var equipped = owned && Furniture.IsEquipped(save, id);
            return new TileData
            {
                Id = id,
                Icon = game.Config.furnitureSprites[id],
                LabelKey = $"furn_{id:00}",
                StatusKey = equipped ? "shop_equipped" : owned ? "shop_owned" : null,
                Price = owned ? 0 : game.Config.tuning.furniturePrices[id],
                Selected = equipped,
            };
        }

        /// <summary>Confirm popup (blue coin button, disabled when short), then spends and adds the item. The caller commits.</summary>
        protected async UniTask<bool> BuyAsync(int id)
        {
            var price = game.Config.tuning.furniturePrices[id];
            var choice = await navigator.ShowPopupAsync<IMessagePopupView, MessageArgs, MessageChoice>(
                new MessageArgs
                {
                    TitleKey = "shop_buy_title", BodyKey = "shop_buy_body", Args = new object[] { price },
                    CoinCost = price, CanAfford = game.Save.coins >= price,
                }, Ct);
            return choice == MessageChoice.Coins && Furniture.TryBuy(game.Save, id, game.Config.tuning);
        }
    }

    /// <summary>Furniture tab (24 tiles: tap = buy with confirm, or equip when owned) and hints tab (X, cat and think hint packs for coins).</summary>
    public sealed class ShopScreenPresenter : FurniturePresenter
    {
        readonly IShopScreenView view;
        readonly ReactiveList<TileData> tiles = new ReactiveList<TileData>();

        public ShopScreenPresenter(IShopScreenView view, Game game, Navigator navigator) : base(game, navigator)
        {
            this.view = view;
        }

        public override void Initialize()
        {
            for (var i = 0; i < GameConfigAsset.FurnitureSlots * GameConfigAsset.ItemsPerSlot; i++) tiles.Add(FurnitureTile(i));
            Disposables.Add(tiles);
            Disposables.Add(view.BindTiles(tiles));
            view.SetTab(ShopTab.Furniture);
            RefreshHeader();
            Disposables.Add(game.Changed.Subscribe(_ => Refresh()));
            OnClick(view.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            Disposables.Add(view.TabClicked.Subscribe(view.SetTab));
            Disposables.Add(view.TileClicked.Subscribe(tile => TileAsync(tile.Id).Forget()));
            OnClick(view.BuyHintsClicked, kind =>
            {
                if (HintStock.BuyPack(game.Save, kind, game.Config.tuning)) game.Commit();
            });
        }

        async UniTaskVoid TileAsync(int id)
        {
            var save = game.Save;
            if (save.ownedFurniture.Contains(id)) Furniture.Equip(save, id);
            else if (!await BuyAsync(id)) return;
            game.Commit();
        }

        void Refresh()
        {
            for (var i = 0; i < tiles.Count; i++) tiles[i] = FurnitureTile(i);
            RefreshHeader();
        }

        void RefreshHeader()
        {
            var save = game.Save;
            view.SetCoins(save.coins);
            foreach (HintKind kind in Enum.GetValues(typeof(HintKind)))
            {
                var (size, cost) = HintStock.Pack(game.Config.tuning, kind);
                view.SetHints(kind, size, cost, HintStock.Of(save, kind), save.coins >= cost);
            }
        }
    }

    /// <summary>Slot tabs and the selected slot's 3 items: buy (confirm) then equip, or equip, or tap the equipped object again to remove it.</summary>
    public sealed class RoomScreenPresenter : FurniturePresenter
    {
        readonly IRoomScreenView view;
        int slot;

        public RoomScreenPresenter(IRoomScreenView view, Game game, Navigator navigator) : base(game, navigator)
        {
            this.view = view;
        }

        public override void Initialize()
        {
            slot = 0;
            Refresh();
            Disposables.Add(game.Changed.Subscribe(_ => Refresh()));
            OnClick(view.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            Disposables.Add(view.SlotClicked.Subscribe(i =>
            {
                slot = i;
                Refresh();
            }));
            Disposables.Add(view.TileClicked.Subscribe(tile => TileAsync(tile.Id).Forget()));
        }

        async UniTaskVoid TileAsync(int id)
        {
            var save = game.Save;
            if (!save.ownedFurniture.Contains(id) && !await BuyAsync(id)) return;
            if (Furniture.IsEquipped(save, id)) Furniture.Unequip(save, id / Furniture.ItemsPerSlot);
            else Furniture.Equip(save, id);
            game.Commit();
        }

        void Refresh()
        {
            view.SetCoins(game.Save.coins);
            view.Room.Render(game.Save, game.Config);
            view.SetSlot(slot);
            var items = new TileData[Furniture.ItemsPerSlot];
            for (var i = 0; i < items.Length; i++) items[i] = FurnitureTile(slot * Furniture.ItemsPerSlot + i);
            view.SetItems(items);
        }
    }

    /// <summary>Month calendar: stamps, today free, past days of this and last month via ▶ (the gate), future days locked (G8).</summary>
    public sealed class DailyScreenPresenter : GamePresenter
    {
        readonly IDailyScreenView view;
        readonly Game game;
        readonly Navigator navigator;
        readonly IRewardGate gate;
        int monthOffset; // 0 = this month, -1 = last month

        public DailyScreenPresenter(IDailyScreenView view, Game game, Navigator navigator, IRewardGate gate)
        {
            this.view = view;
            this.game = game;
            this.navigator = navigator;
            this.gate = gate;
        }

        public override void Initialize()
        {
            Refresh();
            Disposables.Add(game.Changed.Subscribe(_ => Refresh()));
            OnClick(view.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            Disposables.Add(view.PrevClicked.Subscribe(_ => Show(-1)));
            Disposables.Add(view.NextClicked.Subscribe(_ => Show(0)));
            OnClick(view.DayClicked, date => PlayAsync(date).Forget());
        }

        void Show(int offset)
        {
            monthOffset = offset;
            Refresh();
        }

        void Refresh()
        {
            var today = Meta.ToInt(Game.Clock());
            var first = Meta.ToDate(today / 100 * 100 + 1).AddMonths(monthOffset);
            view.SetMonth(first.Year, first.Month, monthOffset == 0, monthOffset == -1);
            var days = new DayCell[42];
            var lead = (int)first.DayOfWeek; // Sunday-first columns
            for (var i = 0; i < days.Length; i++)
            {
                var day = i - lead + 1;
                if (day < 1 || day > DateTime.DaysInMonth(first.Year, first.Month)) continue;
                var date = Meta.ToInt(first.AddDays(day - 1));
                days[i] = new DayCell
                {
                    Date = date, Day = day, Today = date == today,
                    Stamped = game.Save.dailyStamps.Contains(date), Access = Daily.CanPlay(date, today),
                };
            }
            view.SetDays(days);
        }

        // Stamped days are done (no second reward); future days do nothing; past days pay the gate first.
        async UniTaskVoid PlayAsync(int date)
        {
            if (game.Save.dailyStamps.Contains(date)) return;
            var access = Daily.CanPlay(date, Meta.ToInt(Game.Clock()));
            if (access == DailyAccess.Locked) return;
            if (access == DailyAccess.NeedsGate && !await gate.ShowAsync(RewardPlacement.PastDaily, Ct)) return;
            game.Play = new PlayRequest(GameMode.Daily, date);
            await navigator.PushAsync<IPuzzleScreenView>(Ct);
        }
    }

    /// <summary>Numbered level tiles of a mode: cleared (stamp), the next one playable (▶, outline), the rest locked. Levels unlock one by one.</summary>
    public abstract class LevelListPresenter : GamePresenter
    {
        static readonly Color ClearedTint = new Color(.82f, .94f, .82f), NextTint = new Color(1f, .91f, .7f), LockedTint = new Color(.86f, .87f, .91f);

        readonly ILevelListView listView;
        protected readonly Game game;
        protected readonly Navigator navigator;
        readonly ReactiveList<TileData> tiles = new ReactiveList<TileData>();

        protected LevelListPresenter(ILevelListView view, Game game, Navigator navigator)
        {
            listView = view;
            this.game = game;
            this.navigator = navigator;
        }

        protected abstract GameMode Mode { get; }
        protected abstract int Count { get; }
        /// <summary>The one playable level number (Count + 1 when all are done).</summary>
        protected abstract int Next { get; }
        protected abstract void RefreshHeader();

        public override void Initialize()
        {
            for (var n = 1; n <= Count; n++) tiles.Add(Build(n));
            Disposables.Add(tiles);
            Disposables.Add(listView.BindTiles(tiles));
            RefreshHeader();
            Disposables.Add(game.Changed.Subscribe(_ => Refresh()));
            OnClick(listView.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            OnClick(listView.TileClicked, tile =>
            {
                if (tile.Id != Next) return;
                game.Play = new PlayRequest(Mode, tile.Id);
                navigator.PushAsync<IPuzzleScreenView>(Ct).Forget();
            });
        }

        TileData Build(int n)
        {
            var icons = game.Config.icons;
            var next = Next;
            return new TileData
            {
                Id = n,
                Icon = n < next ? icons.stamp : n == next ? icons.playTriangle : icons.padlock,
                LabelKey = n <= next ? "tile_number" : null,
                LabelArgs = new object[] { n },
                Tint = n < next ? ClearedTint : n == next ? NextTint : LockedTint,
                Selected = n == next,
            };
        }

        void Refresh()
        {
            for (var i = 0; i < tiles.Count; i++) tiles[i] = Build(i + 1);
            RefreshHeader();
        }
    }

    /// <summary>Weekly event: banner, theme, days left, n/20 and the limited cat, then 20 sequential levels.</summary>
    public sealed class EventScreenPresenter : LevelListPresenter
    {
        readonly IEventScreenView view;

        public EventScreenPresenter(IEventScreenView view, Game game, Navigator navigator) : base(view, game, navigator)
        {
            this.view = view;
        }

        protected override GameMode Mode => GameMode.Event;
        protected override int Count => WeeklyEvent.LevelCount;

        // Levels clear in order, so the next one is the lowest not yet cleared.
        protected override int Next
        {
            get
            {
                var n = 1;
                while (n <= Count && game.Save.eventCleared.Contains(n)) n++;
                return n;
            }
        }

        public override void Initialize()
        {
            var week = game.Save.eventWeek;
            WeeklyEvent.Sync(game.Save, Meta.ToInt(Game.Clock()));
            if (game.Save.eventWeek != week) game.Commit();
            base.Initialize();
        }

        protected override void RefreshHeader()
        {
            var index = WeeklyEvent.Index(Meta.ToInt(Game.Clock()));
            var daysLeft = 7 - ((int)Game.Clock().DayOfWeek + 6) % 7; // weeks run Monday..Sunday
            view.SetHeader(game.Config.eventBanners[index], index, daysLeft, game.Save.eventCleared.Count, Count);
            var cat = WeeklyEvent.FirstLimitedCat + index;
            view.SetReward(game.Config.catSprites[cat], $"cat_{cat:00}");
        }
    }

    /// <summary>200 two-cat levels, unlocked in order.</summary>
    public sealed class TwoCatScreenPresenter : LevelListPresenter
    {
        readonly ITwoCatScreenView view;

        public TwoCatScreenPresenter(ITwoCatScreenView view, Game game, Navigator navigator) : base(view, game, navigator)
        {
            this.view = view;
        }

        protected override GameMode Mode => GameMode.TwoCat;
        protected override int Count => game.TwoCatPack.levels.Count;
        protected override int Next => game.Save.twoCatNextLevel;

        protected override void RefreshHeader() => view.SetProgress(Math.Min(game.Save.twoCatNextLevel - 1, Count), Count);
    }
}
