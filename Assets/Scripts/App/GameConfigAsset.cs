using System;
using Nyangjari.Core;
using UnityEngine;

namespace Nyangjari.App
{
    /// <summary>HUD/board icons (Assets/Art/Icons/*.png); file name = snake_case of the field, except padlock = lock.png.</summary>
    [Serializable]
    public sealed class IconSet
    {
        public Sprite heart, heartEmpty, coin, xMark, undo, hintX, hintCat, hintThink, playTriangle, padlock, stamp, box, settings, back;
    }

    /// <summary>The one config asset (Assets/Content/GameConfig.asset): tuning, art, palettes, level packs and sfx clips.</summary>
    public sealed class GameConfigAsset : ScriptableObject
    {
        public const int CatCount = 30, FurnitureSlots = 8, ItemsPerSlot = 3;

        public GameConfig tuning = new GameConfig();
        /// <summary>Seconds of clear celebration before the Result popup.</summary>
        public float clearDelay = 1.5f;

        /// <summary>cat_00..cat_29: 0-19 common, 20-26 rare, 27-29 limited.</summary>
        public Sprite[] catSprites = new Sprite[CatCount];
        /// <summary>Index = slot * 3 + item; slots: wallpaper, floor, window, sofa, cattower, rug, plant, lamp.</summary>
        public Sprite[] furnitureSprites = new Sprite[FurnitureSlots * ItemsPerSlot];
        public Sprite roomBase;
        public Sprite[] eventBanners = new Sprite[3];
        public IconSet icons = new IconSet();
        /// <summary>Main character Cheese (= cat_00) poses, Assets/Art/Mascot: cheer on Result with the default skin, think on tutorial and no-hint messages. Cry and peek sit directly in FailPopup and LobbyScreen.</summary>
        public Sprite mascotCheer, mascotThink;
        /// <summary>Board region fills, index = region (11 = max regions on 11×11). Calm pastels, all distinct.</summary>
        public Color[] paletteNormal =
        {
            new Color32(0xA9, 0xC9, 0xF2, 0xFF), new Color32(0xF8, 0xC6, 0xB3, 0xFF), new Color32(0xB3, 0xE3, 0xCF, 0xFF),
            new Color32(0xF2, 0xC2, 0xDA, 0xFF), new Color32(0xBF, 0xC6, 0xD6, 0xFF), new Color32(0xBE, 0xE0, 0xA6, 0xFF),
            new Color32(0xD2, 0xC6, 0xEE, 0xFF), new Color32(0xF6, 0xE2, 0x9E, 0xFF), new Color32(0xA6, 0xDE, 0xE6, 0xFF),
            new Color32(0xE8, 0xCC, 0xA8, 0xFF), new Color32(0xE2, 0xEE, 0xA2, 0xFF),
        };
        /// <summary>Colour-blind fills (save.colorblind): Okabe-Ito hues (orange, sky blue, bluish green, yellow, blue, vermillion, reddish purple, grey) pastel-ised so dark marks stay visible, plus lightness steps of blue, green and vermillion. Same indexing as <see cref="paletteNormal"/>.</summary>
        public Color[] paletteCvd =
        {
            new Color32(0xF1, 0xCA, 0x73, 0xFF), new Color32(0xA2, 0xD6, 0xF3, 0xFF), new Color32(0x80, 0xCE, 0xB9, 0xFF),
            new Color32(0xF8, 0xF2, 0xA0, 0xFF), new Color32(0x8C, 0xC0, 0xDC, 0xFF), new Color32(0xEA, 0xAE, 0x80, 0xFF),
            new Color32(0xE6, 0xBC, 0xD3, 0xFF), new Color32(0xB8, 0xB8, 0xB8, 0xFF), new Color32(0x5B, 0xA3, 0xD0, 0xFF),
            new Color32(0xE3, 0xF3, 0xD0, 0xFF), new Color32(0xF4, 0xD2, 0xC0, 0xFF),
        };
        /// <summary>Level packs (Assets/Content/Levels/*.json, written by Nyangjari/Levels menus); parse with <see cref="Game.ParsePack"/>.</summary>
        public TextAsset mainPack, dailyPack, eventsPack, twoCatPack;

        /// <summary>Synthesized by the Nyangjari/Audio/Synthesize SFX menu (Assets/Audio/sfx_*.wav).</summary>
        public AudioClip sfxPlace, sfxX, sfxWrong, sfxClear, sfxBox, sfxClick;
        /// <summary>Looping music (<see cref="Sfx.Music"/>); null = silent.</summary>
        public AudioClip bgm;

        public static CatRarity RarityOf(int catIndex) => Meta.RarityOf(catIndex);
    }
}
