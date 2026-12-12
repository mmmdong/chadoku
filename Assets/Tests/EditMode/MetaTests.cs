using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Nyangjari.Core;

namespace Nyangjari.Tests
{
    public class MetaTests
    {
        static readonly GameConfig C = new GameConfig();
        static int D(int y, int m, int d) => y * 10000 + m * 100 + d;

        // ---- Rewards / Wallet ----

        [Test]
        public void Rewards_ClearCoins_FormulaAndHardDouble()
        {
            var expect = new[] { 10, 12, 15, 18, 22, 26, 30 };
            for (var n = 5; n <= 11; n++)
            {
                Assert.AreEqual(expect[n - 5], Rewards.ClearCoins(C, n, false), "size " + n);
                Assert.AreEqual(expect[n - 5] * 2, Rewards.ClearCoins(C, n, true), "hard " + n);
            }
            Assert.AreEqual(30, Rewards.ClearCoins(C, 10, false, twoCat: true));
            Assert.AreEqual(60, Rewards.Doubled(30));
            Assert.AreEqual(100, C.catHintCost);
            Assert.AreEqual(60, C.thinkHintCost);
            Assert.AreEqual(150, C.reviveCost);
            Assert.AreEqual(24, C.furniturePrices.Length);
            CollectionAssert.AreEqual(new[] { 80, 200, 400 }, C.furniturePrices.Skip(0).Take(3));
            CollectionAssert.AreEqual(new[] { 100, 250, 500 }, C.furniturePrices.Skip(9).Take(3));
            CollectionAssert.AreEqual(new[] { 50, 120, 250 }, C.furniturePrices.Skip(15).Take(3));
        }

        [Test]
        public void Wallet_AddAndSpend()
        {
            var s = new SaveData();
            Wallet.Add(s, 50);
            Assert.AreEqual(50, s.coins);
            Assert.IsTrue(Wallet.TrySpend(s, 50), "exact balance can be spent");
            Assert.AreEqual(0, s.coins);
        }

        [Test]
        public void Wallet_InsufficientOrNegative_NoChange()
        {
            var s = new SaveData { coins = 40 };
            Assert.IsFalse(Wallet.TrySpend(s, 41));
            Assert.IsFalse(Wallet.TrySpend(s, -5));
            Wallet.Add(s, -10);
            Assert.AreEqual(40, s.coins);
        }

        [Test]
        public void Furniture_BuyAndEquip_RequiresOwnership()
        {
            var s = new SaveData { coins = 100 };
            Assert.IsFalse(Furniture.Equip(s, 9), "not owned");
            Assert.IsFalse(Furniture.TryBuy(s, 10), "250 > 100 coins");
            Assert.AreEqual(100, s.coins);
            Assert.IsTrue(Furniture.TryBuy(s, 9));
            Assert.AreEqual(0, s.coins);
            CollectionAssert.AreEqual(new[] { 9 }, s.ownedFurniture);
            Assert.IsFalse(Furniture.TryBuy(s, 9), "already owned");
            Assert.IsTrue(Furniture.Equip(s, 9));
            Assert.AreEqual(0, s.equippedFurniture[3]);
            Assert.IsTrue(Furniture.IsEquipped(s, 9));
        }

        [Test]
        public void Furniture_Equip_ReplacesSlotItem()
        {
            var s = new SaveData { ownedFurniture = { 3, 5 } };
            Furniture.Equip(s, 3);
            Furniture.Equip(s, 5);
            Assert.AreEqual(2, s.equippedFurniture[1]);
            Assert.IsFalse(Furniture.IsEquipped(s, 3));
        }

        [Test]
        public void Furniture_Unequip_OnlyObjectSlots()
        {
            var s = new SaveData { ownedFurniture = { 0, 9 } };
            Furniture.Equip(s, 0);
            Furniture.Equip(s, 9);
            Assert.IsFalse(Furniture.Unequip(s, 0), "wallpaper stays");
            Assert.AreEqual(0, s.equippedFurniture[0]);
            Assert.IsTrue(Furniture.Unequip(s, 3));
            Assert.AreEqual(-1, s.equippedFurniture[3]);
            Assert.IsFalse(Furniture.Unequip(s, 3), "already empty");
        }

        // ---- Box ----

        [Test]
        public void Box_Distribution_Within2Pct_10kRolls()
        {
            var rng = new Random(12345);
            var none = new List<int>();
            var rare = 0;
            for (var i = 0; i < 10000; i++)
            {
                var r = CatBox.Roll(rng, none);
                if (Meta.RarityOf(r.cat) == CatRarity.Rare) rare++;
            }
            Assert.That(rare / 10000.0, Is.InRange(0.13, 0.17));
        }

