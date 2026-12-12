using System;
using System.Collections.Generic;

namespace Nyangjari.Core
{
    public enum CatRarity { Common, Rare, Limited }

    /// <summary>Shared constants and date helpers. Dates are int yyyymmdd everywhere.</summary>
    public static class Meta
    {
        public const int CatCount = 30, CommonEnd = 20, RareEnd = 27;
        public static readonly DateTime Epoch = new DateTime(2026, 1, 1);

        public static readonly GameConfig Defaults = new GameConfig();

        /// <summary>0-19 common, 20-26 rare, 27-29 limited. GameConfigAsset.RarityOf delegates here.</summary>
        public static CatRarity RarityOf(int cat) => cat < CommonEnd ? CatRarity.Common : cat < RareEnd ? CatRarity.Rare : CatRarity.Limited;

        public static int ToInt(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
        public static DateTime ToDate(int d) => new DateTime(d / 10000, d / 100 % 100, d % 100);
        public static int DaysBetween(int from, int to) => (int)(ToDate(to) - ToDate(from)).TotalDays;

        internal static int FloorDiv(int a, int b) => (int)Math.Floor((double)a / b);
        internal static int FloorMod(int a, int b) => ((a % b) + b) % b;
        internal static int DaysSince(DateTime epoch, int date) => (int)(ToDate(date) - epoch).TotalDays;

        public static void AddCat(SaveData s, int cat)
        {
            if (s.ownedCats.Contains(cat)) return;
            s.ownedCats.Add(cat);
            s.catOrder.Add(cat);
        }

        /// <summary>The up-to-3 most recently obtained cats, newest first (G13).</summary>
        public static List<int> RoomCats(SaveData s)
        {
            var r = new List<int>();
            for (var i = s.catOrder.Count - 1; i >= 0 && r.Count < 3; i--) r.Add(s.catOrder[i]);
            return r;
        }
    }

    public static class Rewards
    {
        /// <summary>Clear coins (G5): by size 5..11, hard x2; two-cat is a flat amount.</summary>
        public static int ClearCoins(GameConfig c, int size, bool hard, bool twoCat = false)
        {
            if (twoCat) return c.twoCatCoins;
            var coins = c.clearCoinsBySize[Math.Max(5, Math.Min(11, size)) - 5];
            return hard ? coins * c.hardMultiplier : coins;
        }

        /// <summary>The "2배 받기" value.</summary>
        public static int Doubled(int coins) => coins * 2;
    }

    public static class Wallet
    {
        public static void Add(SaveData s, int amount)
        {
            if (amount > 0) s.coins += amount;
        }

        public static bool TrySpend(SaveData s, int cost)
        {
            if (cost < 0 || s.coins < cost) return false;
            s.coins -= cost;
            return true;
        }
    }

    /// <summary>Box result: cat >= 0 is the new cat; cat == -1 means everything was owned and refund coins are due.</summary>
    public struct BoxRoll
    {
        public int cat, refund;
    }

    public static class CatBox
    {
        public static BoxRoll Roll(Random rng, ICollection<int> owned, GameConfig c = null)
        {
            c = c ?? Meta.Defaults;
            var rare = rng.Next(100) < c.boxRarePct;
            var pick = Unowned(rare ? CatRarity.Rare : CatRarity.Common, owned);
            if (pick.Count == 0) pick = Unowned(rare ? CatRarity.Common : CatRarity.Rare, owned);
            return pick.Count == 0 ? new BoxRoll { cat = -1, refund = c.boxRefundCoins } : new BoxRoll { cat = pick[rng.Next(pick.Count)] };
        }

        static List<int> Unowned(CatRarity tier, ICollection<int> owned)
        {
            var r = new List<int>();
            for (var i = 0; i < Meta.CatCount; i++)
                if (Meta.RarityOf(i) == tier && !owned.Contains(i)) r.Add(i);
            return r;
        }

        /// <summary>Main level cleared: every boxEveryLevels-th level earns a box.</summary>
        public static void Earn(SaveData s, int clearedLevel, GameConfig c = null)
        {
            if (clearedLevel % (c ?? Meta.Defaults).boxEveryLevels == 0) s.boxesPending++;
        }

