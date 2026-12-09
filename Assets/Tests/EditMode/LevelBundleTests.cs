using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Nyangjari.App;
using Nyangjari.Core;
using UnityEditor;

namespace Nyangjari.Tests
{
    /// <summary>The shipped packs, loaded through GameConfigAsset the way the game loads them.</summary>
    public class LevelBundleTests
    {
        LevelPack main, daily, events, twoCat;

        [OneTimeSetUp]
        public void Load()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfigAsset>("Assets/Content/GameConfig.asset");
            main = Game.ParsePack(config.mainPack);
            daily = Game.ParsePack(config.dailyPack);
            events = Game.ParsePack(config.eventsPack);
            twoCat = Game.ParsePack(config.twoCatPack);
        }

        // G2 sizes, G1 tiers and the T6 policy (main ≥ 151), written out independently of LevelGenMenu's table.
        static int MainSize(int level) => level <= 5 ? 5 : level <= 10 ? 6 : level <= 50 ? 7 : level <= 150 ? 8 : level <= 300 ? 9 : level <= 650 ? 10 : 11;
        static int MainTier(int level) => level % 10 == 0 ? 2 : level % 10 == 5 && level >= 15 ? 1 : 0;
        static bool AllowT6(int level) => level >= 151;

        // Every pack: CSV name and T6 policy by 1-based position (plan §1c: main ≥ 151 and two-cat; never daily or events).
        (string name, LevelPack pack, Func<int, bool> allowT6)[] Packs => new (string, LevelPack, Func<int, bool>)[]
        {
            ("main", main, AllowT6), ("daily", daily, _ => false), ("events", events, _ => false), ("twocat", twoCat, _ => true),
        };

        Level L(int level) => main.levels[level - 1];

        // Up to 4 levels before `level` in its bucket (buckets end where the size changes).
        IEnumerable<Level> Previous4(int level) => Enumerable.Range(level - 4, 4).Where(p => p >= 1 && MainSize(p) == MainSize(level)).Select(L);

        [Test]
        public void Main_Has1000_SizesPerBucket()
        {
            Assert.AreEqual(1000, main.levels.Count);
            for (var n = 1; n <= 1000; n++)
            {
                Assert.AreEqual($"m{n:0000}", L(n).id);
                Assert.AreEqual(MainSize(n), L(n).size, L(n).id);
                Assert.AreEqual(1, L(n).k, L(n).id);
                Assert.AreEqual(MainTier(n), L(n).tier, L(n).id);
            }
        }

        [Test]
        public void Main_HardBeatsPrevious4InBucket()
        {
            for (var n = 10; n <= 1000; n += 10)
                Assert.Greater(L(n).score, Previous4(n).Max(l => l.score), L(n).id);
        }

        [Test]
        public void Main_EasyBelowPrevious4InBucket()
        {
            for (var n = 15; n <= 1000; n += 10)
                Assert.Less(L(n).score, Previous4(n).Min(l => l.score), L(n).id);
        }

        [Test]
        public void Main_NormalsNonDecreasingInBucket()
        {
            Level prev = null;
            for (var n = 1; n <= 1000; n++)
            {
                if (MainTier(n) != 0) continue;
                if (prev != null && prev.size == L(n).size) Assert.GreaterOrEqual(L(n).score, prev.score, L(n).id);
                prev = L(n);
            }
        }

        [Test]
        public void Main_UniqueAndLogic()
        {
            for (var n = 1; n <= main.levels.Count; n++) AssertUniqueAndLogic(L(n), AllowT6(n));
        }

        [Test]
        public void Main_LogicSolution_EqualsStored()
        {
            for (var n = 1; n <= main.levels.Count; n++) AssertLogicEqualsStored(L(n), AllowT6(n));
        }

        [Test]
        public void Daily_365_8x8()
        {
            Assert.AreEqual(Daily.PoolSize, daily.levels.Count);
            for (var i = 0; i < daily.levels.Count; i++)
            {
                var l = daily.levels[i];
                Assert.AreEqual($"d{i + 1:000}", l.id);
                Assert.AreEqual(8, l.size, l.id);
                Assert.AreEqual(1, l.k, l.id);
            }
        }

