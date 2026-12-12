using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;
using Nyangjari.App;
using Nyangjari.Core;
using UIFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

namespace Nyangjari.Tests
{
    public class FlowTests : FlowTestBase
    {
        [UnityTest]
        public IEnumerator Boot_ShowsLobby_NoPopup()
        {
            yield return Boot();
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.AreEqual(1, Navigator.ScreenCount);
            Assert.AreEqual(0, Navigator.PopupCount);
        }

        [UnityTest]
        public IEnumerator Back_OnRoot_NoOp()
        {
            yield return Boot();
            var handled = true;
            yield return Navigator.BackAsync().ToCoroutine(r => handled = r);
            Assert.IsFalse(handled);
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.AreEqual(1, Navigator.ScreenCount);
            Assert.AreEqual(0, Navigator.PopupCount);
        }

        [UnityTest]
        public IEnumerator Lobby_PlayButton_OpensPuzzleLevel1()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            Assert.AreEqual(GameMode.Main, game.Play.Mode);
            Assert.AreEqual(1, game.Play.Index);
            Assert.AreSame(game.MainPack.levels[0], ((IPuzzleScreenView)TopView()).Board.Board.Level);

            yield return Click("BackButton");
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.AreEqual(1, Navigator.ScreenCount);

            // Game.Changed refreshes the revealed Lobby; the same Play button then opens level 2.
            game.Save.nextLevel = 2;
            game.Commit();
            var label = ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == "PlayButton").GetComponentInChildren<TMPro.TMP_Text>();
            yield return Until(() => label.text.Contains("2"), "Lobby label refresh");
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen again");
            Assert.AreSame(game.MainPack.levels[1], ((IPuzzleScreenView)TopView()).Board.Board.Level);
        }

        TMPro.TMP_Text LobbyText(string name) =>
            ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>(true).Single(t => t.name == name);

        static SaveData StreakSave(int days, int cats = 0) => new SaveData
        {
            lastLoginDate = 20260301, streakDays = days, coins = 10,
            ownedCats = Enumerable.Range(0, cats).ToList(), catOrder = Enumerable.Range(0, cats).ToList(),
        };

        [UnityTest]
        public IEnumerator Lobby_ShowsCoinsCollectionStreak()
        {
            var save = StreakSave(2, 12);
            save.coins = 1240;
            save.nextLevel = 20; // hard (tier 2) level; daily unlocked (15), event locked (30)
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            var lobby = (Component)TopView();
            Assert.AreEqual("1,240", LobbyText("Coins_Dyn").text);
            yield return Until(() => LobbyText("CollectionLabel").text.Contains("12/30"), "collection label");
            yield return Until(() => LobbyText("StreakLabel").text.Contains("3"), "streak label (2 -> 3)");
            Assert.AreEqual(3, game.Save.streakDays);
            var play = lobby.GetComponentsInChildren<Button>().Single(b => b.name == "PlayButton");
            Assert.IsTrue(play.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("20"));
            Assert.IsTrue(lobby.GetComponentsInChildren<Transform>(true).Single(t => t.name == "HardBadge").gameObject.activeSelf, "level 20 is hard");

            Transform Tile(string n, string child) => lobby.GetComponentsInChildren<Button>().Single(b => b.name == n).transform.Find(child);
            Assert.IsFalse(Tile("DailyButton", "Lock").gameObject.activeSelf);
            Assert.IsTrue(Tile("DailyButton", "Dot").gameObject.activeSelf, "today's daily is not stamped");
            Assert.IsTrue(Tile("EventButton", "Lock").gameObject.activeSelf);
            Assert.IsTrue(Tile("TwoCatButton", "Lock").gameObject.activeSelf);

            // A locked mode explains itself; the stamp removes the dot and a commit refreshes the revealed Lobby.
            yield return Click("EventButton");
            yield return Until(() => TopView() is IMessagePopupView, "locked message");
            yield return Until(() => ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains("30")), "unlock level in message");
            yield return Navigator.BackAsync().ToCoroutine();
            game.Save.dailyStamps.Add(Today.Year * 10000 + Today.Month * 100 + Today.Day);
            game.Save.nextLevel = 30;
            game.Commit();
            Assert.IsFalse(Tile("DailyButton", "Dot").gameObject.activeSelf);
            Assert.IsFalse(Tile("EventButton", "Lock").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator RoomView_SlotSpritesEqualEquipped_CatsEqualRecent3()
        {
            var save = StreakSave(1, 0);
            save.ownedCats = new List<int> { 5, 9, 2, 14, 20 };
            save.catOrder = new List<int> { 5, 9, 2, 14, 20 };
            save.equippedFurniture = new[] { 0, -1, 2, 1, -1, 0, 1, 2 };
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            var cfg = game.Config;
            var room = ((ILobbyScreenView)TopView()).Room;

            void Check()
            {
                Assert.AreEqual(8, room.Slots.Count);
                for (var s = 0; s < 8; s++)
                {
                    var item = game.Save.equippedFurniture[s];
                    if (item < 0) Assert.IsFalse(room.Slots[s].enabled, $"slot {s} empty");
                    else
                    {
                        Assert.IsTrue(room.Slots[s].enabled, $"slot {s}");
                        Assert.AreSame(cfg.furnitureSprites[s * 3 + item], room.Slots[s].sprite, $"slot {s}");
                    }
                }
                var recent = Meta.RoomCats(game.Save);
                Assert.AreEqual(3, room.Cats.Count);
                for (var i = 0; i < 3; i++)
                {
                    Assert.AreEqual(i < recent.Count, room.Cats[i].enabled, $"cat {i}");
                    if (i < recent.Count) Assert.AreSame(cfg.catSprites[recent[i]], room.Cats[i].sprite, $"cat {i}");
                }
            }

            CollectionAssert.AreEqual(new[] { 20, 14, 2 }, Meta.RoomCats(game.Save));
            Check();
            Assert.AreSame(cfg.catSprites[20], room.Cats[0].sprite, "newest cat first");

            game.Save.equippedFurniture = new[] { -1, 1, -1, 0, 2, -1, -1, 0 };
            Meta.AddCat(game.Save, 27);
            game.Commit();
            Assert.AreSame(cfg.catSprites[27], room.Cats[0].sprite);
            Check();
        }

        [UnityTest]
        public IEnumerator StreakBonusPopup_OnlyOnBonusDay()
        {
            // Day 6 -> day 7: bonus popup and +100 coins.
            yield return Boot(StreakSave(6));
            var game = Container.Resolve<Game>();
            yield return Until(() => TopView() is IMessagePopupView, "streak popup");
            Assert.AreEqual(7, game.Save.streakDays);
            Assert.AreEqual(10 + 100, game.Save.coins);
            Assert.AreEqual(100, game.Config.tuning.streakBonusCoins);
            yield return Until(() => ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains("7") && t.text.Contains("100")), "popup text");
            yield return Navigator.BackAsync().ToCoroutine();
            Assert.AreEqual(0, Navigator.PopupCount);

            // Relaunching the same day grants nothing and shows nothing.
            yield return Boot(keepSave: true);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0, Navigator.PopupCount);
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.AreEqual(110, Container.Resolve<Game>().Save.coins);

            // A normal next day (5 -> 6) shows nothing.
            yield return Boot(StreakSave(5));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0, Navigator.PopupCount);
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.AreEqual(6, Container.Resolve<Game>().Save.streakDays);
            Assert.AreEqual(10, Container.Resolve<Game>().Save.coins);
        }

        [UnityTest]
        public IEnumerator Puzzle_RendersCells_ColorsMatchRegions()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            foreach (var level in new[] { game.MainPack.levels[0], Generated(11, 1), Generated(10, 2) })
            {
                var what = $"{level.size}x{level.size} k={level.k}";
                game.Play = new PlayRequest(GameMode.Main, 1, level);
                yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
                var board = ((IPuzzleScreenView)TopView()).Board;
                var n = level.size;
                Assert.AreEqual(n * n, board.GetComponentsInChildren<Image>().Count(i => i.name == "Cell"), what);
                for (var c = 0; c < n * n; c++)
                    Assert.AreEqual(game.Config.paletteNormal[level.Grid.Region[c]], board.Fill(c).color, $"{what} cell {c}");
                yield return Navigator.PopAsync().ToCoroutine();
            }
        }

        [UnityTest]
        public IEnumerator ColorblindToggle_CellColorsEqualCvdPalette()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            yield return Click("SettingsButton");
            yield return Until(() => TopView() is ISettingsScreenView, "Settings");
            Named<Toggle>("ColorblindToggle").isOn = true;
            yield return Click("BackButton");
            var level = Generated(11, 1);
            yield return OpenPuzzle(level);
            for (var c = 0; c < level.size * level.size; c++)
            {
                Assert.AreEqual(game.Config.paletteCvd[level.Grid.Region[c]], PuzzleBoard.Fill(c).color, $"cell {c}");
                Assert.AreNotEqual(game.Config.paletteNormal[level.Grid.Region[c]], PuzzleBoard.Fill(c).color, $"cell {c} still normal");
            }
        }

        [UnityTest]
        public IEnumerator Board_Tap_X()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var board = PuzzleBoard;
            // A real raycast hits a cell Image whose down/drag handler is the BoardView, with no click handler on the way.
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = CellScreenPoint(7) }, hits);
            Assert.AreSame(board.gameObject, ExecuteEvents.GetEventHandler<IPointerDownHandler>(hits[0].gameObject), hits[0].gameObject.name);
            Assert.AreSame(board.gameObject, ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject));
            Assert.IsNull(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject));

            yield return TapCell(7);
            Assert.AreEqual(Mark.X, board.Board.Marks[7]);
            Assert.IsTrue(board.MarkImage(7).enabled);
            Assert.AreEqual(1, board.Board.Marks.Count(m => m != Mark.Empty));
        }

        [UnityTest]
        public IEnumerator Board_DoubleTapSameCell_Cat()
        {
            yield return Boot(new SaveData { autoX = false }); // only the cat: auto-X would add its own marks and undo batch
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            var cell = board.Level.solution[0];
            yield return DoubleTapCell(cell);
            Assert.AreEqual(Mark.Cat, board.Marks[cell]);
            Assert.AreEqual(1, board.Marks.Count(m => m != Mark.Empty));
            Assert.AreEqual(0, board.UndoCount, "the first tap's X is reverted without an undo entry");
            Assert.AreEqual(board.MaxHearts, board.Hearts);
        }

        [UnityTest]
        public IEnumerator Board_WrongCat_LosesHeart()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var view = PuzzleBoard;
            var board = view.Board;
            var cell = Enumerable.Range(0, board.Grid.Cells).First(c => !board.Level.solution.Contains(c));
            var color = view.Fill(cell).color;
            var hearts = ((Component)TopView()).GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Heart")).OrderBy(i => i.name).ToArray();
            yield return DoubleTapCell(cell);
            Assert.AreEqual(Mark.WrongX, board.Marks[cell]);
            Assert.AreEqual(board.MaxHearts - 1, board.Hearts);
            Assert.AreNotEqual(hearts[0].sprite, hearts[hearts.Length - 1].sprite, "HUD shows a lost heart");
            yield return Until(() => view.Fill(cell).color != color, "red flash");
            yield return Until(() => view.Fill(cell).color == color, "flash back to the region colour");
        }

        [UnityTest]
        public IEnumerator Board_TapAThenB_TwoXs_NoCat()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            yield return TapCell(0);
            yield return new WaitForSecondsRealtime(0.1f); // inside the double-tap window, but another cell
            yield return TapCell(1);
            Assert.AreEqual(Mark.X, board.Marks[0]);
            Assert.AreEqual(Mark.X, board.Marks[1]);
            Assert.IsFalse(board.Marks.Contains(Mark.Cat));
            Assert.AreEqual(2, board.UndoCount);
        }

        [UnityTest]
        public IEnumerator Board_DragThenRelease_LastCellStaysX()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            yield return DragCells(0, 1, 2);
            for (var c = 0; c < 3; c++) Assert.AreEqual(Mark.X, board.Marks[c], $"cell {c}");
            Assert.AreEqual(3, board.Marks.Count(m => m != Mark.Empty));
            Assert.AreEqual(1, board.UndoCount, "one batch");
        }

        [UnityTest]
        public IEnumerator Board_SecondPointer_RollsBackDrag()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var view = PuzzleBoard;
            PointerDown(0);
            PointerDrag(1);
            PointerDrag(2);
            Assert.IsTrue(view.MarkImage(1).enabled && view.MarkImage(2).enabled, "provisional Xs shown");
            Assert.IsTrue(view.Board.Marks.All(m => m == Mark.Empty), "nothing committed during the drag");

            PointerDown(12, pointerId: 1);
            Assert.IsFalse(view.MarkImage(0).enabled || view.MarkImage(1).enabled || view.MarkImage(2).enabled, "provisional Xs cleared");
            PointerUp(12, pointerId: 1);
            PointerUp(2);
            yield return null;
            Assert.IsTrue(view.Board.Marks.All(m => m == Mark.Empty));
            Assert.AreEqual(0, view.Board.UndoCount);
        }

        [UnityTest]
        public IEnumerator Board_Zoom_EnabledFor11x11()
        {
            BoardView.DpiOverride = 480f; // a phone-like dpi; the Editor's 96 dpi makes every cell >= 44 pt (max zoom 1)
            yield return Boot();
            yield return OpenPuzzle();
            var view = PuzzleBoard;
            Assert.IsFalse(view.Layout.ZoomEnabled, "5x5 has big cells");
            Scroll(12, 1f);
            Assert.AreEqual(1f, view.Layout.Scale);
            yield return Navigator.PopAsync().ToCoroutine();

            yield return OpenPuzzle(Generated(11, 1));
            view = PuzzleBoard;
            var cells = view.Fill(0).transform.parent;
            Assert.IsTrue(view.Layout.ZoomEnabled);
            Assert.Greater(view.Layout.MaxScale, 1.2f);
            Assert.IsNotNull(view.GetComponentInParent<RectMask2D>(), "BoardArea clips the zoomed content");

            // Pinch out: fingers on cells 60 and 62, the second moves to 64 (distance x2, clamped to MaxScale) around cell 62.
            PointerDown(60);
            PointerDown(62, pointerId: 1);
            PointerDrag(64, pointerId: 1);
            PointerUp(64, pointerId: 1);
            PointerUp(60);
            yield return null;
            Assert.AreEqual(view.Layout.MaxScale, view.Layout.Scale, 1e-4f);
            Assert.AreEqual(view.Layout.MaxScale, cells.localScale.x, 1e-4f);
            Assert.IsTrue(view.Board.Marks.All(m => m == Mark.Empty), "a pinch never marks");

            // Zoomed mapping: unzoomed, cell 59's new screen point would map to cell 58.
            yield return TapCell(59);
            Assert.AreEqual(Mark.X, view.Board.Marks[59]);
            Assert.AreEqual(1, view.Board.Marks.Count(m => m != Mark.Empty));

            for (var i = 0; i < 10; i++) Scroll(60, -1f);
            Assert.AreEqual(1f, view.Layout.Scale);
            Assert.AreEqual(Vector2.zero, ((RectTransform)cells).anchoredPosition, "unzoomed content is centred");
            Scroll(60, 1f);
            Assert.AreEqual(1.1f, view.Layout.Scale, 1e-4f);
        }

        [UnityTest]
        public IEnumerator SolveLevel1_ShowsResult_NextLoadsLevel2()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            var level = PuzzleBoard.Board.Level;
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            Assert.AreEqual(2, game.Save.nextLevel);
            Assert.AreEqual(Rewards.ClearCoins(game.Config.tuning, level.size, false), game.Save.coins);
            Assert.AreEqual(2, SaveStore.Load().nextLevel, "committed on clear");

            yield return Click("NextButton");
            yield return Until(() => Navigator.PopupCount == 0, "Result closed");
            Assert.IsInstanceOf<IPuzzleScreenView>(TopView());
            Assert.AreEqual(2, Navigator.ScreenCount, "Next reuses the Puzzle screen");
            Assert.AreEqual(2, game.Play.Index);
            Assert.AreSame(game.MainPack.levels[1], PuzzleBoard.Board.Level);
            Assert.AreEqual(BoardStatus.Playing, PuzzleBoard.Board.Status);
            Assert.IsTrue(PuzzleBoard.Board.Marks.All(m => m == Mark.Empty));
        }

        [UnityTest]
        public IEnumerator Result_2x_UsesGate_DoublesCoins()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            yield return OpenPuzzle();
            var baseCoins = Rewards.ClearCoins(game.Config.tuning, PuzzleBoard.Board.Level.size, false);
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            Assert.AreEqual(baseCoins, game.Save.coins);

            yield return Click("DoubleButton");
            Assert.AreEqual(RewardPlacement.Double, gate.LastPlacement);
            Assert.AreEqual(2 * baseCoins, game.Save.coins);
            Assert.AreEqual(2 * baseCoins, SaveStore.Load().coins, "committed");
            Assert.IsInstanceOf<IResultPopupView>(TopView(), "the Result stays open");
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Button>().Any(b => b.name == "DoubleButton"), "one bonus per clear");
        }

        [UnityTest]
        public IEnumerator Clear_DailyEventTwoCat_PayModeCoins_NoMainProgress()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            var save = game.Save;
            var tuning = game.Config.tuning;
            var today = Meta.ToInt(Today);
            var cases = new[]
            {
                (new PlayRequest(GameMode.Daily, today), game.DailyPack.levels[Daily.Index(today)], tuning.dailyCoins),
                (new PlayRequest(GameMode.Event, 1), game.EventsPack.levels[WeeklyEvent.Index(today) * WeeklyEvent.LevelCount], tuning.eventLevelCoins),
                (new PlayRequest(GameMode.TwoCat, 1), game.TwoCatPack.levels[0], tuning.twoCatCoins),
            };
            foreach (var (play, level, coins) in cases)
            {
                var before = save.coins;
                game.Play = play;
                yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
                yield return null;
                Assert.AreSame(level, PuzzleBoard.Board.Level, $"{play.Mode} level from its pack");
                yield return PlaceCats();
                yield return Until(() => TopView() is IResultPopupView, $"{play.Mode} result");
                Assert.AreEqual(before + coins, save.coins, $"{play.Mode} coins");
                yield return Click("LobbyButton");
                yield return Until(() => TopView() is ILobbyScreenView, "Lobby");
            }
            CollectionAssert.AreEqual(new[] { today }, save.dailyStamps);
            CollectionAssert.AreEqual(new[] { 1 }, save.eventCleared);
            Assert.AreEqual(2, save.twoCatNextLevel);
            Assert.AreEqual(1, save.nextLevel, "no main progress");
            Assert.AreEqual(0, save.boxesPending, "no box");
        }

        [UnityTest]
        public IEnumerator ThreeWrong_ShowsFail_CoinContinueMinus150()
        {
            yield return Boot(new SaveData { coins = 200 });
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            yield return PlaceWrongCats(3);
            yield return Until(() => TopView() is IFailPopupView, "Fail popup");
            Assert.AreEqual(BoardStatus.Failed, board.Status);

            yield return Click("CoinButton");
            yield return Until(() => Navigator.PopupCount == 0, "Fail closed");
            Assert.IsInstanceOf<IPuzzleScreenView>(TopView());
            Assert.AreEqual(50, game.Save.coins);
            Assert.AreEqual(50, SaveStore.Load().coins, "committed");
            Assert.AreEqual(1, board.Hearts);
            Assert.AreEqual(BoardStatus.Playing, board.Status);
            Assert.AreEqual(3, board.Marks.Count(m => m == Mark.WrongX), "marks kept");
        }

        [UnityTest]
        public IEnumerator BackDuringCelebration_NoResultOverLobby()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            yield return PlaceCats();
            Assert.AreEqual(BoardStatus.Solved, PuzzleBoard.Board.Status);
            Assert.AreEqual(0, Navigator.PopupCount, "still celebrating");

            yield return Navigator.BackAsync().ToCoroutine(); // Android back
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            yield return new WaitForSecondsRealtime(game.Config.clearDelay + 1f);
            Assert.AreEqual(0, Navigator.PopupCount);
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.AreEqual(1, Navigator.ScreenCount);
            Assert.AreEqual(2, game.Save.nextLevel, "the clear is saved before the celebration");
        }

        [UnityTest]
        public IEnumerator NoPopupDuringSolve()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            var rng = new System.Random(14);
            var prev = -1;
            for (var i = 0; i < 30; i++)
            {
                int cell;
                do cell = rng.Next(board.Grid.Cells); while (cell == prev); // same cell twice in a row = a double tap
                prev = cell;
                yield return TapCell(cell);
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.AreEqual(0, Navigator.PopupCount, $"tap {i}");
            }
            Assert.AreEqual(BoardStatus.Playing, board.Status);
            Assert.IsInstanceOf<IPuzzleScreenView>(TopView());
        }

        [UnityTest]
        public IEnumerator ProgressPersistsAcrossSceneReload()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            var coins = game.Save.coins;
            Assert.Greater(coins, 0);
            yield return Click("LobbyButton");
            yield return Until(() => TopView() is ILobbyScreenView, "Lobby");

            yield return Boot(keepSave: true);
            game = Container.Resolve<Game>();
            Assert.AreEqual(2, game.Save.nextLevel);
            Assert.AreEqual(coins, game.Save.coins);
            var texts = ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>();
            Assert.AreEqual(coins.ToString("N0"), texts.Single(t => t.name == "Coins_Dyn").text);
            var playText = ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == "PlayButton").GetComponentInChildren<TMPro.TMP_Text>();
            yield return Until(() => playText.text.Contains("2"), "Lobby shows level 2");
        }

        [UnityTest]
        public IEnumerator Undo_RevertsLastX()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            yield return TapCell(3);
            Assert.AreEqual(Mark.X, board.Marks[3]);
            yield return Click("UndoButton");
            Assert.AreEqual(Mark.Empty, board.Marks[3]);
            Assert.IsFalse(PuzzleBoard.MarkImage(3).enabled);
        }

        [UnityTest]
        public IEnumerator ClearX_OnlyWithAnX_TakesThemAllOff() => UniTask.ToCoroutine(async () =>
        {
            await Boot().ToUniTask();
            await OpenPuzzle().ToUniTask();
            var board = PuzzleBoard.Board;
            Assert.IsFalse(ButtonOf("ClearXButton").interactable, "no X on a fresh board");
            await TapCell(3).ToUniTask();
            await TapCell(4).ToUniTask();
            Assert.IsTrue(ButtonOf("ClearXButton").interactable);
            // A real tap: the Button clears (and disables itself) before PressScale hears the click, which must still sound.
            var press = ButtonOf("ClearXButton").GetComponent<PressScale>();
            Sfx.LastPlayed = null;
            press.OnPointerDown(new PointerEventData(EventSystem.current));
            press.OnPointerUp(new PointerEventData(EventSystem.current));
            await Click("ClearXButton").ToUniTask();
            press.OnPointerClick(new PointerEventData(EventSystem.current));
            Assert.AreEqual("sfx_click", Sfx.LastPlayed, "the clearing tap clicks");
            Assert.IsFalse(board.Marks.Contains(Mark.X));
            Assert.IsFalse(PuzzleBoard.MarkImage(3).enabled);
            Assert.IsFalse(ButtonOf("ClearXButton").interactable, "nothing left to clear");
            await Click("UndoButton").ToUniTask();
            Assert.AreEqual(Mark.X, board.Marks[3], "undo brings them back");
            Assert.AreEqual(Mark.X, board.Marks[4]);
            Assert.IsTrue(ButtonOf("ClearXButton").interactable);
        });

        [UnityTest]
        public IEnumerator XHint_FreeThenStockThenGate()
        {
            var save = new SaveData { xHintStock = 1 };
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            yield return OpenPuzzle(Generated(11, 1));
            var board = PuzzleBoard.Board;
            var today = Meta.ToInt(Game.Clock());
            var tuning = game.Config.tuning;
            Assert.AreEqual(3, tuning.freeHintsPerDay);
            var xs = 0;
            for (var use = 1; use <= 5; use++)
            {
                yield return Click("XHintButton");
                var now = board.Marks.Count(m => m == Mark.X);
                Assert.Greater(now, xs, $"use {use} marks X cells");
                xs = now;
                Assert.AreEqual(use == 5 ? RewardPlacement.Hint : RewardPlacement.None, gate.LastPlacement, $"use {use}: only the 5th goes through the gate");
                Assert.AreEqual(Mathf.Min(use, 3), game.Save.freeHintsUsed, $"use {use}");
                Assert.AreEqual(use >= 4 ? 0 : 1, game.Save.xHintStock, $"use {use}");
                Assert.AreEqual(0, Navigator.PopupCount, "no popup for the X hint");
            }
            Assert.AreEqual(0, FreeHints.Remaining(game.Save, today, tuning));
            Assert.AreEqual(3, SaveStore.Load().freeHintsUsed, "committed");
            Assert.IsTrue(((Component)TopView()).GetComponentsInChildren<Transform>().Single(t => t.parent != null && t.parent.name == "XHintButton" && t.name == "Play").gameObject.activeSelf, "orange ▶ at 0");
        }

        [UnityTest]
        public IEnumerator XHint_EmptyConsumesNothing()
        {
            var save = new SaveData { xHintStock = 1 };
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            // Every non-solution cell is already X: nothing is left to prove.
            board.DragX(Enumerable.Range(0, board.Grid.Cells).Except(board.Level.solution));
            yield return Click("XHintButton");
            yield return Until(() => TopView() is IMessagePopupView, "nothing-to-show message");
            Assert.AreEqual(0, game.Save.freeHintsUsed);
            Assert.AreEqual(1, game.Save.xHintStock);
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Button>().Any(b => b.name == "RewardButton" && b.gameObject.activeInHierarchy), "info box has no reward");
            yield return Click("CancelButton");
            yield return Until(() => Navigator.PopupCount == 0, "message closed");
            Assert.AreEqual(0, game.Save.freeHintsUsed);
        }

        [UnityTest]
        public IEnumerator CatHint_CoinPath_Minus100_PlacesSolutionCat()
        {
            yield return Boot(new SaveData { coins = 250, catHintStock = 0 }); // no stock: the paid popup
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            var cell = Hints.CatHint(board);
            yield return Click("CatHintButton");
            yield return Until(() => TopView() is IMessagePopupView, "cat message");
            Assert.AreEqual(250, game.Save.coins, "nothing is spent before confirming");
            yield return Click("CoinButton");
            yield return Until(() => Navigator.PopupCount == 0, "message closed");
            Assert.AreEqual(Mark.Cat, board.Marks[cell]);
            Assert.Contains(cell, board.Level.solution);
            Assert.AreEqual(150, game.Save.coins);
            Assert.AreEqual(150, SaveStore.Load().coins, "committed");
        }

        [UnityTest]
        public IEnumerator CatHint_CantAfford_CoinButtonDisabled()
        {
            yield return Boot(new SaveData { coins = 99, catHintStock = 0 });
            yield return OpenPuzzle();
            yield return Click("CatHintButton");
            yield return Until(() => TopView() is IMessagePopupView, "cat message");
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == "CoinButton").interactable);
        }

        [UnityTest]
        public IEnumerator CatHint_RewardPath_UsesGate()
        {
            yield return Boot(new SaveData { coins = 10, catHintStock = 0 });
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            var cell = Hints.CatHint(board);
            yield return Click("CatHintButton");
            yield return Until(() => TopView() is IMessagePopupView, "cat message");
            yield return Click("RewardButton");
            yield return Until(() => Navigator.PopupCount == 0, "message closed");
            Assert.AreEqual(RewardPlacement.Hint, gate.LastPlacement);
            Assert.AreEqual(Mark.Cat, board.Marks[cell]);
            Assert.AreEqual(10, game.Save.coins, "no coins spent");
        }

        [UnityTest]
        public IEnumerator ThinkHint_CoinPath_Minus60_HighlightsAndBanner()
        {
            yield return Boot(new SaveData { coins = 100, thinkHintStock = 0 }); // no stock: the paid popup
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            var view = PuzzleBoard;
            var step = Hints.Think(view.Board, false);
            Assert.IsNotNull(step, "level 1 has a first logical step");
            yield return Click("ThinkButton");
            yield return Until(() => TopView() is IMessagePopupView, "think message");
            yield return Click("CoinButton");
            yield return Until(() => Navigator.PopupCount == 0, "message closed");
            Assert.AreEqual(40, game.Save.coins);

            var screen = (Component)TopView();
            var banner = screen.GetComponentsInChildren<Transform>(true).Single(t => t.name == "ThinkBanner").gameObject;
            var text = banner.GetComponentInChildren<TMPro.TMP_Text>();
            // The reason names the step's line or region ("분홍 구역").
            var db = UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase;
            var (key, args) = Hints.Reason(step, view.Board.Grid, k => db.GetLocalizedString("UI", k), "color_n");
            Assert.AreEqual(step.ReasonKey, key);
            Assert.IsNotEmpty(args);
            var expected = string.Format(db.GetLocalizedString("UI", key), args);
            Assert.IsTrue(banner.activeSelf);
            yield return Until(() => text.text == expected, "banner text = " + step.ReasonKey);
            var lit = view.GetComponentsInChildren<Image>().Count(i => i.name == "Highlight");
            Assert.AreEqual(step.Highlight.Distinct().Count(), lit);

            var other = Enumerable.Range(0, view.Board.Grid.Cells).First(c => !step.Highlight.Contains(c));
            yield return TapCell(other);
            Assert.IsFalse(banner.activeSelf, "the next move clears the banner");
            Assert.AreEqual(0, view.GetComponentsInChildren<Image>().Count(i => i.name == "Highlight"));
        }

        // Stocked cat/think hints are used at once (no popup); at 0 the button shows ▶ and the paid popup is back.
        // A hint makes the clear "깔끔해요!" (no mistakes, hints used).
        [UnityTest]
        public IEnumerator CatThinkHints_StockFirst_NoPopup_ThenPaid()
        {
            yield return Boot(new SaveData { catHintStock = 1, thinkHintStock = 1 });
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            var board = PuzzleBoard.Board;
            var screen = (Component)TopView();
            GameObject Child(string button, string name) =>
                screen.GetComponentsInChildren<Transform>(true).Single(t => t.parent != null && t.parent.name == button && t.name == name).gameObject;
            foreach (var button in new[] { "CatHintButton", "ThinkButton" })
            {
                Assert.IsTrue(Child(button, "Badge").activeSelf, button);
                Assert.AreEqual("1", Child(button, "Badge").GetComponentInChildren<TMPro.TMP_Text>().text, button);
                Assert.IsFalse(Child(button, "Play").activeSelf, button);
            }

            var cell = Hints.CatHint(board);
            yield return Click("CatHintButton");
            Assert.AreEqual(0, Navigator.PopupCount, "a stocked hint opens no popup");
            Assert.AreEqual(Mark.Cat, board.Marks[cell]);
            Assert.AreEqual(0, game.Save.catHintStock);
            Assert.AreEqual(0, SaveStore.Load().catHintStock, "committed");
            yield return Click("ThinkButton");
            Assert.AreEqual(0, Navigator.PopupCount);
            Assert.AreEqual(0, game.Save.thinkHintStock);
            Assert.IsTrue(Child("ThinkBanner", "Reason").activeInHierarchy, "banner shown");
            foreach (var button in new[] { "CatHintButton", "ThinkButton" })
            {
                Assert.IsFalse(Child(button, "Badge").activeSelf, button);
                Assert.IsTrue(Child(button, "Play").activeSelf, button + ": orange ▶ at 0");
            }

            yield return Click("CatHintButton");
            yield return Until(() => TopView() is IMessagePopupView, "paid popup at 0");
            yield return Navigator.BackAsync().ToCoroutine();
            Assert.AreEqual(0, game.Save.coins);

            foreach (var c in board.Level.solution.Where(c => board.Marks[c] != Mark.Cat).ToArray()) yield return DoubleTapCell(c);
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            var grade = UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase.GetLocalizedString("UI", "grade_clean");
            yield return Until(() => ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == grade), "grade: no mistakes, hints used");
        }

        // Main clears count up; the fail popup resets. From 2 wins a level opens with the "N연승!" toast.
        [UnityTest]
        public IEnumerator WinStreak_ClearAdds_ToastFrom2_FailResets()
        {
            yield return Boot(new SaveData { winStreak = 1, bestWinStreak = 1 });
            var game = Container.Resolve<Game>();
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            var toast = ((Component)TopView()).GetComponentsInChildren<Toast>(true).Single();
            Assert.IsFalse(toast.gameObject.activeSelf, "no toast at 1 win");
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            Assert.AreEqual(2, game.Save.winStreak);
            Assert.AreEqual(2, game.Save.bestWinStreak);
            var perfect = UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase.GetLocalizedString("UI", "grade_perfect");
            yield return Until(() => ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == perfect), "grade: no mistakes, no hints");

            yield return Click("NextButton");
            yield return Until(() => Navigator.PopupCount == 0, "Result closed");
            Assert.IsTrue(toast.gameObject.activeSelf, "level 2 opens with the streak toast");
            var text = toast.GetComponentInChildren<TMPro.TMP_Text>();
            yield return Until(() => text.text.Contains("2"), "toast names the streak");

            yield return PlaceWrongCats(3);
            yield return Until(() => TopView() is IFailPopupView, "Fail popup");
            Assert.AreEqual(0, game.Save.winStreak);
            Assert.AreEqual(0, SaveStore.Load().winStreak, "committed");
            Assert.AreEqual(2, game.Save.bestWinStreak);
        }

        // The Result's pick (Lobby or Next) does not matter: a box earned by this clear opens right after it.
        [UnityTest]
        public IEnumerator Level10Clear_OpensBox_AddsCat()
        {
            yield return Boot(new SaveData { nextLevel = 10 });
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            Assert.AreEqual(10, game.Play.Index);
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            Assert.AreEqual(1, game.Save.boxesPending, "level 10 earns a box");
            yield return Click("LobbyButton");
            yield return Until(() => TopView() is IBoxPopupView, "Box popup");
            Assert.AreEqual(1, game.Save.boxesPending);

            var coins = game.Save.coins;
            yield return Click("OpenButton");
            Assert.AreEqual(RewardPlacement.BoxOpen, gate.LastPlacement);
            Assert.AreEqual(0, game.Save.boxesPending);
            Assert.IsTrue(game.Save.ownedCats.Count == 1 || game.Save.coins == coins + game.Config.tuning.boxRefundCoins);
            Assert.AreEqual(1, SaveStore.Load().ownedCats.Count, "committed");
            var box = (Component)TopView();
            var cat = game.Save.ownedCats[0];
            yield return Until(() => box.GetComponentsInChildren<Image>().Any(i => i.sprite == game.Config.catSprites[cat]), "the cat is revealed (after the shake and burst)");
            Assert.IsFalse(box.GetComponentsInChildren<Button>().Any(b => b.name == "OpenButton"), "no more boxes pending");

            yield return Click("LaterButton"); // "OK" after a reveal
            yield return Until(() => Navigator.PopupCount == 0 && TopView() is ILobbyScreenView, "back on the Lobby");
        }

        // U9: from the solving move the Result is up within 2 s (the celebration runs clearDelay, 1-2 s by spec).
        [UnityTest]
        public IEnumerator ClearCelebration_ResultAppearsWithin2s()
        {
            yield return Boot();
            var game = Container.Resolve<Game>();
            yield return OpenPuzzle();
            var solvedAt = -1f;
            using (PuzzleBoard.Moved.Subscribe(r => { if (r.Solved) solvedAt = Time.realtimeSinceStartup; }))
            {
                yield return PlaceCats();
                Assert.GreaterOrEqual(solvedAt, 0f, "the last cat solved the board");
                yield return Until(() => TopView() is IResultPopupView, "Result popup", 3f);
            }
            var elapsed = Time.realtimeSinceStartup - solvedAt;
            Assert.Less(elapsed, 2f, "celebration + Result within 2 s");
            Assert.GreaterOrEqual(elapsed, game.Config.clearDelay - .1f, "the celebration plays out before the Result");
        }

        // The tween waits observe Ct: Back during the box animation ends the presenter quietly.
        [UnityTest]
        public IEnumerator BackDuringBoxAnim_NoException()
        {
            yield return Boot(new SaveData { boxesPending = 1 });
            var game = Container.Resolve<Game>();
            Navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>().Forget();
            yield return Until(() => TopView() is IBoxPopupView, "Box popup");
            yield return Click("OpenButton");
            Assert.AreEqual(0, game.Save.boxesPending, "the box is opened; its animation is running");
            yield return new WaitForSecondsRealtime(.3f);
            yield return Navigator.BackAsync().ToCoroutine();
            yield return Until(() => Navigator.PopupCount == 0, "Box closed by Back");
            yield return new WaitForSecondsRealtime(1.5f); // past the end of the animation
            LogAssert.NoUnexpectedReceived();
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
        }

        [UnityTest]
        public IEnumerator Box_Later_KeepsPending()
        {
            yield return Boot(new SaveData { nextLevel = 10 });
            var game = Container.Resolve<Game>();
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            yield return Click("NextButton");
            yield return Until(() => TopView() is IBoxPopupView, "Box popup");
            yield return Click("LaterButton");
            yield return Until(() => Navigator.PopupCount == 0, "Box closed");
            Assert.AreEqual(1, game.Save.boxesPending);
            Assert.AreEqual(0, game.Save.ownedCats.Count);
            Assert.IsInstanceOf<IPuzzleScreenView>(TopView());
            Assert.AreEqual(11, game.Play.Index, "Next went on after the box");

            // Later: the Lobby badges the Collection tile and the Collection offers the pending box.
            yield return Navigator.PopAsync().ToCoroutine();
            var dot = ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == "CollectionButton").transform.Find("Dot");
            Assert.IsTrue(dot.gameObject.activeSelf);
            yield return Click("CollectionButton");
            yield return Until(() => TopView() is ICollectionScreenView, "Collection screen");
            yield return Click("OpenBoxButton");
            yield return Until(() => TopView() is IBoxPopupView, "Box popup from the Collection");
            yield return Click("OpenButton");
            Assert.AreEqual(0, game.Save.boxesPending);
            Assert.AreEqual(1, game.Save.ownedCats.Count);
            yield return Click("LaterButton");
            yield return Until(() => TopView() is ICollectionScreenView, "Collection again");
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Button>(true).Single(b => b.name == "OpenBoxButton").gameObject.activeSelf, "nothing pending");
        }

        [UnityTest]
        public IEnumerator SelectSkin_BoardMarkSpriteEqualsSkin()
        {
            var save = new SaveData { ownedCats = new List<int> { 0, 3, 7 }, catOrder = new List<int> { 0, 3, 7 } };
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            var sprites = game.Config.catSprites;
            yield return Click("CollectionButton");
            yield return Until(() => TopView() is ICollectionScreenView, "Collection screen");
            var screen = (Component)TopView();
            Button TileOf(int cat) => screen.GetComponentsInChildren<TileItemView>().Select(v => v.GetComponent<Button>())
                .FirstOrDefault(b => b.transform.Find("Icon").GetComponent<Image>().sprite == sprites[cat]);
            yield return Until(() => TileOf(7) != null, "tile of cat 7");
            Assert.AreEqual(30, game.Config.catSprites.Length);
            // Unowned cats share the cream silhouette, so they are found by their "?" instead of their own picture.
            var locked = screen.GetComponentsInChildren<TileItemView>().Select(v => v.GetComponent<Button>())
                .First(b => b.transform.Find("Unknown_Dyn").gameObject.activeSelf);
            Assert.AreEqual("cat_unknown", locked.transform.Find("Icon").GetComponent<Image>().sprite.name, "unowned cats show a silhouette");
            Assert.IsFalse(TileOf(7).transform.Find("Unknown_Dyn").gameObject.activeSelf);

            locked.onClick.Invoke();
            yield return null;
            Assert.AreEqual(-1, game.Save.selectedSkin, "an unowned cat cannot be picked");
            TileOf(7).onClick.Invoke();
            yield return null;
            Assert.AreEqual(7, game.Save.selectedSkin);
            Assert.AreEqual(7, SaveStore.Load().selectedSkin, "committed");
            Assert.IsTrue(TileOf(7).transform.Find("Selected").gameObject.activeSelf, "the picked cat is outlined");
            Assert.IsFalse(TileOf(3).transform.Find("Selected").gameObject.activeSelf);

            yield return Click("BackButton");
            yield return Until(() => TopView() is ILobbyScreenView, "Lobby");
            yield return Click("PlayButton");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            var cell = PuzzleBoard.Board.Level.solution[0];
            yield return DoubleTapCell(cell);
            Assert.AreEqual(Mark.Cat, PuzzleBoard.Board.Marks[cell]);
            Assert.AreSame(sprites[7], PuzzleBoard.MarkImage(cell).sprite);
        }

        Button ButtonOf(string name) => ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == name);

        [UnityTest]
        public IEnumerator BuyEquip_UpdatesRoomSlotSpriteAndCoins()
        {
            var save = StreakSave(1);
            save.coins = 1000;
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            yield return Click("RoomButton");
            yield return Until(() => TopView() is IRoomScreenView, "Room screen");
            var screen = (IRoomScreenView)TopView();
            yield return Click("SlotTab3"); // sofa
            yield return Click("ItemTile1"); // furniture id 10, 250 coins
            yield return Until(() => TopView() is IMessagePopupView, "buy confirm");
            yield return Click("CoinButton");
            yield return Until(() => TopView() is IRoomScreenView, "back on Room");
            Assert.AreEqual(750, game.Save.coins);
            CollectionAssert.Contains(game.Save.ownedFurniture, 10);
            Assert.AreEqual(1, game.Save.equippedFurniture[3]);
            Assert.AreSame(game.Config.furnitureSprites[10], screen.Room.Slots[3].sprite);
            Assert.AreEqual(750, SaveStore.Load().coins, "committed");

            // Tapping the equipped item again empties an object slot.
            yield return Click("ItemTile1");
            Assert.AreEqual(-1, game.Save.equippedFurniture[3]);
            Assert.IsFalse(screen.Room.Slots[3].enabled);
            Assert.AreEqual(750, game.Save.coins, "no second charge");

            // Cancelling the confirm buys nothing.
            yield return Click("ItemTile2");
            yield return Until(() => TopView() is IMessagePopupView, "buy confirm 2");
            yield return Click("CancelButton");
            yield return Until(() => TopView() is IRoomScreenView, "back on Room 2");
            Assert.AreEqual(750, game.Save.coins);
            CollectionAssert.DoesNotContain(game.Save.ownedFurniture, 11);
        }

        [UnityTest]
        public IEnumerator Shop_BuyFurniture_ThenEquip()
        {
            var save = StreakSave(1);
            save.coins = 100;
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            var sprites = game.Config.furnitureSprites;
            yield return Click("ShopButton");
            yield return Until(() => TopView() is IShopScreenView, "Shop screen");
            var screen = (Component)TopView();
            Button TileOf(int id) => screen.GetComponentsInChildren<TileItemView>().Select(v => v.GetComponent<Button>())
                .FirstOrDefault(b => b.transform.Find("Icon").GetComponent<Image>().sprite == sprites[id]);
            yield return Until(() => TileOf(0) != null, "tile of furniture 0");

            TileOf(0).onClick.Invoke(); // wallpaper item 0, 80 coins
            yield return Until(() => TopView() is IMessagePopupView, "buy confirm");
            Assert.IsTrue(ButtonOf("CoinButton").interactable);
            yield return Click("CoinButton");
            yield return Until(() => TopView() is IShopScreenView, "back on Shop");
            Assert.AreEqual(20, game.Save.coins);
            CollectionAssert.Contains(game.Save.ownedFurniture, 0);
            Assert.AreEqual(-1, game.Save.equippedFurniture[0], "buying in the Shop does not equip");

            TileOf(0).onClick.Invoke(); // owned -> equip
            yield return null;
            Assert.AreEqual(0, game.Save.equippedFurniture[0]);
            Assert.IsTrue(TileOf(0).transform.Find("Selected").gameObject.activeSelf, "equipped outline");

            // Too poor: the confirm's coin button is disabled.
            TileOf(2).onClick.Invoke(); // wallpaper item 2, 400 coins
            yield return Until(() => TopView() is IMessagePopupView, "buy confirm too expensive");
            Assert.IsFalse(ButtonOf("CoinButton").interactable);
            yield return Click("CancelButton");
            Assert.AreEqual(20, game.Save.coins);
        }

        [UnityTest]
        public IEnumerator ShopHintPacks_AddStock()
        {
            var save = StreakSave(1);
            save.coins = 90 + 250 + 150 + 10;
            save.xHintStock = 1;
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            yield return Click("ShopButton");
            yield return Until(() => TopView() is IShopScreenView, "Shop screen");
            yield return Click("HintsTab");
            yield return Click("BuyHintsButton");
            Assert.AreEqual(410, game.Save.coins);
            Assert.AreEqual(4, game.Save.xHintStock);
            yield return new WaitForSecondsRealtime(.5f); // the buy buttons share one click throttle
            yield return Click("BuyCatHintsButton");
            Assert.AreEqual(160, game.Save.coins);
            Assert.AreEqual(2 + 3, game.Save.catHintStock);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Click("BuyThinkHintsButton");
            Assert.AreEqual(10, game.Save.coins);
            Assert.AreEqual(3 + 3, game.Save.thinkHintStock);
            var saved = SaveStore.Load();
            Assert.AreEqual((4, 5, 6), (saved.xHintStock, saved.catHintStock, saved.thinkHintStock), "committed");
            yield return null;
            foreach (var button in new[] { "BuyHintsButton", "BuyCatHintsButton", "BuyThinkHintsButton" })
                Assert.IsFalse(ButtonOf(button).interactable, button + ": 10 coins cannot buy another pack");
        }

        // ---- S21: Daily calendar, weekly event, two-cat list (all unlocked at level 300)

        static SaveData Unlocked()
        {
            var save = StreakSave(1);
            save.nextLevel = 300;
            return save;
        }

        TMPro.TMP_Text TextOf(string name) =>
            ((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>().Single(t => t.name == name);

        /// <summary>The visible list tile whose label reads <paramref name="label"/> (ListView only builds on-screen tiles).</summary>
        Button TileLabelled(string label) => ((Component)TopView()).GetComponentsInChildren<TileItemView>()
            .Select(v => v.transform.Find("Label").GetComponent<TMPro.TMP_Text>()).Single(t => t.gameObject.activeSelf && t.text == label)
            .GetComponentInParent<Button>();

        [UnityTest]
        public IEnumerator Daily_TodayFree_StampAdded()
        {
            yield return Boot(Unlocked());
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            var today = Meta.ToInt(Today);
            var coins = game.Save.coins;
            yield return Click("DailyButton");
            yield return Until(() => TopView() is IDailyScreenView, "Daily screen");
            Assert.IsFalse(ButtonOf("Day_" + today).transform.Find("Stamp").gameObject.activeSelf);
            Assert.IsTrue(ButtonOf("Day_" + today).transform.Find("Today").gameObject.activeSelf, "today is highlighted");
            Assert.IsFalse(ButtonOf("Day_" + today).transform.Find("Play").gameObject.activeSelf, "today needs no ▶");

            yield return Click("Day_" + today);
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            Assert.AreEqual(GameMode.Daily, game.Play.Mode);
            Assert.AreEqual(today, game.Play.Index);
            Assert.AreEqual(RewardPlacement.None, gate.LastPlacement, "today is free");
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            CollectionAssert.Contains(game.Save.dailyStamps, today);
            Assert.AreEqual(coins + game.Config.tuning.dailyCoins, game.Save.coins);
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Transform>(true).Single(x => x.name == "BoxBar").gameObject.activeSelf, "no box bar outside Main");
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Button>().Any(b => b.name == "NextButton"), "no Next after a daily");

            yield return Click("LobbyButton");
            yield return Until(() => TopView() is IDailyScreenView, "back on the calendar");
            Assert.AreEqual(2, Navigator.ScreenCount);
            Assert.IsTrue(ButtonOf("Day_" + today).transform.Find("Stamp").gameObject.activeSelf, "stamped");
        }

        [UnityTest]
        public IEnumerator Daily_Past_UsesGate()
        {
            yield return Boot(Unlocked());
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            yield return Click("DailyButton");
            yield return Until(() => TopView() is IDailyScreenView, "Daily screen");
            Assert.IsTrue(ButtonOf("Day_20260301").transform.Find("Play").gameObject.activeSelf, "past unstamped day shows ▶");
            yield return Click("Day_20260301");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle screen");
            Assert.AreEqual(RewardPlacement.PastDaily, gate.LastPlacement);
            Assert.AreEqual(GameMode.Daily, game.Play.Mode);
            Assert.AreEqual(20260301, game.Play.Index);
            Assert.AreSame(game.DailyPack.levels[Daily.Index(20260301)], PuzzleBoard.Board.Level);
            yield return Click("BackButton");
            Assert.IsInstanceOf<IDailyScreenView>(TopView());

            // Last month is reachable (and only last month); its days are ▶ too.
            Assert.IsTrue(ButtonOf("PrevButton").interactable, "prev month available");
            Assert.IsFalse(ButtonOf("NextButton").interactable, "already on the current month");
            yield return Click("PrevButton");
            Assert.IsTrue(ButtonOf("NextButton").interactable);
            Assert.IsFalse(ButtonOf("PrevButton").interactable, "only the previous month");
            yield return new WaitForSecondsRealtime(0.5f); // day clicks share one throttle
            yield return Click("Day_20260228");
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle for last month's day");
            Assert.AreEqual(20260228, game.Play.Index);
        }

        [UnityTest]
        public IEnumerator Daily_Future_Locked()
        {
            yield return Boot(Unlocked());
            var game = Container.Resolve<Game>();
            var gate = (InstantRewardGate)Container.Resolve<IRewardGate>();
            yield return Click("DailyButton");
            yield return Until(() => TopView() is IDailyScreenView, "Daily screen");
            yield return Click("Day_20260303");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsInstanceOf<IDailyScreenView>(TopView());
            Assert.AreEqual(2, Navigator.ScreenCount, "nothing pushed");
            Assert.AreEqual(RewardPlacement.None, gate.LastPlacement, "no gate for a locked day");
            Assert.IsNull(game.Play);
        }

        [UnityTest]
        public IEnumerator Event_Complete20_GrantsLimitedCat()
        {
            var today = Meta.ToInt(Today);
            var save = Unlocked();
            save.coins = 0;
            save.eventWeek = WeeklyEvent.WeekId(today);
            save.eventIndex = WeeklyEvent.Index(today);
            save.eventCleared = Enumerable.Range(1, 19).ToList();
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            var cat = WeeklyEvent.FirstLimitedCat + WeeklyEvent.Index(today);
            yield return Click("EventButton");
            yield return Until(() => TopView() is IEventScreenView, "Event screen");
            Assert.AreEqual("19/20", TextOf("Progress").text);
            Assert.IsNotEmpty(TextOf("RewardName").text, "the limited cat's name is shown");
            CollectionAssert.DoesNotContain(game.Save.ownedCats, cat);

            game.Play = new PlayRequest(GameMode.Event, 20);
            yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
            yield return null;
            Assert.AreSame(game.EventsPack.levels[WeeklyEvent.Index(today) * WeeklyEvent.LevelCount + 19], PuzzleBoard.Board.Level);
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Button>().Any(b => b.name == "NextButton"), "the 20th is the last level");
            yield return Click("LobbyButton");
            yield return Until(() => TopView() is IMessagePopupView, "reveal");
            CollectionAssert.Contains(game.Save.ownedCats, cat);
            Assert.IsTrue(game.Save.eventCompleted);
            Assert.AreSame(game.Config.catSprites[cat], ((Component)TopView()).GetComponentsInChildren<Image>().Single(i => i.name == "Icon").sprite, "the reveal shows the cat");
            Assert.AreEqual(game.Config.tuning.eventLevelCoins, game.Save.coins);
            yield return Click("CancelButton");
            yield return Until(() => TopView() is IEventScreenView, "back on Event");
            yield return Until(() => TextOf("Progress").text == "20/20", "progress 20/20");
        }

        [UnityTest]
        public IEnumerator Event_Complete20_OwnedCat_PaysCoins()
        {
            var today = Meta.ToInt(Today);
            var cat = WeeklyEvent.FirstLimitedCat + WeeklyEvent.Index(today);
            var save = Unlocked();
            save.coins = 0;
            save.eventWeek = WeeklyEvent.WeekId(today);
            save.eventIndex = WeeklyEvent.Index(today);
            save.eventCleared = Enumerable.Range(1, 19).ToList();
            save.ownedCats = new List<int> { cat };
            save.catOrder = new List<int> { cat };
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            game.Play = new PlayRequest(GameMode.Event, 20);
            yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
            yield return null;
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            yield return Click("LobbyButton");
            yield return Until(() => TopView() is IMessagePopupView, "reveal");
            Assert.AreEqual(game.Config.tuning.eventLevelCoins + game.Config.tuning.eventCompleteCoins, game.Save.coins);
            Assert.AreSame(game.Config.icons.coin, ((Component)TopView()).GetComponentsInChildren<Image>().Single(i => i.name == "Icon").sprite);
        }

        [UnityTest]
        public IEnumerator Event_Tiles_SequentialUnlock()
        {
            var today = Meta.ToInt(Today);
            var save = Unlocked();
            save.eventWeek = WeeklyEvent.WeekId(today);
            save.eventIndex = WeeklyEvent.Index(today);
            save.eventCleared = new List<int> { 1, 2 };
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            yield return Click("EventButton");
            yield return Until(() => TopView() is IEventScreenView, "Event screen");
            Assert.AreEqual("2/20", TextOf("Progress").text);
            yield return Until(() => ((Component)TopView()).GetComponentsInChildren<TileItemView>().Length > 0, "tiles");
            TileLabelled("1").onClick.Invoke(); // cleared: nothing
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsInstanceOf<IEventScreenView>(TopView());
            TileLabelled("3").onClick.Invoke(); // the next level
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle for level 3");
            Assert.AreEqual(GameMode.Event, game.Play.Mode);
            Assert.AreEqual(3, game.Play.Index);
            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            yield return Click("NextButton");
            yield return Until(() => game.Play.Index == 4, "Next plays event level 4");
            Assert.AreEqual(BoardStatus.Playing, PuzzleBoard.Board.Status);
            Assert.AreEqual(3, Navigator.ScreenCount, "Lobby, Event, Puzzle: Next reuses the Puzzle");
        }

        [UnityTest]
        public IEnumerator TwoCat_LockedBelow300_UnlockedAt300()
        {
            var save = Unlocked();
            save.nextLevel = 299;
            yield return Boot(save);
            var game = Container.Resolve<Game>();
            yield return Click("TwoCatButton");
            yield return Until(() => TopView() is IMessagePopupView, "locked message");
            Assert.AreEqual(1, Navigator.ScreenCount);
            yield return Navigator.BackAsync().ToCoroutine();

            game.Save.nextLevel = 300;
            game.Commit();
            yield return Click("TwoCatButton");
            yield return Until(() => TopView() is ITwoCatScreenView, "Two-cat screen");
            Assert.AreEqual(2, Navigator.ScreenCount);
            Assert.IsTrue(TextOf("Title").text.Contains("0/200"), TextOf("Title").text);
            yield return Until(() => ((Component)TopView()).GetComponentsInChildren<TileItemView>().Length > 0, "tiles");
            TileLabelled("1").onClick.Invoke();
            yield return Until(() => TopView() is IPuzzleScreenView, "Puzzle for two-cat level 1");
            Assert.AreEqual(GameMode.TwoCat, game.Play.Mode);
            Assert.AreEqual(2, PuzzleBoard.Board.Grid.K);

            yield return PlaceCats();
            yield return Until(() => TopView() is IResultPopupView, "Result popup");
            Assert.IsFalse(((Component)TopView()).GetComponentsInChildren<Transform>(true).Single(x => x.name == "BoxBar").gameObject.activeSelf);
            Assert.AreEqual(2, game.Save.twoCatNextLevel);
            yield return Click("NextButton");
            yield return Until(() => game.Play.Index == 2, "Next plays two-cat level 2");
            Assert.AreSame(game.TwoCatPack.levels[1], PuzzleBoard.Board.Level);
        }

        static readonly Dictionary<(int, int), Level> generated = new Dictionary<(int, int), Level>();

        /// <summary>A size×size level with k cats per unit: the first success from a fixed seed, cached for the class.</summary>
        internal static Level Generated(int size, int k)
        {
            if (generated.TryGetValue((size, k), out var level)) return level;
            var opt = new GenOptions { allowT6 = k == 2 };
            for (var attempt = 0; attempt < 300; attempt++)
                if (Generator.TryGenerate(size, k, Generator.Seed("flowtests", size, k, 0, attempt), opt, out level))
                    return generated[(size, k)] = level;
            Assert.Fail($"No {size}x{size} k={k} level in 300 attempts");
            return null;
        }

        // ---- S22: settings and tutorial ----

        bool localeChanged;

        [TearDown]
        public void RestoreLocale()
        {
            if (!localeChanged) return;
            localeChanged = false;
            PlayerPrefs.DeleteKey("selected-locale");
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale("ko");
            PlayerPrefs.DeleteKey("selected-locale"); // setting the locale writes the pref again
        }

        bool HasKey(string key) =>
            ((Component)TopView()).GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>().Any(e => e.StringReference.TableEntryReference.Key == key);

        T Named<T>(string name) where T : Component => ((Component)TopView()).GetComponentsInChildren<T>().Single(c => c.name == name);

        bool Shows(string key) =>
            ((Component)TopView()).GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>()
            .Any(e => e.StringReference.TableEntryReference.Key == key && e.gameObject.activeInHierarchy);

        float RuleCardsAlpha => ((Component)TopView()).transform.Find("Middle/RuleCards").GetComponent<CanvasGroup>().alpha;
        bool DimOn => ((Component)TopView()).transform.Find("Tutorial/Dim/Top").gameObject.activeInHierarchy;
        bool ToolsOn => ((Component)TopView()).transform.Find("Tools").gameObject.activeInHierarchy;

        // After a step: the praise (dim lifted), then the next step starts by itself.
        async UniTask NextStep(int done)
        {
            await WaitFor(() => Shows($"tut{done}_good") && !DimOn, $"praise {done}, dim lifted");
            Assert.IsFalse(ToolsOn, "no item UI before the item step");
            await WaitFor(() => Shows($"tut{done + 1}_rule"), $"step {done + 1} on its own");
        }

        // Plays the lesson board as shown: step cells only, then the remaining cats. Ends on the "규칙을 다 배웠어요" card.
        async UniTask SolveTutorial()
        {
            await WaitFor(() => TopView() is IPuzzleScreenView && Shows("tut1_rule") && Shows("tut1_do"), "step 1: rule on top, what to do below");
            await Seconds(.3f); // the slide-in moves the board under the pointer
            Assert.AreEqual(0f, RuleCardsAlpha, "the bubbles tell the rules: no rule cards");
            Assert.IsFalse(ToolsOn, "no item UI before the item step");
            Assert.IsTrue(DimOn, "dark except the step's cells");
            var board = PuzzleBoard.Board;
            await DoubleTapCell(5).ToUniTask();
            Assert.AreEqual(Mark.Empty, board.Marks[5], "only the step's cells react");
            await DoubleTapCell(Tutorial.FirstCat).ToUniTask();
            await NextStep(1);
            await DoubleTapCell(Tutorial.LineCells[0]).ToUniTask(); // a quick double tap on an X step: the X stays, no cat, no red X
            Assert.AreEqual(Mark.X, board.Marks[Tutorial.LineCells[0]]);
            await Seconds(.35f);
            foreach (var c in Tutorial.LineCells.Skip(1))
            {
                await TapCell(c).ToUniTask();
                await Seconds(.35f); // no double tap
            }
            await NextStep(2);
            await DragCells(Tutorial.TouchCells).ToUniTask();
            await NextStep(3);
            Assert.IsFalse(DimOn, "step 4: no dim");
            Assert.IsTrue(ToolsOn, "step 4 brings the tools in");
            Assert.IsFalse(((Component)TopView()).transform.Find("Tools").GetComponentsInChildren<Transform>().Any(t => t.name == "Badge" || t.name == "Play"),
                "no hint counts or ▶ in the lesson");
            foreach (var c in board.Level.solution.Where(c => board.Marks[c] != Mark.Cat).ToArray()) await DoubleTapCell(c).ToUniTask();
            await WaitFor(() => TopView() is IMessagePopupView && HasKey("tut_done_title"), "done card");
        }

        [UnityTest]
        public IEnumerator FirstRun_GuidedTutorial_ThenLevel1() => UniTask.ToCoroutine(async () =>
        {
            await Boot(firstRun: true).ToUniTask();
            var game = Container.Resolve<Game>();
            Assert.IsFalse(game.Save.tutorialDone);
            await SolveTutorial();
            Assert.IsTrue(game.Save.tutorialDone);
            Assert.IsTrue(SaveStore.Load().tutorialDone);
            Assert.AreEqual(1, game.Save.nextLevel, "the lesson is no level");
            await Click("CancelButton").ToUniTask();
            await WaitFor(() => Navigator.PopupCount == 0 && game.Play.Mode == GameMode.Main, "level 1 in place");
            Assert.AreEqual(1, game.Play.Index);
            Assert.AreEqual(2, Navigator.ScreenCount, "Lobby + Puzzle");
            Assert.IsFalse(Shows("tut4_rule"), "no lesson bubble on a real level");
            Assert.AreEqual(1f, RuleCardsAlpha, "the rule cards are back");
            Assert.IsTrue(ToolsOn);

            // Relaunch: no tutorial any more.
            await Boot(keepSave: true).ToUniTask();
            await Seconds(.5f);
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
        });

        [UnityTest]
        public IEnumerator FirstRun_BackingOut_MarksTutorialDone() => UniTask.ToCoroutine(async () =>
        {
            await Boot(firstRun: true).ToUniTask();
            var game = Container.Resolve<Game>();
            await WaitFor(() => TopView() is IPuzzleScreenView, "lesson board");
            await Click("BackButton").ToUniTask();
            await WaitFor(() => game.Save.tutorialDone, "tutorialDone on the Lobby");
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());
            Assert.IsTrue(SaveStore.Load().tutorialDone);
        });

        [UnityTest]
        public IEnumerator Settings_ReplayTutorial_ReturnsToSettings() => UniTask.ToCoroutine(async () =>
        {
            await Boot().ToUniTask();
            await Click("SettingsButton").ToUniTask();
            await WaitFor(() => TopView() is ISettingsScreenView, "Settings");
            await Click("TutorialButton").ToUniTask();
            await SolveTutorial();
            await Click("CancelButton").ToUniTask();
            await WaitFor(() => TopView() is ISettingsScreenView, "back on Settings");
        });

        [UnityTest]
        public IEnumerator Puzzle_ResumesWhereLeft_AcrossRelaunch_UntilCleared() => UniTask.ToCoroutine(async () =>
        {
            await Boot().ToUniTask();
            await OpenPuzzle().ToUniTask();
            var board = PuzzleBoard.Board;
            var wrong = Enumerable.Range(0, board.Grid.Cells).Except(board.Level.solution).First(c => !board.Grid.Neighbours(board.Level.solution[0]).Contains(c) && c != board.Level.solution[0]);
            await DoubleTapCell(board.Level.solution[0]).ToUniTask();
            await DoubleTapCell(wrong).ToUniTask(); // a mistake: red X, 2 hearts
            var marks = board.MarksText;
            await Click("BackButton").ToUniTask();
            await WaitFor(() => TopView() is ILobbyScreenView, "Lobby");

            await Boot(keepSave: true).ToUniTask(); // relaunch
            await OpenPuzzle().ToUniTask();
            var resumed = PuzzleBoard.Board;
            Assert.AreEqual(marks, resumed.MarksText);
            Assert.AreEqual(2, resumed.Hearts);
            Assert.AreEqual(1, resumed.Mistakes);

            foreach (var c in resumed.Level.solution.Where(c => resumed.Marks[c] != Mark.Cat).ToArray()) await DoubleTapCell(c).ToUniTask();
            await WaitFor(() => TopView() is IResultPopupView, "Result");
            Assert.IsNull(Resumes.Find(Container.Resolve<Game>().Save, resumed.Level.id), "a cleared level starts fresh");
            Assert.IsEmpty(SaveStore.Load().resumes);
        });

        [UnityTest]
        public IEnumerator Puzzle_ResumedWithNoHearts_ReopensFailPopup() => UniTask.ToCoroutine(async () =>
        {
            var save = new SaveData();
            save.resumes.Add(new Resume { level = "m0001", marks = new string('0', 25), hearts = 0, mistakes = 3, seconds = 40 });
            await Boot(save).ToUniTask();
            await OpenPuzzle().ToUniTask();
            await WaitFor(() => TopView() is IFailPopupView, "the fail popup it was left on");
            await Click("RestartButton").ToUniTask();
            await WaitFor(() => TopView() is IPuzzleScreenView, "fresh board");
            Assert.AreEqual(3, PuzzleBoard.Board.Hearts);
            Assert.AreEqual(3, Resumes.Find(SaveStore.Load(), "m0001").hearts, "re-saved, so leaving now won't reopen the popup");
        });

        [UnityTest]
        public IEnumerator Puzzle_IdleWigglesAStockedHint() => UniTask.ToCoroutine(async () =>
        {
            await Boot(new SaveData { autoX = false }).ToUniTask(); // the cat's lines stay empty: the X hint has work
            var tuning = Container.Resolve<Game>().Config.tuning;
            var idle = tuning.idleNudgeSeconds;
            tuning.idleNudgeSeconds = 1.5f; // the config asset: restored below
            try
            {
                await OpenPuzzle().ToUniTask();
                await DoubleTapCell(PuzzleBoard.Board.Level.solution[0]).ToUniTask();
                var x = ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == "XHintButton").transform;
                await Seconds(.5f);
                bool Tilted() => Mathf.Abs(Mathf.DeltaAngle(0f, x.localEulerAngles.z)) > .5f;
                Assert.IsFalse(Tilted(), "not idle yet");
                await WaitFor(Tilted, "the X hint wiggles", 4f);
            }
            finally { tuning.idleNudgeSeconds = idle; }
        });

        [UnityTest]
        public IEnumerator Buttons_ClickSound_FollowsTheSoundSetting() => UniTask.ToCoroutine(async () =>
        {
            await Boot().ToUniTask();
            // PressScale alone (the Button would also navigate): a press is silent, the click sounds.
            var press = ((Component)TopView()).GetComponentsInChildren<PressScale>().Single(p => p.name == "SettingsButton");
            Sfx.LastPlayed = null;
            press.OnPointerDown(new PointerEventData(EventSystem.current));
            press.OnPointerUp(new PointerEventData(EventSystem.current));
            Assert.IsNull(Sfx.LastPlayed, "a press alone (a scroll starting on it) is silent");
            press.OnPointerClick(new PointerEventData(EventSystem.current));
            Assert.AreEqual("sfx_click", Sfx.LastPlayed);
            Sfx.LastPlayed = null;
            Container.Resolve<Game>().Save.sound = false;
            press.OnPointerClick(new PointerEventData(EventSystem.current));
            Assert.IsNull(Sfx.LastPlayed, "muted");
            await Seconds(.1f);
        });

        [UnityTest]
        public IEnumerator Settings_TogglesPersistAcrossReload()
        {
            yield return Boot();
            var names = new[] { "AutoXToggle", "ColorblindToggle", "HapticsToggle", "NotificationsToggle", "SoundToggle" };
            yield return Click("SettingsButton");
            yield return Until(() => TopView() is ISettingsScreenView, "Settings");
            // Defaults: colour-blind off; auto-X, haptics, notifications and sound on. Flip every one.
            var before = names.Select(n => Named<Toggle>(n).isOn).ToArray();
            CollectionAssert.AreEqual(new[] { true, false, true, true, true }, before);
            Assert.IsTrue(((Component)TopView()).GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.name == "Version_Dyn" && t.text == Application.version));
            foreach (var n in names) Named<Toggle>(n).isOn = !before[Array.IndexOf(names, n)];
            var s = SaveStore.Load();
            CollectionAssert.AreEqual(new[] { false, true, false, false, false }, new[] { s.autoX, s.colorblind, s.haptics, s.notifications, s.sound }, "committed");
            yield return Click("BackButton");
            Assert.IsInstanceOf<ILobbyScreenView>(TopView());

            yield return Boot(keepSave: true);
            yield return Click("SettingsButton");
            yield return Until(() => TopView() is ISettingsScreenView, "Settings again");
            CollectionAssert.AreEqual(new[] { false, true, false, false, false }, names.Select(n => Named<Toggle>(n).isOn).ToArray(), "after reload");
            yield return Click("BackButton");
            yield return OpenPuzzle();
            Assert.IsFalse(PuzzleBoard.Board.AutoX, "the Puzzle reads autoX on load");
        }

        [UnityTest]
        public IEnumerator LanguageSwitch_UpdatesStaticAndDynamicLabels()
        {
            yield return Boot();
            localeChanged = true;
            var loc = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales;
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = loc.GetLocale("ko");
            yield return Until(() => LobbyText("CollectionLabel").text.Contains("컬렉션 0/30"), "Korean labels");
            yield return Click("SettingsButton");
            yield return Until(() => TopView() is ISettingsScreenView, "Settings");
            yield return Click("LangEn");
            Assert.AreEqual("en", UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code);
            yield return Until(() => PlayerPrefs.GetString("selected-locale") == "en", "the PlayerPref selector persists the choice", 3f);
            yield return Click("BackButton");
            var play = ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == "PlayButton").GetComponentInChildren<TMPro.TMP_Text>();
            yield return Until(() => play.text == "Start Level 1", "static label in English");
            yield return Until(() => LobbyText("CollectionLabel").text.Contains("Collection 0/30"), "dynamic label in English");
            yield return Click("SettingsButton");
            yield return Until(() => TopView() is ISettingsScreenView, "Settings");
            yield return Click("LangJa");
            yield return Click("BackButton");
            yield return Until(() => play.text == "レベル1 スタート", "Japanese");
        }

        // ---- S25: haptics and notifications ----

        [UnityTest]
        public IEnumerator HapticsToggle_GatesFired()
        {
            yield return Boot();
            var level = Generated(11, 1);
            yield return OpenPuzzle(level);
            var save = Container.Resolve<Game>().Save;
            Haptics.Fired = 0;
            save.haptics = false;
            yield return DoubleTapCell(level.solution[0]);
            yield return PlaceWrongCats(1);
            Assert.AreEqual(0, Haptics.Fired, "off: no tick for a cat, no error for a wrong cat");
            save.haptics = true;
            yield return DoubleTapCell(level.solution[1]);
            Assert.AreEqual(1, Haptics.Fired, "on: a correct cat ticks");
            yield return PlaceWrongCats(2); // the first non-solution cell is already a red X: a no-op, the second costs a heart
            Assert.AreEqual(2, Haptics.Fired, "on: a wrong cat errors");
        }

        // ---- S27: sound ----

        [UnityTest]
        public IEnumerator SoundToggle_GatesSfx()
        {
            yield return Boot(new SaveData { autoX = false }); // the X tap needs a cell auto-X left empty
            var level = Generated(11, 1);
            yield return OpenPuzzle(level);
            var save = Container.Resolve<Game>().Save;
            Sfx.LastPlayed = null;
            save.sound = false;
            yield return DoubleTapCell(level.solution[0]);
            Assert.IsNull(Sfx.LastPlayed, "off: nothing plays");
            save.sound = true;
            yield return DoubleTapCell(level.solution[1]);
            Assert.AreEqual("sfx_place", Sfx.LastPlayed);
            var wrong = Enumerable.Range(0, PuzzleBoard.Board.Grid.Cells).Except(level.solution).Take(2).ToArray();
            yield return TapCell(wrong[0]);
            Assert.AreEqual("sfx_x", Sfx.LastPlayed, "X by tap");
            yield return DoubleTapCell(wrong[1]);
            Assert.AreEqual("sfx_wrong", Sfx.LastPlayed);
            foreach (var cell in level.solution.Skip(2).ToArray()) yield return DoubleTapCell(cell);
            Assert.AreEqual("sfx_clear", Sfx.LastPlayed, "solved");
        }

        [UnityTest]
        public IEnumerator NotificationsToggle_OffSchedulesNothing()
        {
            yield return Boot();
            yield return Click("SettingsButton");
            yield return Until(() => TopView() is ISettingsScreenView, "Settings");
            LocalNotifications.Scheduled = -1;
            Named<Toggle>("NotificationsToggle").isOn = false;
            Assert.AreEqual(0, LocalNotifications.Scheduled, "off");
            Named<Toggle>("NotificationsToggle").isOn = true;
            Assert.Greater(LocalNotifications.Scheduled, 0, "on");
        }

        // Idle loops, the start-button pulse and a held button move while shown; hiding a view mid-motion leaves every one at rest
        // (scale 1, no rotation), and a pooled popup closed mid-entrance opens from rest next time.
        [UnityTest]
        public IEnumerator Motion_MovesWhileShown_RestsWhenHidden()
        {
            yield return Boot(new SaveData { nextLevel = 300 }); // Daily unlocked: its red dot shows
            var lobby = (Component)TopView();
            var play = lobby.GetComponentsInChildren<Button>().Single(b => b.name == "PlayButton").transform;
            var mascot = play.Find("Mascot");
            yield return Until(() => play.localScale.x > 1.005f && mascot.localScale != Vector3.one, "pulse and breathing");
            var shop = lobby.GetComponentsInChildren<Button>().Single(b => b.name == "ShopButton").transform;
            ExecuteEvents.Execute(shop.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);
            yield return Until(() => shop.localScale.x < .95f, "pressed");
            var moving = lobby.GetComponentsInChildren<IdleMotion>().Select(m => m.transform)
                .Concat(lobby.GetComponentsInChildren<PressScale>().Select(p => p.transform)).ToArray();
            Assert.That(moving.Any(t => t.name == "Dot"));

            yield return Navigator.PushAsync<ISettingsScreenView>().ToCoroutine(); // hides the Lobby mid-motion
            Assert.IsFalse(lobby.gameObject.activeSelf);
            foreach (var t in moving)
            {
                Assert.AreEqual(Vector3.one, t.localScale, t.name);
                Assert.AreEqual(Quaternion.identity, t.localRotation, t.name);
            }

            Navigator.ShowPopupAsync<IMessagePopupView, MessageArgs, MessageChoice>(new MessageArgs
            {
                TitleKey = "msg_thinknone_title", BodyKey = "msg_thinknone_body", Icon = Container.Resolve<Game>().Config.mascotThink,
            }).Forget();
            yield return Until(() => TopView() is IMessagePopupView, "message");
            var popup = (Component)TopView();
            var icon = popup.GetComponentInChildren<IdleMotion>().transform;
            var panel = popup.transform.Find("Safe/Panel");
            Assert.AreNotEqual(Vector3.one, icon.localScale, "the icon pops in");
            Assert.AreNotEqual(Vector3.one, panel.localScale, "the panel grows in");
            yield return Navigator.BackAsync().ToCoroutine();
            Assert.IsFalse(popup.gameObject.activeSelf, "pooled");
            Assert.AreEqual(Vector3.one, icon.localScale);
            Assert.AreEqual(Vector3.one, panel.localScale);
        }

        // A new X scales in from 0.6, a placed cat pops, a wrong cat shakes its cell; all of them end at rest.
        [UnityTest]
        public IEnumerator Board_MarkAnimations_SettleAtRest()
        {
            yield return Boot();
            yield return OpenPuzzle();
            var view = PuzzleBoard;
            var board = view.Board;
            var x = Enumerable.Range(0, board.Grid.Cells).First(c => !board.Level.solution.Contains(c));
            PointerDown(x);
            yield return null;
            PointerUp(x);
            Assert.AreEqual(Mark.X, board.Marks[x]);
            Assert.AreEqual(.6f, view.MarkImage(x).transform.localScale.x, 1e-4f, "the X starts small");
            var cat = board.Level.solution[0];
            yield return new WaitForSecondsRealtime(.4f);
            yield return DoubleTapCell(cat);
            Assert.AreEqual(Mark.Cat, board.Marks[cat]);
            var catMark = view.MarkImage(cat).transform;
            yield return Until(() => catMark.localScale != Vector3.one, "the cat pops", .3f);
            var wrong = Enumerable.Range(0, board.Grid.Cells).First(c => board.Marks[c] == Mark.Empty && !board.Level.solution.Contains(c));
            yield return DoubleTapCell(wrong);
            Assert.AreEqual(Mark.WrongX, board.Marks[wrong]);
            var wrongFill = view.Fill(wrong).rectTransform;
            yield return Until(() => wrongFill.anchoredPosition != Vector2.zero, "the wrong cell shakes", .4f);

            yield return new WaitForSecondsRealtime(.8f);
            foreach (var cell in new[] { x, cat, wrong }) Assert.AreEqual(Vector3.one, view.MarkImage(cell).transform.localScale, $"mark {cell}");
            Assert.Less(wrongFill.anchoredPosition.magnitude, 1e-3f, "the cell is back in place");
        }
    }

    /// <summary>Shared by FlowTests and CaptureTests: boots Main with an isolated save and a fixed clock.</summary>
    public abstract class FlowTestBase
    {
        public static readonly DateTime Today = new DateTime(2026, 3, 2, 9, 0, 0);

        protected IObjectResolver Container;
        protected Navigator Navigator;
        protected UILayers Layers;

        [TearDown]
        public void ResetSeams()
        {
            SaveStore.Path = null;
            Game.Clock = () => DateTime.Now;
            BoardView.DpiOverride = 0f;
            IdleMotion.Still = false;
            Haptics.Fired = 0;
            LocalNotifications.Scheduled = 0;
            Sfx.LastPlayed = null;
            lastClick.Clear();
        }

        /// <summary>
        /// Points SaveStore at a temp file, writes <paramref name="save"/> (default: a returning player, always with
        /// <c>tutorialDone = true</c>) unless <paramref name="firstRun"/> (no file: the tutorial runs), pins Game.Clock to <see cref="Today"/>, loads Main, resolves the container
        /// and waits for the first screen. <paramref name="keepSave"/> reboots on the save file as it is (a relaunch).
        /// </summary>
        protected IEnumerator Boot(SaveData save = null, bool firstRun = false, bool keepSave = false)
        {
            SaveStore.Path = Path.Combine(Application.temporaryCachePath, "flowtests-save.json");
            // Also the .bak/.tmp: Load falls back to a previous test's .bak when the file is missing (first run).
            if (!keepSave)
                foreach (var f in new[] { SaveStore.Path, SaveStore.Path + ".bak", SaveStore.Path + ".tmp" })
                    if (File.Exists(f)) File.Delete(f);
            if (!firstRun && !keepSave)
            {
                save = save ?? new SaveData();
                save.tutorialDone = true; // returning player: Boot must not open the first-run tutorial
                SaveStore.Save(save);
            }
            Game.Clock = () => Today;

            yield return SceneManager.LoadSceneAsync("Main");
            Container = Object.FindAnyObjectByType<GameScope>().Container;
            Navigator = Container.Resolve<Navigator>();
            Layers = Container.Resolve<UILayers>();
            yield return Until(() => Navigator.ScreenCount > 0, "first screen");
        }

        /// <summary>The topmost active view: the last active child of PopupLayer, else of ScreenLayer.</summary>
        protected IView TopView()
        {
            foreach (var layer in new[] { Layers.Popups, Layers.Screens })
                for (var i = layer.childCount - 1; i >= 0; i--)
                    if (layer.GetChild(i).gameObject.activeSelf) return layer.GetChild(i).GetComponent<IView>();
            return null;
        }

        readonly Dictionary<Button, float> lastClick = new Dictionary<Button, float>();

        /// <summary>Clicks the active button named <paramref name="name"/> in the top view, first waiting until 0.5 s have passed
        /// since the previous click on the same button (presenters ThrottleFirst clicks by 0.4 s).</summary>
        protected IEnumerator Click(string name)
        {
            var button = ((Component)TopView()).GetComponentsInChildren<Button>().Single(b => b.name == name);
            if (lastClick.TryGetValue(button, out var last) && last + 0.5f > Time.realtimeSinceStartup)
                yield return new WaitForSecondsRealtime(last + 0.5f - Time.realtimeSinceStartup);
            lastClick[button] = Time.realtimeSinceStartup;
            button.onClick.Invoke();
            yield return null;
        }

        /// <summary>Opens the puzzle screen on <paramref name="level"/> (default: main level 1) and waits a frame for layout.</summary>
        protected IEnumerator OpenPuzzle(Level level = null)
        {
            Container.Resolve<Game>().Play = new PlayRequest(GameMode.Main, 1, level);
            yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
            yield return new WaitForSecondsRealtime(.25f); // the 0.2 s slide-in moves the board under the pointer
            yield return null;
        }

        protected BoardView PuzzleBoard => ((IPuzzleScreenView)TopView()).Board;

        /// <summary>Screen point of a cell's centre as drawn now (zoom included), via the canvas camera.</summary>
        protected Vector2 CellScreenPoint(int cell)
        {
            var board = PuzzleBoard;
            var rt = board.Fill(cell).rectTransform;
            return RectTransformUtility.WorldToScreenPoint(board.WorldCamera, rt.TransformPoint(rt.rect.center));
        }

        // Board pointer events go straight to the BoardView with ExecuteEvents, like uGUI after bubbling from a cell Image.
        protected void PointerDown(int cell, int pointerId = 0) => SendPointer(cell, pointerId, false, ExecuteEvents.pointerDownHandler);
        protected void PointerDrag(int cell, int pointerId = 0) => SendPointer(cell, pointerId, true, ExecuteEvents.dragHandler);
        protected void PointerUp(int cell, int pointerId = 0) => SendPointer(cell, pointerId, false, ExecuteEvents.pointerUpHandler);

        protected void Scroll(int cell, float delta) =>
            ExecuteEvents.Execute(PuzzleBoard.gameObject, new PointerEventData(EventSystem.current) { position = CellScreenPoint(cell), scrollDelta = new Vector2(0f, delta) }, ExecuteEvents.scrollHandler);

        void SendPointer<T>(int cell, int pointerId, bool dragging, ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler =>
            ExecuteEvents.Execute(PuzzleBoard.gameObject, new PointerEventData(EventSystem.current) { pointerId = pointerId, position = CellScreenPoint(cell), dragging = dragging }, handler);

        /// <summary>Down and up on a cell, a frame apart. Two TapCells on one cell within 0.3 s make a double tap.</summary>
        protected IEnumerator TapCell(int cell, int pointerId = 0)
        {
            PointerDown(cell, pointerId);
            yield return null;
            PointerUp(cell, pointerId);
            yield return null;
        }

        protected IEnumerator DoubleTapCell(int cell)
        {
            yield return TapCell(cell);
            yield return TapCell(cell);
        }

        /// <summary>Double-taps cats onto the first <paramref name="count"/> solution cells (default all: solves the puzzle).</summary>
        protected IEnumerator PlaceCats(int count = int.MaxValue)
        {
            foreach (var cell in PuzzleBoard.Board.Level.solution.Take(count).ToArray()) yield return DoubleTapCell(cell);
        }

        /// <summary>Double-taps cats onto <paramref name="count"/> non-solution cells (each costs a heart).</summary>
        protected IEnumerator PlaceWrongCats(int count)
        {
            var board = PuzzleBoard.Board;
            foreach (var cell in Enumerable.Range(0, board.Grid.Cells).Except(board.Level.solution).Take(count).ToArray()) yield return DoubleTapCell(cell);
        }

        /// <summary>Presses the first cell, drags through the rest a frame apart and releases on the last.</summary>
        protected IEnumerator DragCells(params int[] cells)
        {
            PointerDown(cells[0]);
            foreach (var cell in cells.Skip(1))
            {
                yield return null;
                PointerDrag(cell);
            }
            yield return null;
            PointerUp(cells[cells.Length - 1]);
            yield return null;
        }

        protected static IEnumerator Until(Func<bool> condition, string what, float timeout = 10f)
        {
            var end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out waiting for {what}");
                yield return null;
            }
        }

        // UniTask counterparts for the UniTask-style tests (no coroutines in new tests).
        protected static UniTask Seconds(float s) => UniTask.Delay(TimeSpan.FromSeconds(s), DelayType.Realtime);

        protected static async UniTask WaitFor(Func<bool> condition, string what, float timeout = 10f)
        {
            using var cts = new System.Threading.CancellationTokenSource(); // a timeout also stops the polling
            try { await UniTask.WaitUntil(condition, cancellationToken: cts.Token).Timeout(TimeSpan.FromSeconds(timeout), DelayType.Realtime, taskCancellationTokenSource: cts); }
            catch (TimeoutException) { Assert.Fail($"Timed out waiting for {what}"); }
        }
    }
}
