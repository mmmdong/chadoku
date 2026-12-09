using System;
using System.Collections;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Nyangjari.App;
using Nyangjari.Core;
using UIFramework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using VContainer;
using Object = UnityEngine.Object;

namespace Nyangjari.Tests
{
    public class CaptureTests : FlowTestBase
    {
        // Append each new view contract here. Screens not on top are pushed; the root Lobby is already shown.
        // Popups open over the Puzzle through the real flow (see the setup steps below).
        static readonly Type[] Views = { typeof(ILobbyScreenView), typeof(IPuzzleScreenView), typeof(IResultPopupView), typeof(IFailPopupView), typeof(IMessagePopupView), typeof(IBoxPopupView), typeof(ICollectionScreenView), typeof(IShopScreenView), typeof(IRoomScreenView), typeof(IDailyScreenView), typeof(IEventScreenView), typeof(ITwoCatScreenView), typeof(ISettingsScreenView) };
        static readonly string[] Langs = { "ko", "en", "ja" }; // en/ja: 1080x1920 only (see Snap)
        static readonly Vector2Int[] Sizes = { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400) };

        // 1080x2400 simulates a punch-hole status bar: a 110 px top inset.
        static readonly Rect Notch = new Rect(0f, 0f, 1f, (2400f - 110f) / 2400f);