        /// <summary>Consumes one pending box and applies the roll; null when there is none.</summary>
        public static BoxRoll? Open(SaveData s, Random rng, GameConfig c = null)
        {
            if (s.boxesPending <= 0) return null;
            s.boxesPending--;
            var r = Roll(rng, s.ownedCats, c);
            if (r.cat >= 0) Meta.AddCat(s, r.cat);
            else Wallet.Add(s, r.refund);
            return r;
        }
    }

    public static class Streak
    {
        /// <summary>Call once per launch/resume. Returns true when the 7th-day style bonus was granted (G11).</summary>
        public static bool OnLogin(SaveData s, int today, GameConfig c = null)
        {
            c = c ?? Meta.Defaults;
            if (today <= s.lastLoginDate) return false; // clock rollback / same day
            s.streakDays = s.lastLoginDate != 0 && Meta.DaysBetween(s.lastLoginDate, today) == 1 ? s.streakDays + 1 : 1;
            s.lastLoginDate = today;
            if (s.streakDays % c.streakBonusEvery != 0) return false;
            Wallet.Add(s, c.streakBonusCoins);
            return true;
        }
    }

    public enum DailyAccess { Locked, Free, NeedsGate }

    public static class Daily
    {
        public const int PoolSize = 365;

        public static int Index(int date) => Meta.FloorMod(Meta.DaysSince(Meta.Epoch, date), PoolSize);

        /// <summary>Today is free; past dates of this and last month need the reward gate (G8); anything else is locked.</summary>
        public static DailyAccess CanPlay(int date, int today)
        {
            if (date == today) return DailyAccess.Free;
            if (date > today) return DailyAccess.Locked;
            var months = (today / 10000 - date / 10000) * 12 + today / 100 % 100 - date / 100 % 100;
            return months <= 1 ? DailyAccess.NeedsGate : DailyAccess.Locked;
        }

        /// <summary>Stamps the date and pays the daily reward once; returns coins granted.</summary>
        public static int Complete(SaveData s, int date, GameConfig c = null)
        {
            if (s.dailyStamps.Contains(date)) return 0;
            s.dailyStamps.Add(date);
            var coins = (c ?? Meta.Defaults).dailyCoins;
            Wallet.Add(s, coins);
            return coins;
        }
    }

    public static class WeeklyEvent
    {
        public const int EventCount = 3, LevelCount = 20, FirstLimitedCat = 27;
        static readonly DateTime Epoch = new DateTime(2025, 12, 29); // a Monday: ISO-week aligned

        /// <summary>Weeks since Monday 2025-12-29 (floor, so earlier dates go negative).</summary>
        public static int WeekId(int date) => Meta.FloorDiv(Meta.DaysSince(Epoch, date), 7);

        public static int Index(int date) => Meta.FloorMod(WeekId(date), EventCount);

        /// <summary>Starts a fresh week's progress when the stored week is not this one.</summary>
        public static void Sync(SaveData s, int today)
        {
            var week = WeekId(today);
            if (s.eventWeek == week) return;
            s.eventWeek = week;
            s.eventIndex = Index(today);
            s.eventCleared.Clear();
            s.eventCompleted = false;
        }

        /// <summary>Records a cleared event level (1..20): pays eventLevelCoins once, completes on the 20th. Returns coins granted.</summary>
        public static int ClearLevel(SaveData s, int today, int level, GameConfig c = null)
        {
            c = c ?? Meta.Defaults;
            Sync(s, today);
            if (s.eventCompleted || s.eventCleared.Contains(level)) return 0;
            s.eventCleared.Add(level);
            Wallet.Add(s, c.eventLevelCoins);
            if (s.eventCleared.Count >= LevelCount) Complete(s, c);
            return c.eventLevelCoins;
        }

        /// <summary>Grants the limited cat (27 + event index), or eventCompleteCoins if already owned. Returns the cat, or -1 when coins were paid.</summary>
        public static int Complete(SaveData s, GameConfig c = null)
        {
            s.eventCompleted = true;
            var cat = FirstLimitedCat + s.eventIndex;
            if (s.ownedCats.Contains(cat))
            {
                Wallet.Add(s, (c ?? Meta.Defaults).eventCompleteCoins);
                return -1;
            }
            Meta.AddCat(s, cat);
            return cat;
        }
    }

