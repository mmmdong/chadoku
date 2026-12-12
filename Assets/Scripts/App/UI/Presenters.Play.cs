using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Nyangjari.Core;
using R3;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Nyangjari.App
{
    public sealed class PuzzleScreenPresenter : GamePresenter
    {
        readonly IPuzzleScreenView view;
        readonly Game game;
        readonly Navigator navigator;
        readonly IRewardGate gate;
        Board board;
        bool hard;
        bool guided; // tutorial steps 1-3: tools and undo are off, only the step's cells react
        double lastInput; // realtime of the last board move or tool tap: the idle nudge counts from it
        int playDate; // the day the level was loaded: an event level started before the weekly rollover still credits its own week
        double started;
        bool halfToast; // "절반 왔어요!" shown for this attempt
        int hintsUsed;  // this attempt's hints, for the Result grade

        public PuzzleScreenPresenter(IPuzzleScreenView view, Game game, Navigator navigator, IRewardGate gate)
        {
            this.view = view;
            this.game = game;
            this.navigator = navigator;
            this.gate = gate;
        }

        public override void Initialize()
        {
            Load();
            OnClick(view.BackClicked, _ => navigator.PopAsync(Ct).Forget());
            Disposables.Add(view.Board.Moved.Subscribe(OnMove));
            OnClick(view.UndoClicked, _ =>
            {
                if (board.Status == BoardStatus.Playing && !guided) OnMove(board.Undo());
            });
            OnClick(view.ClearXClicked, _ =>
            {
                if (board.Status == BoardStatus.Playing && !guided) OnMove(board.ClearX());
            });
            OnClick(view.XHintClicked, _ => XHintAsync().Forget());
            OnClick(view.CatHintClicked, _ => CatHintAsync().Forget());
            OnClick(view.ThinkClicked, _ => ThinkAsync().Forget());
            Disposables.Add(Observable.Merge(view.UndoClicked, view.ClearXClicked, view.XHintClicked, view.CatHintClicked, view.ThinkClicked)
                .Subscribe(_ => lastInput = Time.realtimeSinceStartupAsDouble)); // board moves count in OnMove
            Disposables.Add(Observable.Interval(TimeSpan.FromSeconds(1)).Subscribe(_ => NudgeIfIdle()));
        }

        bool InTutorial => game.Play.Mode == GameMode.Tutorial;

        // After idleNudgeSeconds without a move or tool tap, wiggles the first hint in stock that would help (X, Think, Cat), then
        // again after each further idle stretch. Popups, end states and the tutorial (it has its paw) hold the count at zero.
        void NudgeIfIdle()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            if (navigator.PopupCount > 0 || board.Status != BoardStatus.Playing || InTutorial)
            {
                lastInput = now;
                return;
            }
            if (now - lastInput < game.Config.tuning.idleNudgeSeconds) return;
            lastInput = now;
            var save = game.Save;
            var xLeft = FreeHints.Remaining(save, Meta.ToInt(Game.Clock()), game.Config.tuning) + save.xHintStock;
            var kind = Hints.Nudge(board, AllowT6, xLeft, save.thinkHintStock, save.catHintStock);
            if (kind != null) view.Nudge(kind.Value);
        }

        // Every board change is written at once (without Changed: nothing on screen shows it), so a closed or killed app resumes here.
        void SaveResume()
        {
            if (InTutorial || string.IsNullOrEmpty(board.Level.id)) return;
            Resumes.Put(game.Save, new Resume
            {
                level = board.Level.id, marks = board.MarksText, hearts = board.Hearts, mistakes = board.Mistakes,
                seconds = (int)(Time.realtimeSinceStartupAsDouble - started), hints = hintsUsed,
            });
            SaveStore.Save(game.Save);
        }

        // The lesson (Tutorial.Level), for players from 5 years old. Each step: the mascot tells the rule (top bubble), the bottom bubble
        // says what to do, the screen goes dark except the cells the rule is about, the paw shows the move on the cells to touch and only
        // those react. Done: the dim lifts, the mascot praises and says why, and after PraiseSeconds the next step starts by itself.
        // Then the board is the player's; solving it ends in ClearAsync.
        const float PraiseSeconds = 2.5f;

        async UniTaskVoid TutorialAsync()
        {
            var cat = Tutorial.FirstCat;
            var steps = new[]
            {
                (key: "tut1", lit: new[] { cat }, gesture: PawGesture.DoubleTap, cells: new[] { cat }, goal: Mark.Cat),
                ("tut2", Tutorial.LineCells.Append(cat).ToArray(), PawGesture.Tap, Tutorial.LineCells, Mark.X),
                ("tut3", board.Grid.Neighbours(cat).Append(cat).ToArray(), PawGesture.Drag, Tutorial.TouchCells, Mark.X),
            };
            guided = true;
            await UniTask.Yield(Ct); // the board is laid out
            for (var i = 0; i < steps.Length; i++)
            {
                var (key, lit, gesture, cells, goal) = steps[i];
                view.SetTutorialStep(i + 1, steps.Length + 1);
                view.Say(game.Config.mascotThink, key + "_rule", key + "_do");
                view.Spotlight(lit);
                view.Board.Only = cells;
                view.Board.TapsOnly = goal == Mark.X;
                for (int[] left; (left = cells.Where(c => board.Marks[c] != goal).ToArray()).Length > 0;)
                {
                    view.Board.Highlight(left);
                    view.Point(gesture == PawGesture.Drag ? cells : new[] { left[0] }, gesture);
                    await view.Board.Moved.FirstAsync(Ct);
                }
                view.Point(null, gesture);
                view.Board.ClearHighlight();
                view.Board.Only = Array.Empty<int>(); // nothing reacts while the praise is read (a double tap would take the first cat back)
                view.Spotlight(null);
                view.Board.Wave(cells, cells[0]);
                view.Say(game.Config.mascotCheer, key + "_good", null);
                await UniTask.Delay(TimeSpan.FromSeconds(PraiseSeconds), DelayType.Realtime, cancellationToken: Ct);
            }
            view.Board.Only = null;
            view.Board.TapsOnly = false;
            view.SetTutorialStep(steps.Length + 1, steps.Length + 1);
            view.Say(game.Config.mascotThink, "tut4_rule", null);
            view.ShowTools(true); // the item step: the tools appear (hints are free here) and the think hint wiggles
            board.AutoX = game.Save.autoX;
            guided = false;
            view.Nudge(HintKind.Think);
        }

        // T6 only where the level allows it: two-cat levels and main level 151+.
        bool AllowT6 => board.Grid.K == 2 || (game.Play.Mode == GameMode.Main && game.Play.Index >= 151);

        void RefreshHints()
        {
            if (InTutorial)
            {
                view.HideHintBadges(); // the lesson's hints are free: no counts, no ad icon
                return;
            }
            var save = game.Save;
            view.SetHintBadges(FreeHints.Remaining(save, Meta.ToInt(Game.Clock()), game.Config.tuning) + save.xHintStock, save.catHintStock, save.thinkHintStock);
        }

        UniTask<MessageChoice> AskAsync(MessageArgs message) =>
            navigator.ShowPopupAsync<IMessagePopupView, MessageArgs, MessageChoice>(message, Ct);

        // Cat/think hint: a stocked one is used at once; with none left the paid confirm buys one use.
        // True once the stock, the reward gate or the coins paid for it.
        async UniTask<bool> PayAsync(HintKind kind, string titleKey, string bodyKey, int cost)
        {
            if (InTutorial || HintStock.TryUse(game.Save, kind)) return true; // the lesson's hints are free
            var choice = await AskAsync(new MessageArgs
            {
                TitleKey = titleKey, BodyKey = bodyKey,
                CoinCost = cost, CanAfford = game.Save.coins >= cost, ShowReward = true,
            });
            return choice == MessageChoice.Reward || choice == MessageChoice.Coins && Wallet.TrySpend(game.Save, cost);
        }

        // Order of X hint sources: today's free ones, shop stock, then the reward gate. Nothing provable = nothing consumed.
        async UniTaskVoid XHintAsync()
        {
            if (board.Status != BoardStatus.Playing || guided) return;
            var cells = Hints.XHint(board, AllowT6, out var dropped);
            if (dropped) Debug.LogError("X hint dropped a solution cell: solver bug");
            if (cells.Count == 0)
            {
                await AskAsync(new MessageArgs { TitleKey = "msg_xnone_title", BodyKey = "msg_xnone_body", Icon = game.Config.mascotThink });
                return;
            }
            if (!InTutorial && !FreeHints.TryConsume(game.Save, Meta.ToInt(Game.Clock()), game.Config.tuning)
                && !await gate.ShowAsync(RewardPlacement.Hint, Ct)) return;
            hintsUsed++;
            OnMove(board.DragX(cells));
            game.Commit();
            RefreshHints();
        }

        async UniTaskVoid CatHintAsync()
        {
            if (board.Status != BoardStatus.Playing || guided) return;
            var cell = Hints.CatHint(board);
            if (cell < 0 || !await PayAsync(HintKind.Cat, "msg_cat_title", "msg_cat_body", game.Config.tuning.catHintCost)) return;
            hintsUsed++; // before the move: the hinted cat may solve the board
            OnMove(board.DoubleTap(cell));
            game.Commit();
            RefreshHints();
        }

        async UniTaskVoid ThinkAsync()
        {
            if (board.Status != BoardStatus.Playing || guided) return;
            var step = Hints.Think(board, AllowT6);
            if (step == null)
            {
                await AskAsync(new MessageArgs { TitleKey = "msg_thinknone_title", BodyKey = "msg_thinknone_body", Icon = game.Config.mascotThink });
                return;
            }
            if (!await PayAsync(HintKind.Think, "msg_think_title", "msg_think_body", game.Config.tuning.thinkHintCost)) return;
            hintsUsed++;
            view.Board.Highlight(step.Highlight);
            // The UI table is preloaded, so the unit names resolve synchronously.
            var (key, args) = Hints.Reason(step, board.Grid, k => LocalizationSettings.StringDatabase.GetLocalizedString("UI", k),
                game.Save.colorblind ? "color_c" : "color_n");
            view.SetThinkBanner(key, args);
            game.Commit();
            SaveResume(); // the hint counts for the grade even if the level is left before the next move
            RefreshHints();
        }

        /// <summary>Plays <c>game.Play</c> on this screen: on open, and in place for "Next".</summary>
        void Load()
        {
            var play = game.Play;
            playDate = Meta.ToInt(Game.Clock());
            var level = play.Level ?? play.Mode switch
            {
                GameMode.Tutorial => Tutorial.Level(),
                GameMode.Daily => game.DailyPack.levels[Daily.Index(play.Index)],
                GameMode.Event => game.EventsPack.levels[WeeklyEvent.Index(playDate) * WeeklyEvent.LevelCount + play.Index - 1],
                GameMode.TwoCat => game.TwoCatPack.levels[play.Index - 1],
                _ => game.MainPack.levels[play.Index - 1],
            };
            // The lesson can't be lost and starts with hand-placed X's: no hearts to run out of, auto-X only once it lets go.
            board = new Board(level, InTutorial ? 99 : game.Config.tuning.maxHearts) { AutoX = !InTutorial && game.Save.autoX };
            hard = level.tier == 2; // the main sawtooth's ×10 slots (G1); other packs are all tier 0
            var resume = InTutorial ? null : Resumes.Find(game.Save, level.id);
            if (resume != null && !board.Restore(resume.marks, resume.hearts, resume.mistakes))
            {
                Resumes.Drop(game.Save, level.id); // not this puzzle any more (a regenerated pack): start fresh
                resume = null;
            }

            RenderBoard();
            if (resume != null) // the clock and the grade go on from where the level was left
            {
                started -= resume.seconds;
                hintsUsed = resume.hints;
            }
            var (titleKey, titleArgs) = PlayTitle(play);
            view.SetLevel(titleKey, titleArgs, hard);
            view.SetSize(level.size, level.k);
            view.SetTutorialMode(InTutorial);
            RefreshHints();
            RefreshHud();
            lastInput = Time.realtimeSinceStartupAsDouble;
            if (play.Mode == GameMode.Main && game.Save.winStreak >= 2)
                view.ShowToast(game.Config.icons.stamp, "toast_streak", game.Save.winStreak); // the paw stamp
            if (InTutorial) TutorialAsync().Forget();
            else if (board.Status == BoardStatus.Failed) FailAsync().Forget(); // left on the fail popup: it comes back
        }

        // Daily is titled by its date (yyyymmdd), the other modes by level number.
        static (string, object[]) PlayTitle(PlayRequest play)
        {
            switch (play.Mode)
            {
                case GameMode.Daily: return ("puzzle_daily", new object[] { play.Index / 100 % 100, play.Index % 100 });
                case GameMode.Event: return ("puzzle_event", new object[] { play.Index });
                case GameMode.TwoCat: return ("puzzle_twocat", new object[] { play.Index });
                case GameMode.Tutorial: return ("puzzle_tutorial", Array.Empty<object>());
                default: return ("puzzle_level", new object[] { play.Index });
            }
        }

        /// <summary>The level "다음" plays after <paramref name="play"/>, or null (Daily; the end of a list).</summary>
        PlayRequest NextPlay(PlayRequest play)
        {
            switch (play.Mode)
            {
                case GameMode.Main:
                    return play.Index < game.MainPack.levels.Count ? new PlayRequest(GameMode.Main, play.Index + 1) : null;
                case GameMode.TwoCat:
                    return play.Index < game.TwoCatPack.levels.Count ? new PlayRequest(GameMode.TwoCat, play.Index + 1) : null;
                case GameMode.Event:
                    // The lowest level not cleared yet (levels unlock in order).
                    for (var n = 1; n <= WeeklyEvent.LevelCount; n++)
                        if (!game.Save.eventCleared.Contains(n)) return new PlayRequest(GameMode.Event, n);
                    return null;
                default:
                    return null;
            }
        }

        void RenderBoard()
        {
            var config = game.Config;
            var palette = game.Save.colorblind ? config.paletteCvd : config.paletteNormal;
            var cat = config.catSprites[Math.Max(0, game.Save.selectedSkin)];
            view.Board.Render(board, palette, config.icons.xMark, cat);
            view.SetRegions(palette.Take(board.Grid.Units.Length - 2 * board.Grid.N).ToArray(), cat);
            view.SetThinkBanner(null);
            started = Time.realtimeSinceStartupAsDouble;
            halfToast = board.Marks.Count(m => m == Mark.Cat) * 2 >= board.Grid.N * board.Grid.K; // a resumed board may be past it
            hintsUsed = 0;
        }

        /// <summary>Every MoveResult lands here: board input, undo and hints.</summary>
        void OnMove(MoveResult r)
        {
            view.Board.RefreshCells(r.Changed);
            view.Board.ClearHighlight(); // a Think hint lasts until the next move
            view.SetThinkBanner(null);
            var save = game.Save;
            var config = game.Config;
            if (r.HeartLost)
            {
                Haptics.Error(save.haptics);
                Sfx.Play(config.sfxWrong, save.sound);
                var wrong = r.Changed.First(c => board.Marks[c] == Mark.WrongX);
                view.Board.Flash(wrong);
                // Point at the rule the cat breaks against the cats already placed; if none, it just isn't the solution.
                var (rule, cats) = Rules.Conflict(board.Grid, board.Marks, wrong);
                if (rule == Rule.None) view.ShowToast(config.mascotThink, "toast_wrong");
                else
                {
                    foreach (var cat in cats) view.Board.Flash(cat, conflict: true);
                    view.ShakeRule(rule);
                }
            }
            else if (r.Changed.Any(c => board.Marks[c] == Mark.Cat))
            {
                Haptics.Tick(save.haptics);
                Sfx.Play(r.Solved ? config.sfxClear : config.sfxPlace, save.sound);
            }
            else if (r.Changed.Any(c => board.Marks[c] == Mark.X)) Sfx.Play(config.sfxX, save.sound); // tap, drag commit, hint, redo
            if (!r.Solved) // the clear celebration covers the whole board
            {
                var g = board.Grid;
                if (r.Completed.Count > 0)
                {
                    view.Board.Wave(r.Completed.SelectMany(u => g.Units[u]).Distinct(), r.Changed[0]);
                    var unit = r.Completed.Max(); // one "완성!" per move (auto-X completes a cat's row, column and region at once): region, else column, else row
                    view.FloatClear(g.Units[unit], unit >= 2 * g.N);
                }
                if (!halfToast && board.Marks.Count(m => m == Mark.Cat) * 2 >= g.N * g.K)
                {
                    halfToast = true;
                    view.ShowToast(config.mascotCheer, "toast_half");
                }
            }
            RefreshHud();
            lastInput = Time.realtimeSinceStartupAsDouble;
            if (r.Changed.Count > 0 && !r.Solved) SaveResume();
            // End states are the only popups that open without a tool tap (U1).
            if (r.Solved) ClearAsync().Forget();
            else if (r.Failed) FailAsync().Forget();
        }

        async UniTaskVoid ClearAsync()
        {
            var play = game.Play;
            var save = game.Save;
            var tuning = game.Config.tuning;
            if (InTutorial)
            {
                await FinishTutorialAsync();
                return;
            }
            // Saved before the celebration: leaving during it keeps the progress. Daily (stamp) and event levels pay once;
            // only main levels move nextLevel and earn boxes, and a replayed one earns no second box.
            int coins;
            var eventDone = false;
            var eventCat = WeeklyEvent.FirstLimitedCat + WeeklyEvent.Index(playDate);
            var eventCatNew = !save.ownedCats.Contains(eventCat);
            switch (play.Mode)
            {
                case GameMode.Daily:
                    coins = Daily.Complete(save, play.Index, tuning);
                    break;
                case GameMode.Event:
                    var wasDone = save.eventCompleted && save.eventWeek == WeeklyEvent.WeekId(playDate);
                    coins = WeeklyEvent.ClearLevel(save, playDate, play.Index, tuning);
                    eventDone = !wasDone && save.eventCompleted;
                    break;
                default:
                    coins = Rewards.ClearCoins(tuning, board.Level.size, hard, play.Mode == GameMode.TwoCat);
                    Wallet.Add(save, coins);
                    break;
            }
            if (play.Mode == GameMode.Main) WinStreak.Win(save);
            var boxesBefore = save.boxesPending;
            if (play.Mode == GameMode.Main && play.Index >= save.nextLevel)
            {
                save.nextLevel = play.Index + 1;
                CatBox.Earn(save, play.Index, tuning);
            }
            var earnedBox = save.boxesPending > boxesBefore;
            if (play.Mode == GameMode.TwoCat && play.Index >= save.twoCatNextLevel) save.twoCatNextLevel = play.Index + 1;
            Resumes.Drop(save, board.Level.id);
            game.Commit();
            var clear = new ClearResult
            {
                Mode = play.Mode,
                TitleKey = play.Mode == GameMode.Main ? "result_title" : "result_" + play.Mode.ToString().ToLowerInvariant(),
                TitleArgs = PlayTitle(play).Item2,
                HasNext = NextPlay(play) != null,
                Coins = coins,
                Seconds = (int)(Time.realtimeSinceStartupAsDouble - started),
                Mistakes = board.Mistakes,
                Hints = hintsUsed,
            };

            // The sweep lasts clearDelay. Ct is cancelled when Back pops this screen (Navigator disposes the scope), so no Result over the Lobby.
            var celebration = view.Board.Celebrate(game.Config.clearDelay);
            await UniTask.WaitWhile(() => celebration.IsActive(), cancellationToken: Ct);
            view.ClearFloats();
            var choice = await navigator.ShowPopupAsync<IResultPopupView, ClearResult, ResultChoice>(clear, Ct);
            // A box earned by this clear comes right after the Result, whatever was picked; "later" keeps it pending.
            if (earnedBox) await navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>(Ct);
            if (eventDone) await RevealEventAsync(eventCat, eventCatNew);
            var next = choice == ResultChoice.Next && clear.HasNext ? NextPlay(play) : null;
            if (next != null)
            {
                game.Play = next;
                Load();
            }
            else await navigator.PopAsync(Ct);
        }

        // The solved lesson: done for good, then the first real level (first run) or back to where it was opened (Settings).
        async UniTask FinishTutorialAsync()
        {
            var firstRun = !game.Save.tutorialDone;
            game.Save.tutorialDone = true;
            game.Commit();
            view.Say(null, null, null);
            var celebration = view.Board.Celebrate(game.Config.clearDelay);
            await UniTask.WaitWhile(() => celebration.IsActive(), cancellationToken: Ct);
            view.ClearFloats();
            await AskAsync(new MessageArgs { TitleKey = "tut_done_title", BodyKey = "tut_done_body", Icon = game.Config.mascotCheer });
            if (!firstRun)
            {
                await navigator.PopAsync(Ct);
                return;
            }
            game.Play = new PlayRequest(GameMode.Main, 1);
            Load();
        }

        // The limited cat (or its coin value when already owned) for finishing the week.
        async UniTask RevealEventAsync(int cat, bool isNew)
        {
            var coins = game.Config.tuning.eventCompleteCoins;
            await AskAsync(new MessageArgs
            {
                TitleKey = "event_done_title",
                BodyKey = isNew ? "event_done_cat" : "event_done_coins",
                // The UI table is preloaded, so the cat's name resolves synchronously.
                Args = isNew ? new object[] { LocalizationSettings.StringDatabase.GetLocalizedString("UI", $"cat_{cat:00}") } : new object[] { coins },
                Icon = isNew ? game.Config.catSprites[cat] : game.Config.icons.coin,
            });
        }

        async UniTaskVoid FailAsync()
        {
            if (game.Play.Mode == GameMode.Main && game.Save.winStreak > 0)
            {
                game.Save.winStreak = 0; // the fail popup ends the streak, whatever is picked
                game.Commit();
            }
            view.ClearFloats();
            if (await navigator.ShowPopupAsync<IFailPopupView, Board, FailChoice>(board, Ct) == FailChoice.Restart)
            {
                board.Restart();
                RenderBoard();
            }
            else board.Revive();
            RefreshHud();
            SaveResume(); // the fresh board or the revive heart: leaving now won't bring this popup back
        }

        void RefreshHud()
        {
            view.SetHearts(board.Hearts);
            view.SetClearX(board.Marks.Contains(Mark.X));
            var g = board.Grid;
            for (var region = 0; region < g.Units.Length - 2 * g.N; region++)
                view.SetRegionFull(region, g.Units[2 * g.N + region].Count(c => board.Marks[c] == Mark.Cat) == g.K);
        }
    }

    /// <summary>Coins, time, mistakes, box progress. The 2× bonus is granted here (gate, then commit); the popup stays open.</summary>
    public sealed class ResultPopupPresenter : GamePresenter
    {
        readonly IResultPopupView view;
        readonly ClearResult clear;
        readonly PopupResult<ResultChoice> result;
        readonly Game game;
        readonly IRewardGate gate;

        public ResultPopupPresenter(IResultPopupView view, ClearResult clear, PopupResult<ResultChoice> result, Game game, IRewardGate gate)
        {
            this.view = view;
            this.clear = clear;
            this.result = result;
            this.game = game;
            this.gate = gate;
        }

        public override void Initialize()
        {
            var every = game.Config.tuning.boxEveryLevels;
            var left = every - (game.Save.nextLevel - 1) % every; // main levels cleared = nextLevel - 1
            var main = clear.Mode == GameMode.Main;
            view.SetTitle(clear.TitleKey, clear.TitleArgs);
            var grade = "grade_" + Grade.Of(clear.Mistakes, clear.Hints).ToString().ToLowerInvariant();
            view.SetGrade(grade, grade + "_line");
            view.SetMode(main, clear.HasNext, main ? null : "result_back_" + clear.Mode.ToString().ToLowerInvariant());
            var skin = Math.Max(0, game.Save.selectedSkin);
            view.SetCat(skin == 0 ? game.Config.mascotCheer : game.Config.catSprites[skin]); // skin 0 is the mascot: show its cheer pose
            view.SetCoins(clear.Coins);
            view.SetStats($"{clear.Seconds / 60:00}:{clear.Seconds % 60:00}", clear.Mistakes);
            view.SetDoubleAvailable(true);
            view.SetBox(left, 1f - (float)left / every);
            OnClick(view.DoubleClicked, _ => DoubleAsync().Forget());
            OnClick(view.NextClicked, _ => result.Complete(ResultChoice.Next));
            OnClick(view.LobbyClicked, _ => result.Complete(ResultChoice.Lobby));
        }

        async UniTaskVoid DoubleAsync()
        {
            view.SetDoubleAvailable(false); // one bonus per clear
            if (!await gate.ShowAsync(RewardPlacement.Double, Ct))
            {
                view.SetDoubleAvailable(true);
                return;
            }
            var doubled = Rewards.Doubled(clear.Coins);
            Wallet.Add(game.Save, doubled - clear.Coins);
            game.Commit();
            view.SetCoins(doubled);
        }
    }

    /// <summary>Generic message: title + body, optional coin button (blue), reward ▶ (orange, gate here, then Reward), Cancel/OK.</summary>
    public sealed class MessagePopupPresenter : GamePresenter
    {
        readonly IMessagePopupView view;
        readonly MessageArgs message;
        readonly PopupResult<MessageChoice> result;
        readonly IRewardGate gate;

        public MessagePopupPresenter(IMessagePopupView view, MessageArgs message, PopupResult<MessageChoice> result, IRewardGate gate)
        {
            this.view = view;
            this.message = message;
            this.result = result;
            this.gate = gate;
        }

        public override void Initialize()
        {
            view.Show(message);
            OnClick(view.CoinsClicked, _ => result.Complete(MessageChoice.Coins));
            OnClick(view.RewardClicked, _ => RewardAsync().Forget());
            OnClick(view.CancelClicked, _ => result.Complete(message.CoinCost > 0 || message.ShowReward ? MessageChoice.Cancel : MessageChoice.Ok));
        }

        async UniTaskVoid RewardAsync()
        {
            if (await gate.ShowAsync(RewardPlacement.Hint, Ct)) result.Complete(MessageChoice.Reward);
        }
    }

    /// <summary>Revive (gate) or pay reviveCost coins to continue with 1 heart, or restart.</summary>
    public sealed class FailPopupPresenter : GamePresenter
    {
        readonly IFailPopupView view;
        readonly Board board;
        readonly PopupResult<FailChoice> result;
        readonly Game game;
        readonly IRewardGate gate;

        public FailPopupPresenter(IFailPopupView view, Board board, PopupResult<FailChoice> result, Game game, IRewardGate gate)
        {
            this.view = view;
            this.board = board;
            this.result = result;
            this.game = game;
            this.gate = gate;
        }

        public override void Initialize()
        {
            var cost = game.Config.tuning.reviveCost;
            view.SetProgress(board.Marks.Count(m => m == Mark.Cat), board.Grid.N * board.Grid.K);
            view.SetCoinContinue(cost, game.Save.coins >= cost);
            OnClick(view.ReviveClicked, _ => ReviveAsync().Forget());
            OnClick(view.CoinsClicked, _ =>
            {
                if (!Wallet.TrySpend(game.Save, cost)) return;
                game.Commit();
                result.Complete(FailChoice.Coins);
            });
            OnClick(view.RestartClicked, _ => result.Complete(FailChoice.Restart));
        }

        async UniTaskVoid ReviveAsync()
        {
            if (await gate.ShowAsync(RewardPlacement.Revive, Ct)) result.Complete(FailChoice.Revive);
        }
    }
}
