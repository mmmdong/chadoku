using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Nyangjari.App;
using Nyangjari.Core;
using UnityEngine;

namespace Nyangjari.Tests
{
    public class SaveTests
    {
        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "nyangjari_save_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            SaveStore.Path = Path.Combine(dir, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            SaveStore.Path = null;
            Directory.Delete(dir, true);
        }

        static SaveData Filled() => new SaveData
        {
            version = 7,
            coins = 1234,
            nextLevel = 42,
            tutorialDone = true,
            ownedCats = { 0, 5, 21, 28 },
            catOrder = { 5, 28, 0, 21 },
            selectedSkin = 21,
            ownedFurniture = { 0, 4, 23 },
            equippedFurniture = new[] { 1, 0, 2, 0, 1, 2, 0, 1 },
            xHintStock = 6,
            catHintStock = 5,
            thinkHintStock = 7,
            freeHintsUsed = 2,
            freeHintsDate = 20260302,
            streakDays = 9,
            lastLoginDate = 20260301,
            winStreak = 4,
            bestWinStreak = 11,
            dailyStamps = { 20260301, 20260302 },
            eventIndex = 2,
            eventWeek = 11,
            eventCleared = { 1, 2, 7 },
            eventCompleted = true,
            twoCatNextLevel = 17,
            autoX = false,
            colorblind = true,
            haptics = false,
            notifications = false,
            sound = false,
            boxesPending = 3,
            resumes = { new Resume { level = "m0042", marks = "0120", hearts = 2, mistakes = 1, seconds = 95, hints = 1 } },
        };

        [Test]
        public void RoundTrip_AllFields()
        {
            var a = Filled();
            SaveStore.Save(a);
            var b = SaveStore.Load();
            var fields = typeof(SaveData).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.AreEqual(31, fields.Length, "new SaveData field: add it to Filled() so the round trip covers it");
            foreach (var f in fields)
            {
                var x = f.GetValue(a);
                var y = f.GetValue(b);
                var fresh = f.GetValue(new SaveData());
                if (x is System.Collections.Generic.List<Resume> rs) // classes: compare by content
                {
                    CollectionAssert.AreEqual(rs.Select(JsonUtility.ToJson), ((System.Collections.Generic.List<Resume>)y).Select(JsonUtility.ToJson), f.Name);
                    CollectionAssert.IsNotEmpty(rs, f.Name + " must be non-default in Filled()");
                }
                else if (x is System.Collections.IEnumerable xs && !(x is string))
                {
                    CollectionAssert.AreEqual(xs, (System.Collections.IEnumerable)y, f.Name);
                    CollectionAssert.AreNotEqual((System.Collections.IEnumerable)fresh, xs, f.Name + " must be non-default in Filled()");
                }
                else
                {
                    Assert.AreEqual(x, y, f.Name);
                    Assert.AreNotEqual(fresh, x, f.Name + " must be non-default in Filled()");
                }
            }
        }

        [Test]
        public void FirstSave_NoExistingFile()
        {
            Assert.IsFalse(File.Exists(SaveStore.Path));
            SaveStore.Save(new SaveData { coins = 5 });
            Assert.IsTrue(File.Exists(SaveStore.Path));
            Assert.IsFalse(File.Exists(SaveStore.Path + ".tmp"));
            Assert.IsFalse(File.Exists(SaveStore.Path + ".bak"), "nothing to back up on the first save");
            Assert.AreEqual(5, SaveStore.Load().coins);
        }

        [Test]
        public void Corrupt_FallsBackToBackup()
        {
            SaveStore.Save(new SaveData { coins = 10 });
            SaveStore.Save(new SaveData { coins = 20 }); // .bak = 10
            Assert.IsTrue(File.Exists(SaveStore.Path + ".bak"));
            File.WriteAllText(SaveStore.Path, "{ not json <<<");
            Assert.AreEqual(10, SaveStore.Load().coins);

            File.WriteAllText(SaveStore.Path + ".bak", "garbage");
            var d = SaveStore.Load();
            Assert.AreEqual(0, d.coins, "both corrupt: defaults");
            Assert.AreEqual(1, d.nextLevel);
        }

        [Test]
        public void Missing_Defaults()
        {
            var d = SaveStore.Load();
            Assert.AreEqual(0, d.coins);
            Assert.AreEqual(1, d.nextLevel);
            Assert.IsNotNull(d.ownedCats);
            Assert.AreEqual(8, d.equippedFurniture.Length);
            Assert.IsTrue(d.autoX, "auto-X is on for new players");
            Assert.IsFalse(File.Exists(SaveStore.Path), "loading must not create a file");
        }

        [Test]
        public void OldSave_GetsStartingHintStock()
        {
            File.WriteAllText(SaveStore.Path, "{\"version\":1,\"coins\":70,\"nextLevel\":12,\"xHintStock\":1}"); // from before cat/think stocks and streaks
            var d = SaveStore.Load();
            Assert.AreEqual(70, d.coins);
            Assert.AreEqual(1, d.xHintStock);
            Assert.AreEqual(2, d.catHintStock);
            Assert.AreEqual(3, d.thinkHintStock);
            Assert.AreEqual(0, d.winStreak);
        }
    }
}