    public static class Unlocks
    {
        public static bool Daily(SaveData s, GameConfig c = null) => s.nextLevel >= (c ?? Meta.Defaults).unlockDailyLevel;
        public static bool Event(SaveData s, GameConfig c = null) => s.nextLevel >= (c ?? Meta.Defaults).unlockEventLevel;
        public static bool TwoCat(SaveData s, GameConfig c = null) => s.nextLevel >= (c ?? Meta.Defaults).unlockTwoCatLevel;
    }

    public static class FreeHints
    {
        static void Roll(SaveData s, int today)
        {
            if (s.freeHintsDate == today) return;
            s.freeHintsDate = today;
            s.freeHintsUsed = 0;
        }

        /// <summary>Free X hints left today (stock not included).</summary>
        public static int Remaining(SaveData s, int today, GameConfig c = null)
        {
            Roll(s, today);
            return Math.Max(0, (c ?? Meta.Defaults).freeHintsPerDay - s.freeHintsUsed);
        }

        /// <summary>Uses a free daily hint, else one stocked hint. False = the caller must go through the gate.</summary>
        public static bool TryConsume(SaveData s, int today, GameConfig c = null)
        {
            if (Remaining(s, today, c) > 0) { s.freeHintsUsed++; return true; }
            return HintStock.TryUse(s, HintKind.X);
        }
    }

    public enum HintKind { X, Cat, Think }

    /// <summary>Stocked hints per kind (the X hint also has its daily free ones, see <see cref="FreeHints"/>) and the shop packs.</summary>
    public static class HintStock
    {
        public static ref int Of(SaveData s, HintKind kind)
        {
            switch (kind)
            {
                case HintKind.X: return ref s.xHintStock;
                case HintKind.Cat: return ref s.catHintStock;
                default: return ref s.thinkHintStock;
            }
        }

        /// <summary>Uses one stocked hint; false when none is left.</summary>
        public static bool TryUse(SaveData s, HintKind kind)
        {
            ref var stock = ref Of(s, kind);
            if (stock <= 0) return false;
            stock--;
            return true;
        }

        public static (int size, int cost) Pack(GameConfig c, HintKind kind) => kind switch
        {
            HintKind.X => (c.xHintPackSize, c.xHintPackCost),
            HintKind.Cat => (c.catHintPackSize, c.catHintPackCost),
            _ => (c.thinkHintPackSize, c.thinkHintPackCost),
        };

        /// <summary>Shop: spends the pack's coins and adds its hints; false when too poor.</summary>
        public static bool BuyPack(SaveData s, HintKind kind, GameConfig c = null)
        {
            var (size, cost) = Pack(c ?? Meta.Defaults, kind);
            if (!Wallet.TrySpend(s, cost)) return false;
            Of(s, kind) += size;
            return true;
        }
    }

    /// <summary>
    /// First-run lesson board, 4×4 with one answer (cats 2, 4, 11, 13):
    /// <code>
    /// A A B C    B = the lone cell 2: its cat is forced (region rule)
    /// A A C C    then row 0 and column 2 are X (line rule), its neighbours 5 and 7 too (touch rule),
    /// D D D C    which leaves row 1 one cell (4), row 2 one (11), row 3 one (13).
    /// D D C C
    /// </code>
    /// </summary>
    public static class Tutorial
    {
        public const string Id = "tutorial";
        public const int FirstCat = 2;
        public static readonly int[] LineCells = { 0, 1, 3, 6, 10, 14 };
        /// <summary>The drag path: 5 and 7 touch the first cat; 6 between them is already X.</summary>
        public static readonly int[] TouchCells = { 5, 6, 7 };

        public static Level Level() => new Level { id = Id, size = 4, regions = "AABCAACCDDDCDDCC", solution = new[] { 2, 4, 11, 13 } };
    }