        [Test]
        public void Box_PrefersUnowned()
        {
            var owned = Enumerable.Range(0, 20).Where(i => i != 7).ToList();
            var rng = new Random(1);
            for (var i = 0; i < 200; i++)
            {
                var r = CatBox.Roll(rng, owned);
                if (Meta.RarityOf(r.cat) == CatRarity.Common) Assert.AreEqual(7, r.cat);
                else Assert.IsFalse(owned.Contains(r.cat));
            }
        }

        [Test]
        public void Box_TierExhausted_FallsBack()
        {
            var rng = new Random(2);
            var commonsOwned = Enumerable.Range(0, 20).ToList();
            for (var i = 0; i < 100; i++) Assert.AreEqual(CatRarity.Rare, Meta.RarityOf(CatBox.Roll(rng, commonsOwned).cat));
            var raresOwned = Enumerable.Range(20, 7).ToList();
            for (var i = 0; i < 100; i++) Assert.AreEqual(CatRarity.Common, Meta.RarityOf(CatBox.Roll(rng, raresOwned).cat));
        }

        [Test]
        public void Box_AllOwned_Refunds()
        {
            var r = CatBox.Roll(new Random(3), Enumerable.Range(0, 27).ToList());
            Assert.AreEqual(-1, r.cat);
            Assert.AreEqual(100, r.refund);

            var s = new SaveData { boxesPending = 1 };
            for (var i = 0; i < 27; i++) Meta.AddCat(s, i);
            CatBox.Open(s, new Random(3));
            Assert.AreEqual(100, s.coins);
            Assert.AreEqual(0, s.boxesPending);
            Assert.IsNull(CatBox.Open(s, new Random(3)), "no pending box");
        }

        [Test]
        public void Box_NeverLimited()
        {
            var rng = new Random(4);
            for (var i = 0; i < 2000; i++)
            {
                var r = CatBox.Roll(rng, new List<int>());
                Assert.AreNotEqual(CatRarity.Limited, Meta.RarityOf(r.cat));
            }
        }

        [Test]
        public void Box_Earn_EveryTenthLevel()
        {
            var s = new SaveData();
            for (var l = 1; l <= 30; l++) CatBox.Earn(s, l);
            Assert.AreEqual(3, s.boxesPending);
        }

        // ---- Streak ----

        [Test]
        public void Streak_SameDay()
        {
            var s = new SaveData();
            Streak.OnLogin(s, D(2026, 3, 2));
            Assert.IsFalse(Streak.OnLogin(s, D(2026, 3, 2)));
            Assert.AreEqual(1, s.streakDays);
        }

        [Test]
        public void Streak_NextDay()
        {
            var s = new SaveData();
            Streak.OnLogin(s, D(2026, 3, 2));
            Streak.OnLogin(s, D(2026, 3, 3));
            Assert.AreEqual(2, s.streakDays);
            Assert.AreEqual(D(2026, 3, 3), s.lastLoginDate);
        }

        [Test]
        public void Streak_Gap()
        {
            var s = new SaveData { streakDays = 5, lastLoginDate = D(2026, 3, 2) };
            Streak.OnLogin(s, D(2026, 3, 4));
            Assert.AreEqual(1, s.streakDays);
        }

        [Test]
        public void Streak_Day7Bonus()
        {
            var s = new SaveData();
            for (var d = 1; d <= 6; d++) Assert.IsFalse(Streak.OnLogin(s, D(2026, 3, d)), "day " + d);
            Assert.AreEqual(0, s.coins);
            Assert.IsTrue(Streak.OnLogin(s, D(2026, 3, 7)));
            Assert.AreEqual(100, s.coins);
            for (var d = 8; d <= 13; d++) Assert.IsFalse(Streak.OnLogin(s, D(2026, 3, d)));
            Assert.IsTrue(Streak.OnLogin(s, D(2026, 3, 14)), "day 14");
            Assert.AreEqual(200, s.coins);
        }

        [Test]
        public void Streak_YearBoundary()
        {
            var s = new SaveData { streakDays = 3, lastLoginDate = D(2025, 12, 31) };
            Streak.OnLogin(s, D(2026, 1, 1));
            Assert.AreEqual(4, s.streakDays);
            var leap = new SaveData { streakDays = 3, lastLoginDate = D(2028, 2, 28) };
            Streak.OnLogin(leap, D(2028, 2, 29));
            Assert.AreEqual(4, leap.streakDays);
        }

