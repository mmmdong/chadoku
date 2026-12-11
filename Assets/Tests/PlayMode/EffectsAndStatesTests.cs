// StatefulUI states and UI Particle bursts at runtime: what the FlowTests do not check.
// UniTask only (no coroutines): the [UnityTest] bridge is UniTask.ToCoroutine; the FlowTestBase IEnumerator helpers are awaited via ToUniTask.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Nyangjari.App;
using Nyangjari.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Nyangjari.Tests
{
    public class EffectsAndStatesTests : FlowTestBase
    {
        static readonly Color TabOn = new Color(1f, 0.78f, 0.35f, 1f);

        Component Top => (Component)TopView();
        T Named<T>(string name) where T : Component => Top.GetComponentsInChildren<T>(true).Single(c => c.name == name);
        ParticleSystem Burst(string name) => Named<Transform>(name).GetComponentInChildren<ParticleSystem>(true);

        static UniTask Seconds(float s) => UniTask.Delay(TimeSpan.FromSeconds(s), DelayType.Realtime);

        static async UniTask WaitFor(Func<bool> condition, string what, float timeout = 10f)
        {
            using var cts = new System.Threading.CancellationTokenSource(); // a timeout also stops the polling
            try { await UniTask.WaitUntil(condition, cancellationToken: cts.Token).Timeout(TimeSpan.FromSeconds(timeout), DelayType.Realtime, taskCancellationTokenSource: cts); }
            catch (TimeoutException) { Assert.Fail($"Timed out waiting for {what}"); }
        }

        static List<RaycastResult> HitsAt(Component target)
        {
            var rt = (RectTransform)target.transform;
            var cam = target.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
                { position = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center)) }, hits);
            return hits;
        }

        [UnityTest]
        public IEnumerator Result_ConfettiReplaysOnPooledPopup_AndNeverBlocksTaps() => UniTask.ToCoroutine(async () =>
        {
            await Boot().ToUniTask();
            await OpenPuzzle().ToUniTask();
            await PlaceCats().ToUniTask();
            await WaitFor(() => TopView() is IResultPopupView, "Result popup");
            var first = Top;
            await Seconds(.25f);
            var ps = Burst("CheerBurst");
            Assert.Greater(ps.particleCount, 0, "confetti flies when the Result opens");

            // The confetti is in the air over the buttons: a tap on Next still reaches Next.
            var next = Named<Button>("NextButton");
            var hits = HitsAt(next);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(next.gameObject, ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject), hits[0].gameObject.name);
            Assert.IsFalse(hits.Any(h => h.gameObject.GetComponentInParent<ParticleSystem>() != null || h.gameObject.name.EndsWith("Burst")), "no hit on the confetti");

            // Close mid-burst, clear the next level: the same pooled popup must start a fresh burst.
            var timeAtClose = ps.time;
            await Click("NextButton").ToUniTask();
            await WaitFor(() => Navigator.PopupCount == 0, "Result closed");
            // Measured: deactivating the popup stops and clears its ParticleSystem, so the next Play() starts over by itself.
            Assert.IsTrue(ps.isStopped, $"closed at {timeAtClose:0.00}s: the burst is stopped, not paused");
            Assert.AreEqual(0, ps.particleCount);
            await PlaceCats().ToUniTask();
            await WaitFor(() => TopView() is IResultPopupView, "Result popup again");
            Assert.AreSame(first, Top, "pooled popup reused");
            await UniTask.NextFrame();
            await UniTask.NextFrame();
            Assert.Less(ps.time, .3f, $"burst restarted (time {ps.time:0.00})");
            Assert.Greater(ps.particleCount, 0);
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator Box_NewCatConfetti_EveryReveal() => UniTask.ToCoroutine(async () =>
        {
            await Boot(new SaveData { boxesPending = 2 }).ToUniTask();
            Navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>().Forget();
            await WaitFor(() => TopView() is IBoxPopupView, "Box popup");
            var ps = Burst("RevealBurst");
            var panel = (RectTransform)Named<Transform>("Panel");
            Assert.AreEqual(1060f, panel.sizeDelta.y, 1e-3f, "closed: the Panel is cut down to the box (BoxClosed)");
            Assert.IsFalse(Named<Transform>("Headline").gameObject.activeSelf);

            await Click("OpenButton").ToUniTask();
            Assert.IsFalse(Named<Button>("OpenButton").gameObject.activeSelf, "no second open while the reveal plays");
            await WaitFor(() => Named<Transform>("Headline").gameObject.activeSelf, "reveal");
            Assert.Greater(panel.sizeDelta.y, 1060f, "revealed: full Panel (BoxRevealedCat)");
            Assert.IsTrue(Named<Transform>("CatName").gameObject.activeSelf, "new cat: name shown");
            await UniTask.NextFrame();
            await UniTask.NextFrame();
            Assert.Greater(ps.particleCount, 0, "first reveal: confetti");
            Assert.Less(ps.time, .3f, "first reveal: fresh burst");

            // The second box is offered on the revealed layout while the first burst still runs: opening it starts a new one.
            await WaitFor(() => Named<Button>("OpenButton").gameObject.activeSelf, "Open offered for the second box");
            Assert.Greater(ps.time, .3f, "the first burst is past its start when the second box opens");
            await Click("OpenButton").ToUniTask();
            await WaitFor(() => ps.particleCount > 0 && ps.time < .3f, "second reveal: fresh burst", 4f);
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator Puzzle_CompleteLine_SparklesAroundTheLabel() => UniTask.ToCoroutine(async () =>
        {
            await Boot().ToUniTask();
            await OpenPuzzle().ToUniTask();
            await PlaceCats(1).ToUniTask(); // one cat completes its row, column and region on level 1 (k = 1)
            await Seconds(.15f);
            var floats = Top.GetComponentsInChildren<Transform>().Where(t => t.name == "ClearFx(Clone)").ToArray();
            Assert.IsNotEmpty(floats, "\"완성!\" labels");
            foreach (var fx in floats)
                Assert.Greater(fx.GetComponentInChildren<ParticleSystem>().particleCount, 0, "each label sparkles");
            Assert.IsFalse(Named<Transform>("ClearFx").gameObject.activeSelf, "the template stays hidden");
            await Seconds(1.2f);
            Assert.IsEmpty(Top.GetComponentsInChildren<Transform>().Where(t => t.name == "ClearFx(Clone)"), "labels and their sparkles are gone");
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator States_TabsLocksAndAffordability() => UniTask.ToCoroutine(async () =>
        {
            await Boot(new SaveData { coins = 0 }).ToUniTask();
            // Lobby on a new save: Event is locked (faded, Lock instead of Icon, no outline).
            var eventTile = Named<Button>("EventButton");
            Assert.AreEqual(.6f, eventTile.GetComponent<CanvasGroup>().alpha, 1e-4f);
            Assert.IsFalse(eventTile.GetComponent<Outline>().enabled);
            Assert.IsTrue(eventTile.transform.Find("Lock").gameObject.activeSelf);
            Assert.IsFalse(eventTile.transform.Find("Icon").gameObject.activeSelf);

            // Shop: tabs swap the panels and the orange tab; 0 coins = no hint pack affordable.
            await Click("ShopButton").ToUniTask();
            await WaitFor(() => TopView() is IShopScreenView, "Shop");
            await Click("HintsTab").ToUniTask();
            Assert.IsTrue(Named<Transform>("HintPanel").gameObject.activeSelf);
            Assert.IsFalse(Named<Transform>("TileList").gameObject.activeSelf);
            Assert.AreEqual(TabOn, Named<Button>("HintsTab").image.color);
            Assert.AreEqual(Color.white, Named<Button>("FurnitureTab").image.color);
            foreach (var buy in new[] { "BuyHintsButton", "BuyCatHintsButton", "BuyThinkHintsButton" })
            {
                Assert.IsFalse(Named<Button>(buy).interactable, buy);
                Assert.IsFalse(Named<Button>(buy).GetComponent<Outline>().enabled, buy);
            }
            await Click("FurnitureTab").ToUniTask();
            Assert.IsFalse(Named<Transform>("HintPanel").gameObject.activeSelf);
            Assert.IsTrue(Named<Transform>("TileList").gameObject.activeSelf);
            Assert.AreEqual(TabOn, Named<Button>("FurnitureTab").image.color);
            await Click("BackButton").ToUniTask();
            await WaitFor(() => TopView() is ILobbyScreenView, "Lobby");

            // Room: every slot tab turns orange alone.
            await Click("RoomButton").ToUniTask();
            await WaitFor(() => TopView() is IRoomScreenView, "Room");
            for (var slot = 0; slot < GameConfigAsset.FurnitureSlots; slot++)
            {
                await Click("SlotTab" + slot).ToUniTask();
                for (var i = 0; i < GameConfigAsset.FurnitureSlots; i++)
                    Assert.AreEqual(i == slot ? TabOn : Color.white, Named<Button>("SlotTab" + i).image.color, $"slot {slot}, tab {i}");
            }
            await Click("BackButton").ToUniTask();
            await WaitFor(() => TopView() is ILobbyScreenView, "Lobby");

            // Settings: the language buttons follow the locale.
            await Click("SettingsButton").ToUniTask();
            await WaitFor(() => TopView() is ISettingsScreenView, "Settings");
            foreach (var lang in new[] { "LangEn", "LangJa", "LangKo" })
            {
                await Click(lang).ToUniTask();
                await Seconds(.1f);
                foreach (var other in new[] { "LangKo", "LangEn", "LangJa" })
                    Assert.AreEqual(other == lang ? TabOn : Color.white, Named<Button>(other).image.color, $"{lang}: {other}");
            }
            LogAssert.NoUnexpectedReceived();
        });
    }
}