    /// <summary>Levels left mid-way (by level id), newest last; the oldest is dropped past <see cref="Max"/>.</summary>
    public static class Resumes
    {
        public const int Max = 4;

        public static Resume Find(SaveData s, string level) => string.IsNullOrEmpty(level) ? null : s.resumes.Find(r => r.level == level);

        public static void Put(SaveData s, Resume r)
        {
            Drop(s, r.level);
            s.resumes.Add(r);
            if (s.resumes.Count > Max) s.resumes.RemoveAt(0);
        }

        public static void Drop(SaveData s, string level) => s.resumes.RemoveAll(r => r.level == level);
    }

    /// <summary>The Result popup's title for a cleared board.</summary>
    public enum ClearGrade { Perfect, Clean, Good, Done }

    public static class Grade
    {
        /// <summary>No mistake and no hint = Perfect, no mistake = Clean, one mistake = Good, more = Done.</summary>
        public static ClearGrade Of(int mistakes, int hints) =>
            mistakes == 0 ? hints == 0 ? ClearGrade.Perfect : ClearGrade.Clean : mistakes == 1 ? ClearGrade.Good : ClearGrade.Done;
    }

    /// <summary>Main levels cleared in a row. The fail popup sets winStreak back to 0.</summary>
    public static class WinStreak
    {
        public static void Win(SaveData s)
        {
            s.winStreak++;
            s.bestWinStreak = Math.Max(s.bestWinStreak, s.winStreak);
        }
    }

    /// <summary>Furniture id = slot * 3 + item. Wallpaper/floor (slots 0,1) always keep one equipped once chosen; object slots may be emptied.</summary>
    public static class Furniture
    {
        public const int Slots = 8, ItemsPerSlot = 3;

        public static bool IsEquipped(SaveData s, int id) => s.equippedFurniture[id / ItemsPerSlot] == id % ItemsPerSlot;

        /// <summary>Spends the price and adds the item. False when already owned, out of range or too poor.</summary>
        public static bool TryBuy(SaveData s, int id, GameConfig c = null)
        {
            if (id < 0 || id >= Slots * ItemsPerSlot || s.ownedFurniture.Contains(id)) return false;
            if (!Wallet.TrySpend(s, (c ?? Meta.Defaults).furniturePrices[id])) return false;
            s.ownedFurniture.Add(id);
            return true;
        }

        /// <summary>Only an owned item can be equipped; it replaces whatever sits in its slot.</summary>
        public static bool Equip(SaveData s, int id)
        {
            if (!s.ownedFurniture.Contains(id)) return false;
            s.equippedFurniture[id / ItemsPerSlot] = id % ItemsPerSlot;
            return true;
        }

        /// <summary>Empties an object slot (2..7). Wallpaper and floor cannot go below the base room.</summary>
        public static bool Unequip(SaveData s, int slot)
        {
            if (slot < 2 || slot >= Slots || s.equippedFurniture[slot] < 0) return false;
            s.equippedFurniture[slot] = -1;
            return true;
        }
    }

    public enum ReminderType { Daily, Streak }

    public struct Reminder
    {
        public DateTime time;
        public ReminderType type;
    }

    public static class Reminders
    {
        public const int DailyHour = 19, StreakHour = 20;

        /// <summary>Pure data: the next daily (19:00) and streak (20:00) reminders; empty when notifications are off.
        /// Daily is skipped until the daily puzzle is unlocked. If today's 20:00 has passed or the player already played today, the streak reminder is tomorrow's.</summary>
        public static List<Reminder> Plan(SaveData s, DateTime now, GameConfig c = null)
        {
            var r = new List<Reminder>();
            if (!s.notifications) return r;
            if (Unlocks.Daily(s, c)) r.Add(new Reminder { time = Next(now, DailyHour, false), type = ReminderType.Daily });
            r.Add(new Reminder { time = Next(now, StreakHour, s.lastLoginDate == Meta.ToInt(now)), type = ReminderType.Streak });
            return r;
        }

        static DateTime Next(DateTime now, int hour, bool skipToday)
        {
            var t = now.Date.AddHours(hour);
            return skipToday || t <= now ? t.AddDays(1) : t;
        }
    }
}