        [Test]
        public void Streak_ClockRollback()
        {
            var s = new SaveData { streakDays = 6, lastLoginDate = D(2026, 3, 10) };
            Assert.IsFalse(Streak.OnLogin(s, D(2026, 3, 8)));
            Assert.AreEqual(6, s.streakDays);
            Assert.AreEqual(D(2026, 3, 10), s.lastLoginDate);
            Assert.AreEqual(0, s.coins);
        }

        // ---- Daily ----

        [Test]
        public void Daily_IndexDeterministic()
        {
            Assert.AreEqual(0, Daily.Index(D(2026, 1, 1)));
            Assert.AreEqual(1, Daily.Index(D(2026, 1, 2)));
            Assert.AreEqual(364, Daily.Index(D(2026, 12, 31)));
            Assert.AreEqual(0, Daily.Index(D(2027, 1, 1)), "wraps after the 365 pool");
            Assert.AreEqual(Daily.Index(D(2026, 5, 17)), Daily.Index(D(2026, 5, 17)));
        }

        [Test]
        public void Daily_PreEpochDate_NoNegativeIndex()
        {
            Assert.AreEqual(364, Daily.Index(D(2025, 12, 31)));
            Assert.AreEqual(0, Daily.Index(D(2025, 1, 1)));
            foreach (var d in new[] { D(2020, 6, 15), D(2000, 1, 1), D(2025, 12, 31) })
                Assert.That(Daily.Index(d), Is.InRange(0, 364));
        }

        [Test]
        public void Daily_CanPlay_PastNeedsGate_FutureLocked()
        {
            var today = D(2026, 3, 15);
            Assert.AreEqual(DailyAccess.Free, Daily.CanPlay(today, today));
            Assert.AreEqual(DailyAccess.NeedsGate, Daily.CanPlay(D(2026, 3, 1), today));
            Assert.AreEqual(DailyAccess.NeedsGate, Daily.CanPlay(D(2026, 2, 1), today), "previous month");
            Assert.AreEqual(DailyAccess.Locked, Daily.CanPlay(D(2026, 1, 31), today), "two months back");
            Assert.AreEqual(DailyAccess.Locked, Daily.CanPlay(D(2026, 3, 16), today), "future");
            Assert.AreEqual(DailyAccess.NeedsGate, Daily.CanPlay(D(2025, 12, 31), D(2026, 1, 5)), "previous month across the year");
            Assert.AreEqual(DailyAccess.Locked, Daily.CanPlay(D(2025, 11, 30), D(2026, 1, 5)));
        }

        [Test]
        public void Daily_Complete_StampsAndPaysOnce()
        {
            var s = new SaveData();
            Assert.AreEqual(30, Daily.Complete(s, D(2026, 3, 2)));
            Assert.AreEqual(0, Daily.Complete(s, D(2026, 3, 2)));
            CollectionAssert.AreEqual(new[] { D(2026, 3, 2) }, s.dailyStamps);
            Assert.AreEqual(30, s.coins);
        }

        // ---- Weekly event ----

        [Test]
        public void Event_RotatesWeekly_AcrossYearBoundary()
        {
            Assert.AreEqual(0, WeeklyEvent.Index(D(2025, 12, 29)), "Monday epoch");
            Assert.AreEqual(0, WeeklyEvent.Index(D(2026, 1, 4)), "Sunday of week 0");
            Assert.AreEqual(1, WeeklyEvent.Index(D(2026, 1, 5)));
            Assert.AreEqual(2, WeeklyEvent.Index(D(2026, 1, 12)));
            Assert.AreEqual(0, WeeklyEvent.Index(D(2026, 1, 19)));
            Assert.AreEqual(2, WeeklyEvent.Index(D(2025, 12, 28)), "week before the epoch: floor-mod, not negative");
            Assert.AreEqual(WeeklyEvent.Index(D(2026, 12, 28)), WeeklyEvent.Index(D(2027, 1, 3)), "one ISO week across the year end");
            Assert.AreNotEqual(WeeklyEvent.WeekId(D(2026, 12, 27)), WeeklyEvent.WeekId(D(2026, 12, 28)), "Monday starts a new week");
        }

        [Test]
        public void Event_Complete_GrantsLimitedOrCoins()
        {
            var today = D(2026, 1, 12); // event index 2 -> cat 29
            var s = new SaveData();
            for (var l = 1; l <= 20; l++) WeeklyEvent.ClearLevel(s, today, l);
            Assert.IsTrue(s.eventCompleted);
            Assert.IsTrue(s.ownedCats.Contains(29));
            Assert.AreEqual(20 * 15, s.coins, "15 per level, no completion coins for a new cat");
            Assert.AreEqual(0, WeeklyEvent.ClearLevel(s, today, 20), "no double pay after completion");

            var dup = new SaveData();
            Meta.AddCat(dup, 29);
            for (var l = 1; l <= 20; l++) WeeklyEvent.ClearLevel(dup, today, l);
            Assert.AreEqual(20 * 15 + 300, dup.coins);
            Assert.AreEqual(1, dup.ownedCats.Count);
        }

