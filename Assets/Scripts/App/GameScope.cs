using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nyangjari.Core;
using UIFramework;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Settings;
using VContainer;
using VContainer.Unity;

namespace Nyangjari.App
{
    /// <summary>The app's only LifetimeScope (copies UIFramework's InventoryLifetimeScope). Every RegisterView goes here.</summary>
    public sealed class GameScope : LifetimeScope
    {
        [SerializeField] ViewRegistry registry;
        [SerializeField] RectTransform screenLayer;
        [SerializeField] RectTransform popupLayer;
        [SerializeField] InputSystemUIInputModule uiInput;
        [SerializeField] GameConfigAsset config;

        protected override void Configure(IContainerBuilder builder)
        {
            // Fallback when the module's actions are not assigned yet; makes no execution-order assumption.
            if (uiInput.cancel == null || uiInput.cancel.action == null) uiInput.AssignDefaultActions();

            builder.RegisterInstance(registry);
            builder.Register<IViewLoader, RegistryViewLoader>(Lifetime.Singleton);
            builder.RegisterInstance(new UILayers(screenLayer, popupLayer));
            builder.Register<Navigator>(Lifetime.Singleton);
            builder.RegisterEntryPoint<BackInput>().WithParameter(uiInput.cancel.action);
            builder.RegisterInstance(config);
            builder.Register<Game>(Lifetime.Singleton);
            builder.Register<IRewardGate, InstantRewardGate>(Lifetime.Singleton);

            builder.RegisterView<ILobbyScreenView, LobbyScreenPresenter>();
            builder.RegisterView<IPuzzleScreenView, PuzzleScreenPresenter>();
            builder.RegisterView<IResultPopupView, ResultPopupPresenter>();
            builder.RegisterView<IFailPopupView, FailPopupPresenter>();
            builder.RegisterView<IMessagePopupView, MessagePopupPresenter>();
            builder.RegisterView<IBoxPopupView, BoxPopupPresenter>();
            builder.RegisterView<ICollectionScreenView, CollectionScreenPresenter>();
            builder.RegisterView<IShopScreenView, ShopScreenPresenter>();
            builder.RegisterView<IRoomScreenView, RoomScreenPresenter>();
            builder.RegisterView<IDailyScreenView, DailyScreenPresenter>();
            builder.RegisterView<IEventScreenView, EventScreenPresenter>();
            builder.RegisterView<ITwoCatScreenView, TwoCatScreenPresenter>();
            builder.RegisterView<ISettingsScreenView, SettingsScreenPresenter>();

            builder.RegisterEntryPoint<Boot>();
            savePath = SaveStore.Path;
        }

        // Every mutation already commits; this covers the OS killing a paused app. Mid-level boards save on every move (Resumes).
        string savePath;

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        void OnApplicationQuit() => SaveNow();

        // Only back to the file this scope loaded from (tests repoint SaveStore.Path, then reset it before play mode quits).
        // Also re-plans the reminders, so they are fresh whenever the app leaves the foreground.
        void SaveNow()
        {
            if (Container == null || SaveStore.Path != savePath) return;
            var game = Container.Resolve<Game>();
            SaveStore.Save(game.Save);
            LocalNotifications.Reschedule(game.Save, Game.Clock(), game.Config.tuning);
        }
    }

    public sealed class Boot : IStartable, IDisposable
    {
        readonly CancellationTokenSource cts = new CancellationTokenSource();
        readonly Navigator navigator;
        readonly Game game;

        public Boot(Navigator navigator, Game game)
        {
            this.navigator = navigator;
            this.game = game;
        }

        public void Start() => RunAsync().Forget();

        public void Dispose() => cts.Cancel();

        async UniTaskVoid RunAsync()
        {
            // The UI table is preloaded, so after this wait LocalizeStringEvent labels resolve at once (no flash of baked text).
            // Shows the Lobby anyway after 10 s.
            await LocalizationSettings.InitializationOperation.ToUniTask().TimeoutWithoutException(TimeSpan.FromSeconds(10), DelayType.Realtime);
            var today = Meta.ToInt(Game.Clock());
            var save = game.Save;
            Sfx.Init(game.Config, save);
            var bonus = Streak.OnLogin(save, today, game.Config.tuning);
            WeeklyEvent.Sync(save, today);
            game.Commit();
            await navigator.PushAsync<ILobbyScreenView>();
            // The streak popup shows only on a bonus day (every 7th consecutive day).
            if (bonus)
                await navigator.ShowPopupAsync<IMessagePopupView, MessageArgs, MessageChoice>(
                    new MessageArgs { TitleKey = "streak_title", BodyKey = "streak_body", Args = new object[] { save.streakDays, game.Config.tuning.streakBonusCoins } });
            if (save.tutorialDone) return;
            // First run: the guided lesson board right away (solving it marks the tutorial done and goes on to main level 1).
            // Backing out instead counts as done the first time the Lobby shows again.
            game.Play = new PlayRequest(GameMode.Tutorial, 1);
            await navigator.PushAsync<IPuzzleScreenView>(cts.Token);
            await UniTask.WaitUntil(() => navigator.ScreenCount == 1, cancellationToken: cts.Token);
            if (!save.tutorialDone)
            {
                save.tutorialDone = true;
                game.Commit();
            }
            LocalNotifications.RequestPermission(save.notifications); // after the tutorial, never at launch
        }
    }
}
