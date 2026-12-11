using Coffee.UIExtensions;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class BoxPopupView : MonoBehaviour, IBoxPopupView
    {
        [SerializeField] StatefulComponent stateful;
        [SerializeField] UIParticle revealBurst; // confetti when a new cat comes out

        Image art; // the box icon, then the revealed cat
        IdleMotion artIdle; // the closed box wobbles; the reveal plays on a still box; the revealed cat breathes and hops
        IdleMotion.Accent boxAccent;
        Tween running;

        void Awake()
        {
            art = stateful.GetImage(ImageRole.Art).Image;
            artIdle = art.GetComponent<IdleMotion>();
            boxAccent = artIdle.AccentKind;
        }

        public Observable<Unit> OpenClicked => stateful.OnClickAsObservable(ButtonRole.Open);
        public Observable<Unit> LaterClicked => stateful.OnClickAsObservable(ButtonRole.Later);

        public void SetBox(Sprite box)
        {
            running?.Kill();
            stateful.SetImageByRole(ImageRole.Art, box);
            art.color = Color.white;
            art.transform.localScale = Vector3.one;
            art.transform.localRotation = Quaternion.identity;
            artIdle.enabled = false; // a pooled popup may still run the last cat's idle
            artIdle.AccentKind = boxAccent;
            artIdle.enabled = true;
            // The Panel is cut down to the box: Open and Later sit right under the art instead of leaving the name/rarity rows empty.
            stateful.SetStateAsync(StateRole.BoxClosed).Forget();
            stateful.Label(TextRole.LaterLabel).SetKey("box_later");
        }

        public Tween Reveal(Sprite cat, string catKey, string rarityKey, int refund)
        {
            var isCat = cat != null;
            SetOpenAvailable(false); // no second open while this one plays
            artIdle.enabled = false; // back at rest before the shake
            var t = art.transform;
            var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            s.Append(t.DOShakeRotation(.5f, new Vector3(0f, 0f, 18f), 25, 90f, false));
            if (isCat) s.Append(t.DOScale(1.7f, .2f).SetEase(Ease.OutQuad)).Join(art.DOFade(0f, .2f));
            s.AppendCallback(() =>
            {
                // Back to the full Panel: headline, plus name, rarity and confetti for a new cat.
                stateful.SetStateAsync(isCat ? StateRole.BoxRevealedCat : StateRole.BoxRevealedDuplicate).Forget();
                stateful.Label(TextRole.Headline).SetKey(isCat ? "box_new" : "box_dup", refund);
                if (isCat)
                {
                    stateful.SetImageByRole(ImageRole.Art, cat);
                    art.color = Color.white;
                    t.localScale = Vector3.one * .2f;
                    stateful.Label(TextRole.CatName).SetKey(catKey);
                    stateful.Label(TextRole.Rarity).SetKey(rarityKey);
                    revealBurst.Clear(); // the next box can open while the last burst still flies; Play() alone only restarts a stopped one
                    revealBurst.Play();
                }
                stateful.Label(TextRole.LaterLabel).SetKey("common_ok");
            });
            if (isCat)
                s.Append(t.DOScale(1f, .35f).From(Vector3.one * .2f, false).SetEase(Ease.OutBack))
                    .AppendCallback(() =>
                    {
                        artIdle.AccentKind = IdleMotion.Accent.Hop;
                        artIdle.enabled = true;
                    });
            running = s;
            return s;
        }

        public void SetOpenAvailable(bool available) => stateful.GetButton(ButtonRole.Open).Button.gameObject.SetActive(available);
    }
}