        [Test]
        public void Event_NewWeek_ResetsProgress()
        {
            var s = new SaveData();
            WeeklyEvent.ClearLevel(s, D(2026, 1, 12), 1);
            Assert.AreEqual(0, WeeklyEvent.ClearLevel(s, D(2026, 1, 12), 1), "repeat level pays nothing");
            WeeklyEvent.Sync(s, D(2026, 1, 19));
            Assert.AreEqual(0, s.eventCleared.Count);
            Assert.AreEqual(0, s.eventIndex);
            Assert.IsFalse(s.eventCompleted);
        }

        // ---- Unlocks / hints / reminders ----

        [Test]
        public void Unlocks_Thresholds()
        {
            Assert.IsFalse(Unlocks.Daily(new SaveData { nextLevel = 14 }));
            Assert.IsTrue(Unlocks.Daily(new SaveData { nextLevel = 15 }));
            Assert.IsFalse(Unlocks.Event(new SaveData { nextLevel = 29 }));
            Assert.IsTrue(Unlocks.Event(new SaveData { nextLevel = 30 }));
            Assert.IsFalse(Unlocks.TwoCat(new SaveData { nextLevel = 299 }));
            Assert.IsTrue(Unlocks.TwoCat(new SaveData { nextLevel = 300 }));
        }

        [Test]
        public void FreeHints_ResetsDaily()
        {
            var s = new SaveData();
            var d1 = D(2026, 3, 2);
            for (var i = 0; i < 3; i++) Assert.IsTrue(FreeHints.TryConsume(s, d1));
            Assert.IsFalse(FreeHints.TryConsume(s, d1), "free used up, no stock");
            Assert.AreEqual(0, FreeHints.Remaining(s, d1));
            Assert.AreEqual(3, FreeHints.Remaining(s, D(2026, 3, 3)), "new day");
            Assert.AreEqual(D(2026, 3, 3), s.freeHintsDate);
        }

        [Test]
        public void FreeHints_FreeThenStock_AndBuyPack()
        {
            var s = new SaveData { coins = 100 };
            var d = D(2026, 3, 2);
            Assert.IsTrue(HintStock.BuyPack(s, HintKind.X));
            Assert.AreEqual(10, s.coins);
            Assert.AreEqual(3, s.xHintStock);
            Assert.IsFalse(HintStock.BuyPack(s, HintKind.X), "not enough coins");
            for (var i = 0; i < 3; i++) FreeHints.TryConsume(s, d);
            Assert.AreEqual(3, s.xHintStock, "free hints go first");
            Assert.IsTrue(FreeHints.TryConsume(s, d));
            Assert.AreEqual(2, s.xHintStock);
        }

        [Test]
        public void HintStock_StartingGift_UseThenBuyPacks()
        {
            var s = new SaveData { coins = 400 };
            Assert.AreEqual(2, s.catHintStock, "starting cat hints");
            Assert.AreEqual(3, s.thinkHintStock, "starting think hints");
            Assert.IsTrue(HintStock.TryUse(s, HintKind.Cat));
            Assert.IsTrue(HintStock.TryUse(s, HintKind.Cat));
            Assert.IsFalse(HintStock.TryUse(s, HintKind.Cat), "none left: the paid popup takes over");
            Assert.AreEqual(0, s.catHintStock);
            Assert.AreEqual(3, s.thinkHintStock, "kinds are separate");

            Assert.AreEqual((3, 250), HintStock.Pack(C, HintKind.Cat));
            Assert.AreEqual((3, 150), HintStock.Pack(C, HintKind.Think));
            Assert.IsTrue(HintStock.BuyPack(s, HintKind.Cat));
            Assert.IsTrue(HintStock.BuyPack(s, HintKind.Think));
            Assert.AreEqual(0, s.coins);
            Assert.AreEqual(3, s.catHintStock);
            Assert.AreEqual(6, s.thinkHintStock);
            Assert.IsFalse(HintStock.BuyPack(s, HintKind.Think), "too poor");
            Assert.AreEqual(6, s.thinkHintStock);
        }