        [UnityTest, Explicit("Writes PNGs to .omc/artifacts/screenshots")]
        public IEnumerator CaptureAllScreens()
        {
            yield return Boot();
            // A lived-in save so the Lobby shows coins, a furnished room, cats and mixed lock states.
            var save = Container.Resolve<Game>().Save;
            save.coins = 1240;
            save.nextLevel = 20;
            foreach (var cat in new[] { 0, 3, 7, 12, 21, 28 }) Meta.AddCat(save, cat);
            save.equippedFurniture = new[] { 1, 2, 0, 1, 2, 0, 1, 2 };
            for (var slot = 0; slot < 8; slot++) save.ownedFurniture.Add(slot * 3 + save.equippedFurniture[slot]);
            Container.Resolve<Game>().Commit();
            var snapshot = JsonUtility.ToJson(save); // every language starts from the same save
            var cam = Object.FindAnyObjectByType<Canvas>().worldCamera;
            var root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".omc", "artifacts", "screenshots");
            try
            {
                foreach (var lang in Langs)
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(lang);
                    JsonUtility.FromJsonOverwrite(snapshot, save);
                    Container.Resolve<Game>().Commit();
                    foreach (var view in Views)
                    {
                        var screen = typeof(IPopupView).IsAssignableFrom(view) ? typeof(IPuzzleScreenView) : view;
                        if (screen == typeof(IPuzzleScreenView))
                            Container.Resolve<Game>().Play = new PlayRequest(GameMode.Main, 20); // 7x7, hard badge
                        if (!screen.IsInstanceOfType(TopView()))
                            yield return ((UniTask)typeof(Navigator).GetMethod(nameof(Navigator.PushAsync)).MakeGenericMethod(screen)
                                .Invoke(Navigator, new object[] { CancellationToken.None })).ToCoroutine();
                        if (view == typeof(IDailyScreenView))
                        {
                            // Unlocks on (nextLevel >= 300), a few stamps, a part-cleared week and two-cat list.
                            var s = Container.Resolve<Game>().Save;
                            s.nextLevel = 300;
                            foreach (var d in new[] { 20260301, 20260227, 20260215, 20260302 }) s.dailyStamps.Add(d);
                            s.eventWeek = WeeklyEvent.WeekId(Meta.ToInt(Today));
                            s.eventIndex = WeeklyEvent.Index(Meta.ToInt(Today));
                            s.eventCleared = new System.Collections.Generic.List<int> { 1, 2, 3, 4, 5, 6 };
                            s.twoCatNextLevel = 12;
                            Container.Resolve<Game>().Commit();
                        }
                        if (view == typeof(IResultPopupView)) yield return PlaceCats();
                        if (view == typeof(IFailPopupView))
                        {
                            yield return PlaceCats(2);
                            yield return PlaceWrongCats(3);
                        }
                        if (view == typeof(IMessagePopupView))
                        {
                            Container.Resolve<Game>().Save.coins = 300; // coin button enabled
                            yield return Click("CatHintButton");
                        }
                        if (view == typeof(IBoxPopupView))
                        {
                            Container.Resolve<Game>().Save.boxesPending = 2; // one stays pending for the Collection capture
                            Navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>().Forget();
                        }
                        yield return Until(() => view.IsInstanceOfType(TopView()), view.Name);
                        yield return Snap(cam, root, lang, view.Name.Substring(1).Replace("View", ""));
                        if (view == typeof(IShopScreenView))
                        {
                            yield return Click("HintsTab");
                            yield return Snap(cam, root, lang, "ShopScreenHints");
                        }
                        if (view == typeof(IDailyScreenView))
                        {
                            yield return Click("PrevButton");
                            yield return Snap(cam, root, lang, "DailyScreenPrev");
                        }
                        if (view == typeof(IEventScreenView))
                        {
                            // The completion reveal, as the Puzzle presenter shows it.
                            var cfg = Container.Resolve<Game>().Config;
                            Navigator.ShowPopupAsync<IMessagePopupView, MessageArgs, MessageChoice>(new MessageArgs
                            {
                                TitleKey = "event_done_title", BodyKey = "event_done_cat", Args = new object[] { LocalizationSettings.StringDatabase.GetLocalizedString("UI", "cat_27") }, Icon = cfg.catSprites[27],
                            }).Forget();
                            yield return Until(() => TopView() is IMessagePopupView, "reveal popup");
                            yield return Snap(cam, root, lang, "EventReveal");
                        }
                        if (view == typeof(IBoxPopupView))
                        {
                            yield return Click("OpenButton");
                            yield return new WaitForSecondsRealtime(1.2f); // shake, burst, reveal
                            yield return Snap(cam, root, lang, "BoxReveal");
                        }
                        while (Navigator.PopupCount > 0) yield return Navigator.BackAsync().ToCoroutine();
                        yield return null;
                        while (Navigator.ScreenCount > 1) yield return Navigator.PopAsync().ToCoroutine();
                    }

                    // The Puzzle with an active Think highlight and banner (reward path: the test save has no coins).
                    Container.Resolve<Game>().Play = new PlayRequest(GameMode.Main, 20);
                    yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
                    yield return Click("ThinkButton");
                    yield return Until(() => TopView() is IMessagePopupView, "Think message");
                    yield return Click("RewardButton");
                    yield return Until(() => TopView() is IPuzzleScreenView, "Think banner");
                    yield return Snap(cam, root, lang, "PuzzleThink");
                    while (Navigator.ScreenCount > 1) yield return Navigator.PopAsync().ToCoroutine();

                    // The colour-blind palette.
                    Container.Resolve<Game>().Save.colorblind = true;
                    Container.Resolve<Game>().Play = new PlayRequest(GameMode.Main, 20);
                    yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
                    yield return Snap(cam, root, lang, "PuzzleCvd");
                    Container.Resolve<Game>().Save.colorblind = false;
                    while (Navigator.ScreenCount > 1) yield return Navigator.PopAsync().ToCoroutine();

                    // First-run level 1: the rule card, then the Puzzle with the rule banner.
                    var game = Container.Resolve<Game>();
                    game.Save.tutorialDone = false;
                    game.Play = new PlayRequest(GameMode.Main, 1);
                    yield return Navigator.PushAsync<IPuzzleScreenView>().ToCoroutine();
                    yield return Until(() => TopView() is IMessagePopupView, "tutorial card");
                    yield return Snap(cam, root, lang, "TutorialCard");
                    yield return Navigator.BackAsync().ToCoroutine();
                    yield return Snap(cam, root, lang, "PuzzleTutorial");
                    game.Save.tutorialDone = true;
                    while (Navigator.ScreenCount > 1) yield return Navigator.PopAsync().ToCoroutine();
                }
            }
            finally
            {
                cam.targetTexture = null;
                SafeArea.DebugOverride = null;
            }
        }

        IEnumerator Snap(Camera cam, string root, string lang, string name)
        {
            yield return new WaitForSecondsRealtime(0.5f); // fade-in and string loads
            foreach (var size in Sizes)
            {
                if (lang != "ko" && size.y == 2400) continue;
                SafeArea.DebugOverride = size.y == 2400 ? Notch : (Rect?)null;
                var rt = new RenderTexture(size.x, size.y, 24);
                cam.targetTexture = rt;
                yield return null; // canvas and safe area re-layout at the new size
                yield return new WaitForEndOfFrame();
                WritePng(rt, Path.Combine(root, $"{size.x}x{size.y}", lang, name + ".png"));
                cam.targetTexture = null;
                Object.Destroy(rt);
            }
        }

        static void WritePng(RenderTexture rt, string path)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = prev;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log($"[Capture] {path}");
        }
    }
}
