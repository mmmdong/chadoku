using System;
using System.Collections.Generic;

namespace Nyangjari.Core
{
    /// <summary>Tuning defaults (plan §9 G-table), serialized inside GameConfigAsset.</summary>
    [Serializable]
    public sealed class GameConfig
    {
        public int maxHearts = 3;
        public int freeHintsPerDay = 3;

        // Box odds (percent). Common = 100 - rare; limited cats never come from the box.
        public int boxRarePct = 15;

        // Coins (G5). clearCoinsBySize[0] is 5x5 ... [6] is 11x11.
        public int[] clearCoinsBySize = { 10, 12, 15, 18, 22, 26, 30 };
        public int hardMultiplier = 2;
        public int twoCatCoins = 30;
        public int dailyCoins = 30;
        public int eventLevelCoins = 15;
        public int eventCompleteCoins = 300;
        public int streakBonusCoins = 100;
        public int streakBonusEvery = 7;
        public int boxRefundCoins = 100;
        public int boxEveryLevels = 10;

        // Costs.
        public int catHintCost = 100;
        public int thinkHintCost = 60;
        public int reviveCost = 150;
        public int xHintPackSize = 3;
        public int xHintPackCost = 90;
        public int catHintPackSize = 3;
        public int catHintPackCost = 250;
        public int thinkHintPackSize = 3;
        public int thinkHintPackCost = 150;

        /// <summary>Index = slot * 3 + item; slots: wallpaper, floor, window, sofa, cattower, rug, plant, lamp.</summary>
        public int[] furniturePrices =
        {
            80, 200, 400, 80, 200, 400, 80, 200, 400,
            100, 250, 500, 100, 250, 500,
            50, 120, 250, 50, 120, 250, 50, 120, 250,
        };

        // Unlocks: next main level to play >= N (G10).
        public int unlockDailyLevel = 15;
        public int unlockEventLevel = 30;
        public int unlockTwoCatLevel = 300;

        /// <summary>Seconds without a board move or tool tap before the puzzle wiggles a usable hint button (repeats while idle).</summary>
        public float idleNudgeSeconds = 30f;
    }

    /// <summary>A level left mid-way, resumed when the same level id opens again (<see cref="Resumes"/>).</summary>
    [Serializable]
    public sealed class Resume
    {
        public string level;
        /// <summary>One digit per cell: (int)<see cref="Mark"/>.</summary>
        public string marks;
        public int hearts, mistakes, seconds, hints;
    }

    /// <summary>Everything persisted by SaveStore. JsonUtility-friendly: public fields, lists/arrays only, every date is int yyyymmdd.
    /// Locale lives in Localization's PlayerPrefs, not here.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int coins;
        /// <summary>Next main level to play (1-based).</summary>
        public int nextLevel = 1;
        public bool tutorialDone;

        public List<int> ownedCats = new List<int>();
        /// <summary>Cats in the order obtained (oldest first); the room shows the last 3 (G13).</summary>
        public List<int> catOrder = new List<int>();
        /// <summary>Cat index used as the puzzle skin; -1 = default.</summary>
        public int selectedSkin = -1;

        /// <summary>Furniture ids = slot * 3 + item.</summary>
        public List<int> ownedFurniture = new List<int>();
        /// <summary>Per slot (0..7): equipped item 0..2, -1 = none.</summary>
        public int[] equippedFurniture = { -1, -1, -1, -1, -1, -1, -1, -1 };

        public int xHintStock;
        /// <summary>Stocked cat/think hints, used before the paid popup. The initialisers are the starting gift, for saves from
        /// before stocks too (JsonUtility keeps them for missing fields).</summary>
        public int catHintStock = 2;
        public int thinkHintStock = 3;
        public int freeHintsUsed;
        public int freeHintsDate;

        public int streakDays;
        public int lastLoginDate;

        /// <summary>Main levels cleared in a row; the fail popup resets it.</summary>
        public int winStreak;
        public int bestWinStreak;

        public List<int> dailyStamps = new List<int>();

        public int eventIndex;
        /// <summary>Week id of the stored event progress (WeeklyEvent.WeekId); -1 = none yet.</summary>
        public int eventWeek = -1;
        /// <summary>Cleared event level numbers (1..20) of that week.</summary>
        public List<int> eventCleared = new List<int>();
        public bool eventCompleted;

        /// <summary>Next two-cat level to play (1-based).</summary>
        public int twoCatNextLevel = 1;

        public bool autoX = true;
        public bool colorblind;
        public bool haptics = true;
        public bool notifications = true;
        public bool sound = true;

        /// <summary>Unopened boxes (one earned per boxEveryLevels main levels).</summary>
        public int boxesPending;

        /// <summary>Levels left mid-way, oldest first (<see cref="Resumes.Max"/> at most).</summary>
        public List<Resume> resumes = new List<Resume>();
    }
}