        [TestCase(0, 0, ClearGrade.Perfect)]
        [TestCase(0, 1, ClearGrade.Clean)]
        [TestCase(0, 5, ClearGrade.Clean)]
        [TestCase(1, 0, ClearGrade.Good)]
        [TestCase(1, 3, ClearGrade.Good)]
        [TestCase(2, 0, ClearGrade.Done)]
        [TestCase(5, 2, ClearGrade.Done)]
        public void Grade_MistakesThenHints(int mistakes, int hints, ClearGrade expected) =>
            Assert.AreEqual(expected, Grade.Of(mistakes, hints));

        [Test]
        public void WinStreak_CountsAndKeepsBest()
        {
            var s = new SaveData();
            for (var i = 0; i < 3; i++) WinStreak.Win(s);
            Assert.AreEqual(3, s.winStreak);
            s.winStreak = 0; // the fail popup
            WinStreak.Win(s);
            Assert.AreEqual(1, s.winStreak);
            Assert.AreEqual(3, s.bestWinStreak);
        }

        static SaveData Unlocked(int lastLogin = 0) => new SaveData { nextLevel = 15, lastLoginDate = lastLogin };

        [Test]
        public void Reminders_DailyAt19_StreakAt20()
        {
            var plan = Reminders.Plan(Unlocked(), new DateTime(2026, 3, 2, 9, 0, 0));
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(new DateTime(2026, 3, 2, 19, 0, 0), plan.Single(r => r.type == ReminderType.Daily).time);
            Assert.AreEqual(new DateTime(2026, 3, 2, 20, 0, 0), plan.Single(r => r.type == ReminderType.Streak).time);
        }

        [Test]
        public void Reminders_PlayedToday_StreakIsTomorrow()
        {
            var plan = Reminders.Plan(Unlocked(D(2026, 3, 2)), new DateTime(2026, 3, 2, 9, 0, 0));
            Assert.AreEqual(new DateTime(2026, 3, 3, 20, 0, 0), plan.Single(r => r.type == ReminderType.Streak).time);
            Assert.AreEqual(new DateTime(2026, 3, 2, 19, 0, 0), plan.Single(r => r.type == ReminderType.Daily).time);
        }

        [Test]
        public void Reminders_PastTodaysTime_RollsToTomorrow()
        {
            var plan = Reminders.Plan(Unlocked(), new DateTime(2026, 3, 2, 19, 30, 0));
            Assert.AreEqual(new DateTime(2026, 3, 3, 19, 0, 0), plan.Single(r => r.type == ReminderType.Daily).time);
            Assert.AreEqual(new DateTime(2026, 3, 2, 20, 0, 0), plan.Single(r => r.type == ReminderType.Streak).time);
            plan = Reminders.Plan(Unlocked(), new DateTime(2026, 3, 2, 21, 0, 0));
            Assert.AreEqual(new DateTime(2026, 3, 3, 20, 0, 0), plan.Single(r => r.type == ReminderType.Streak).time);
        }

        [Test]
        public void Reminders_SettingOff_None()
        {
            var s = Unlocked();
            s.notifications = false;
            Assert.AreEqual(0, Reminders.Plan(s, new DateTime(2026, 3, 2, 9, 0, 0)).Count);
        }

        [Test]
        public void Reminders_DailyLocked_StreakOnly()
        {
            var plan = Reminders.Plan(new SaveData { nextLevel = 3 }, new DateTime(2026, 3, 2, 9, 0, 0));
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(ReminderType.Streak, plan[0].type);
        }

        [Test]
        public void RoomCats_NewestThree()
        {
            var s = new SaveData();
            foreach (var c in new[] { 4, 9, 22, 1 }) Meta.AddCat(s, c);
            Meta.AddCat(s, 9);
            CollectionAssert.AreEqual(new[] { 1, 22, 9 }, Meta.RoomCats(s));
        }
    
        [Test]
        public void Resumes_OnePerLevel_OldestDroppedPastMax()
        {
            var s = new SaveData();
            for (var i = 0; i <= Resumes.Max; i++) Resumes.Put(s, new Resume { level = "m" + i, marks = "0" });
            Assert.AreEqual(Resumes.Max, s.resumes.Count);
            Assert.IsNull(Resumes.Find(s, "m0"), "the oldest went");
            Resumes.Put(s, new Resume { level = "m2", marks = "1" });
            Assert.AreEqual(Resumes.Max, s.resumes.Count, "replaced, not added");
            Assert.AreEqual("1", Resumes.Find(s, "m2").marks);
            Resumes.Drop(s, "m2");
            Assert.IsNull(Resumes.Find(s, "m2"));
            Assert.IsNull(Resumes.Find(s, null));
        }
    }
}
