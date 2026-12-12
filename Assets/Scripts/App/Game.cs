using System;
using System.IO;
using Nyangjari.Core;
using R3;
using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>The single meta model: config, packs, save, the current PlayRequest and the Changed stream.</summary>
    public sealed class Game
    {
        /// <summary>Test seam: FlowTests pin the date and reset it in TearDown.</summary>
        public static Func<DateTime> Clock = () => DateTime.Now;

        public Game(GameConfigAsset config)
        {
            Config = config;
            Save = SaveStore.Load();
        }

        public GameConfigAsset Config { get; }
        public SaveData Save { get; }

        LevelPack mainPack, dailyPack, eventsPack, twoCatPack;
        /// <summary>Level packs, each parsed from its <c>Config</c> TextAsset on first use.</summary>
        public LevelPack MainPack => mainPack ??= ParsePack(Config.mainPack);
        public LevelPack DailyPack => dailyPack ??= ParsePack(Config.dailyPack);
        public LevelPack EventsPack => eventsPack ??= ParsePack(Config.eventsPack);
        public LevelPack TwoCatPack => twoCatPack ??= ParsePack(Config.twoCatPack);

        public static LevelPack ParsePack(TextAsset json) => JsonUtility.FromJson<LevelPack>(json.text);

        /// <summary>The puzzle to open: set it before <c>navigator.PushAsync&lt;IPuzzleScreenView&gt;()</c>.</summary>
        public PlayRequest Play { get; set; }

        /// <summary>Fires after every save mutation (<see cref="Commit"/>); presenters refresh on it, since Initialize does not re-run on reveal.</summary>
        public Subject<Unit> Changed { get; } = new Subject<Unit>();

        /// <summary>Persists <see cref="Save"/> and raises <see cref="Changed"/>. Call after every save mutation.</summary>
        public void Commit()
        {
            SaveStore.Save(Save);
            Changed.OnNext(Unit.Default);
        }
    }

    /// <summary>Tutorial = the first-run lesson board (<see cref="Nyangjari.Core.Tutorial"/>), also replayed from Settings.</summary>
    public enum GameMode { Main, Daily, Event, TwoCat, Tutorial }

    /// <summary>Which puzzle the Puzzle screen plays.</summary>
    public sealed class PlayRequest
    {
        public readonly GameMode Mode;
        /// <summary>1-based level number (Main, Event, TwoCat) or yyyymmdd date (Daily).</summary>
        public readonly int Index;
        /// <summary>Optional: played as is instead of the pack's level (tests use it).</summary>
        public readonly Level Level;

        public PlayRequest(GameMode mode, int index, Level level = null)
        {
            Mode = mode;
            Index = index;
            Level = level;
        }
    }

    public static class SaveStore
    {
        static string path;

        /// <summary>Test seam: FlowTests point it at a temp file; null restores the default.</summary>
        public static string Path
        {
            get => path ?? System.IO.Path.Combine(Application.persistentDataPath, "save.json");
            set => path = value;
        }

        static string Tmp => Path + ".tmp";
        static string Bak => Path + ".bak";

        /// <summary>Missing file = defaults; corrupt file = .bak, else defaults.</summary>
        public static SaveData Load() => TryRead(Path) ?? TryRead(Bak) ?? new SaveData();

        static SaveData TryRead(string file)
        {
            if (!File.Exists(file)) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(file)); }
            catch (Exception) { return null; }
        }

        /// <summary>Write .tmp then swap in: Move for the first save, Replace (keeping .bak) afterwards.</summary>
        public static void Save(SaveData data)
        {
            File.WriteAllText(Tmp, JsonUtility.ToJson(data));
            if (File.Exists(Path)) File.Replace(Tmp, Path, Bak);
            else File.Move(Tmp, Path);
        }
    }
}
