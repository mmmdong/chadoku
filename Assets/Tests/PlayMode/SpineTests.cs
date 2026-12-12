// The cats and the mascot are Spine skeletons driven by SpineCat: what the captures (IdleMotion.Still) cannot show.
// UniTask only (no coroutines): the [UnityTest] bridge is UniTask.ToCoroutine; the FlowTestBase IEnumerator helpers are awaited via ToUniTask.
using System.Collections;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Nyangjari.App;
using Nyangjari.Core;
using Spine.Unity;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Nyangjari.Tests
{
    public class SpineTests : FlowTestBase
    {
        Component Top => (Component)TopView();

        static SaveData WithCats(params int[] cats)
        {
            var save = new SaveData();
            foreach (var cat in cats) Meta.AddCat(save, cat);
            return save;
        }

        static SkeletonGraphic SkeletonOf(Image image) => image.GetComponent<SpineCat>() != null ? image.GetComponentInChildren<SkeletonGraphic>(true) : null;

        static void AssertAlive(Image image, string animation)
        {
            var g = SkeletonOf(image);
            Assert.IsNotNull(g, $"{image.name}: no SpineCat");
            Assert.IsTrue(g.gameObject.activeInHierarchy, $"{image.name}: skeleton shown");
            Assert.AreEqual(image.sprite.name, g.Skeleton.Skin.Name, $"{image.name}: the skin of the sprite");
            Assert.AreEqual(animation, g.AnimationState.GetCurrent(0).Animation.Name, $"{image.name}: animation");
            Assert.AreEqual(0f, image.canvasRenderer.GetAlpha(), $"{image.name}: the flat sprite is hidden under the skeleton");
        }

        [UnityTest]
        public IEnumerator Lobby_RoomCatsAndMascotMove() => UniTask.ToCoroutine(async () =>
        {
            await Boot(WithCats(3, 12)).ToUniTask();
            await UniTask.NextFrame();
            await UniTask.NextFrame();
            var cats = Top.GetComponentInChildren<RoomView>().Cats;
            Assert.AreEqual(2, cats.Count(c => c.enabled), "two cats in the room");
            foreach (var cat in cats)
                if (cat.enabled) AssertAlive(cat, "idle");
                else Assert.IsFalse(SkeletonOf(cat).gameObject.activeSelf, "an empty spot shows no cat");

            var tail = SkeletonOf(cats.First(c => c.enabled)).Skeleton.FindBone("tail3");
            var before = tail.Rotation;
            await Seconds(.4f);
            Assert.Greater(Mathf.Abs(tail.Rotation - before), 1e-3f, "the tail sways");

            var peek = Top.GetComponentsInChildren<Image>(true).Single(i => i.sprite != null && i.sprite.name == "mascot_peek");
            AssertAlive(peek, "mascot_peek");
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator Box_ShowsTheBoxThenTheNewCatCheers() => UniTask.ToCoroutine(async () =>
        {
            await Boot(new SaveData { boxesPending = 1 }).ToUniTask();
            Navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>().Forget();
            await WaitFor(() => TopView() is IBoxPopupView, "Box popup");
            await UniTask.NextFrame();
            var art = Top.GetComponentsInChildren<Image>(true).Single(i => i.name == "Art");
            Assert.IsFalse(SkeletonOf(art).gameObject.activeSelf, "a box is not a cat: no skeleton");
            Assert.AreEqual(1f, art.canvasRenderer.GetAlpha(), "the box sprite draws itself");

            await Click("OpenButton").ToUniTask();
            await WaitFor(() => SkeletonOf(art).gameObject.activeSelf, "the revealed cat comes alive");
            AssertAlive(art, "happy");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>Frames of the Lobby (room cats, peeking mascot), a box reveal and the Result cheer, for review GIFs.</summary>
        [UnityTest, Explicit("Writes PNG frames to .omc/artifacts/motion")]
        public IEnumerator CaptureMotion() => UniTask.ToCoroutine(async () =>
        {
            var root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".omc", "artifacts", "motion");
            var save = WithCats(3, 12, 21);
            save.boxesPending = 1;
            await Boot(save).ToUniTask();
            var cam = Object.FindAnyObjectByType<Canvas>().worldCamera;
            await Frames(cam, Path.Combine(root, "lobby"), 32);

            Navigator.ShowPopupAsync<IBoxPopupView, BoxChoice>().Forget();
            await WaitFor(() => TopView() is IBoxPopupView, "Box popup");
            await Seconds(.4f);
            await Click("OpenButton").ToUniTask();
            await Frames(cam, Path.Combine(root, "box"), 30);
            await Click("LaterButton").ToUniTask();
            await WaitFor(() => !(TopView() is IBoxPopupView), "Box closed");

            await OpenPuzzle().ToUniTask();
            await PlaceCats().ToUniTask();
            await WaitFor(() => TopView() is IResultPopupView, "Result popup");
            await Frames(cam, Path.Combine(root, "result"), 24);
        });

        static async UniTask Frames(Camera cam, string dir, int count)
        {
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(540, 1200, 24);
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                for (var i = 0; i < count; i++)
                {
                    await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate); // meshes of this frame are built
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"{i:000}.png"), tex.EncodeToPNG());
                    await Seconds(.1f);
                }
            }
            finally
            {
                cam.targetTexture = null;
                Object.Destroy(tex);
                Object.Destroy(rt);
            }
        }
    }
}