        [Test]
        public void Events_3x20_G7Sizes_AscendingPerSize()
        {
            Assert.AreEqual(WeeklyEvent.EventCount * WeeklyEvent.LevelCount, events.levels.Count);
            for (var i = 0; i < events.levels.Count; i++)
            {
                var l = events.levels[i];
                var n = i % WeeklyEvent.LevelCount + 1;
                Assert.AreEqual($"e{i / WeeklyEvent.LevelCount + 1}_{n:00}", l.id);
                Assert.AreEqual(n <= 7 ? 7 : n <= 14 ? 8 : 9, l.size, l.id);
                Assert.AreEqual(1, l.k, l.id);
                if (n > 1 && events.levels[i - 1].size == l.size) Assert.GreaterOrEqual(l.score, events.levels[i - 1].score, l.id);
            }
        }

        [Test]
        public void TwoCat_200_10x10k2_ScoreAscending()
        {
            Assert.AreEqual(200, twoCat.levels.Count);
            for (var i = 0; i < twoCat.levels.Count; i++)
            {
                var l = twoCat.levels[i];
                Assert.AreEqual($"t{i + 1:000}", l.id);
                Assert.AreEqual(10, l.size, l.id);
                Assert.AreEqual(2, l.k, l.id);
                if (i > 0) Assert.GreaterOrEqual(l.score, twoCat.levels[i - 1].score, l.id);
            }
        }

        [Test]
        public void DailyEventsTwoCat_UniqueAndLogic_EqualsStored()
        {
            foreach (var (_, pack, allowT6) in Packs.Skip(1))
                for (var i = 0; i < pack.levels.Count; i++)
                {
                    AssertUniqueAndLogic(pack.levels[i], allowT6(i + 1));
                    AssertLogicEqualsStored(pack.levels[i], allowT6(i + 1));
                }
        }

        [Test]
        public void T6_OnlyWhereAllowed()
        {
            foreach (var (_, pack, allowT6) in Packs)
                for (var i = 0; i < pack.levels.Count; i++)
                {
                    var l = pack.levels[i];
                    if (allowT6(i + 1)) continue;
                    StringAssert.DoesNotContain("T6", l.tech, l.id);
                    Assert.IsTrue(TechniqueSolver.SolveLogically(l.Grid, false).Solved, l.id);
                }
        }

        [Test]
        public void Regions_NoDuplicateAcrossPacks()
        {
            var dups = Packs.SelectMany(p => p.pack.levels).GroupBy(l => $"{l.size}|{l.k}|{l.regions}")
                .Where(g => g.Count() > 1).Select(g => string.Join("=", g.Select(l => l.id))).ToList();
            CollectionAssert.IsEmpty(dups);
        }

        [Test]
        public void Csv_RowPerLevel()
        {
            foreach (var (name, pack, _) in Packs)
            {
                var rows = File.ReadAllLines($"Reports/difficulty-{name}.csv");
                Assert.AreEqual("id,level,size,k,tier,score,tech", rows[0], name);
                Assert.AreEqual(pack.levels.Count + 1, rows.Length, name);
                for (var n = 1; n <= pack.levels.Count; n++)
                {
                    var l = pack.levels[n - 1];
                    Assert.AreEqual($"{l.id},{n},{l.size},{l.k},{l.tier},{l.score},{l.tech}", rows[n], name);
                }
            }
        }

        static void AssertUniqueAndLogic(Level l, bool allowT6)
        {
            Assert.AreEqual(l.size * l.size, l.regions.Length, l.id);
            Assert.IsTrue(Rules.IsValidSolution(l.Grid, l.solution), l.id);
            Assert.AreEqual(1, Uniqueness.Count(l.Grid), l.id);
            Assert.IsTrue(TechniqueSolver.SolveLogically(l.Grid, allowT6).Solved, l.id);
        }

        static void AssertLogicEqualsStored(Level l, bool allowT6) =>
            Assert.AreEqual(l.solution, TechniqueSolver.SolveLogically(l.Grid, allowT6).State.Cats.ToArray(), l.id);
    }
}
