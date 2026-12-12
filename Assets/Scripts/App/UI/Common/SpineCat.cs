using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>
    /// Brings a cat Image to life. While the Image shows a sprite that has a skin of the same name in the shared cat skeleton
    /// (Assets/Spine/Cat: cat_XX and the mascot poses mascot_*), the child SkeletonGraphic plays it and the Image itself draws
    /// nothing; any other sprite (a box) shows as it is. It follows the Image's sprite, enabled state, colour and rect, so
    /// views and presenters keep setting the Image only.
    /// Cats idle (or cheer first); a mascot pose loops its own animation, named like its skin.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class SpineCat : MonoBehaviour
    {
        const float Feet = 36f; // every picture's skeleton origin sits 36 px above its bottom centre

        [SerializeField] SkeletonGraphic skeleton;
        [SerializeField] bool cheer; // each new cat opens with two happy hops before it idles

        Image image;
        Sprite shown;
        bool alive; // the skeleton has a skin for the sprite
        Vector2 fitted;

        void Awake()
        {
            image = GetComponent<Image>();
            skeleton.raycastTarget = false;
            skeleton.UnscaledTime = true; // popups play while gameplay may be paused
        }

        void OnDisable() => shown = null; // a pooled view restarts its cat's animation when shown again

        void LateUpdate()
        {
            if (image.sprite != shown) Show(image.sprite);
            var visible = alive && image.enabled;
            if (skeleton.gameObject.activeSelf != visible) skeleton.gameObject.SetActive(visible);
            if (!alive) return;
            if (image.canvasRenderer.GetAlpha() != 0f) image.canvasRenderer.SetAlpha(0f); // the skeleton draws the cat instead
            if (skeleton.color != image.color) skeleton.color = image.color; // fades and tints still apply
            skeleton.timeScale = IdleMotion.Still ? 0f : 1f;
            Fit();
        }

        void Show(Sprite sprite)
        {
            shown = sprite;
            // From the data asset: the skeleton object starts inactive, so the component is not initialised yet.
            var data = skeleton.skeletonDataAsset.GetSkeletonData(true);
            var skin = sprite != null ? data.FindSkin(sprite.name) : null;
            alive = skin != null;
            if (!alive)
            {
                image.canvasRenderer.SetAlpha(1f);
                return;
            }
            skeleton.gameObject.SetActive(true);
            skeleton.Skeleton.SetSkin(skin);
            skeleton.Skeleton.SetSlotsToSetupPose();
            skeleton.Skeleton.SetBonesToSetupPose(); // a mascot pose's bones differ from the last skin's
            var state = skeleton.AnimationState;
            var own = data.FindAnimation(skin.Name);
            if (own == null && cheer && !IdleMotion.Still)
            {
                state.SetAnimation(0, "happy", false);
                state.AddAnimation(0, "happy", false, 0f);
                state.AddAnimation(0, "idle", true, 0f);
            }
            else
            {
                var loop = state.SetAnimation(0, own ?? data.FindAnimation("idle"), true);
                if (!IdleMotion.Still) loop.TrackTime = Random.value * loop.Animation.Duration; // side by side, out of step
            }
            fitted = default;
            Fit();
            skeleton.Update(0f);
            skeleton.LateUpdate(); // draw the new cat this frame, not the last one
        }

        /// <summary>Lays the skeleton over the area the Image draws its sprite in (1 skeleton unit = 1 sprite pixel).</summary>
        void Fit()
        {
            var r = image.rectTransform.rect.size;
            if (r == fitted) return;
            fitted = r;
            var art = shown.rect.size;
            var scale = image.preserveAspect ? Vector2.one * Mathf.Min(r.x / art.x, r.y / art.y) : new Vector2(r.x / art.x, r.y / art.y);
            var drawn = Vector2.Scale(art, scale);
            var ppu = image.canvas != null ? image.canvas.referencePixelsPerUnit : 100f; // SkeletonGraphic: 1 unit at 100 ppu
            var t = skeleton.rectTransform;
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(.5f, .5f);
            t.sizeDelta = drawn;
            t.anchoredPosition = new Vector2(0f, Feet * scale.y - drawn.y / 2f);
            t.localScale = new Vector3(scale.x * 100f / ppu, scale.y * 100f / ppu, 1f);
        }
    }
}
