using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class BoxPopupView : MonoBehaviour, IBoxPopupView
    {
        [SerializeField] Button openButton, laterButton;
        [SerializeField] Image art; // the box icon, then the revealed cat
        [SerializeField] GameObject confetti;
        [SerializeField] LocalizeStringEvent title;     // "box_title"
        [SerializeField] LocalizeStringEvent headline;  // "box_new" / "box_dup"; empty until the reveal
        [SerializeField] LocalizeStringEvent catName, rarity;
        [SerializeField] LocalizeStringEvent laterLabel; // "box_later", "common_ok" after a reveal

        RectTransform panel, openRect, laterRect;
        IdleMotion artIdle; // the closed box wobbles; the reveal plays on a still box; the revealed cat breathes and hops
        IdleMotion.Accent boxAccent;
        float panelHeight, openY, laterY;
        Tween running;

        // Before the reveal the Panel is cut down to the box: Open and Later sit right under the art instead of leaving the
        // name/rarity rows empty. Reveal restores the prefab layout (kept from Awake).
        const float CompactOpenY = -700f, CompactLaterY = -880f, CompactHeight = 1060f;

        void Awake()
        {
            panel = (RectTransform)openButton.transform.parent;
            openRect = (RectTransform)openButton.transform;
            laterRect = (RectTransform)laterButton.transform;
            panelHeight = panel.sizeDelta.y;
            openY = openRect.anchoredPosition.y;
            laterY = laterRect.anchoredPosition.y;
            artIdle = art.GetComponent<IdleMotion>();
            boxAccent = artIdle.AccentKind;
        }

        public Observable<Unit> OpenClicked => openButton.OnClickAsObservable();
        public Observable<Unit> LaterClicked => laterButton.OnClickAsObservable();

        public void SetBox(Sprite box)
        {
            running?.Kill();
            art.sprite = box;
            art.color = Color.white;
            art.transform.localScale = Vector3.one;
            art.transform.localRotation = Quaternion.identity;
            artIdle.enabled = false; // a pooled popup may still run the last cat's idle
            artIdle.AccentKind = boxAccent;
            artIdle.enabled = true;
            Layout(true);
            confetti.SetActive(false);
            headline.gameObject.SetActive(false);
            catName.gameObject.SetActive(false);
            rarity.gameObject.SetActive(false);
            openButton.gameObject.SetActive(true);
            laterLabel.SetKey("box_later");
        }

        public Tween Reveal(Sprite cat, string catKey, string rarityKey, int refund)
        {
            var isCat = cat != null;
            openButton.gameObject.SetActive(false); // no second open while this one plays
            artIdle.enabled = false; // back at rest before the shake
            var t = art.transform;
            var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            s.Append(t.DOShakeRotation(.5f, new Vector3(0f, 0f, 18f), 25, 90f, false));
            if (isCat) s.Append(t.DOScale(1.7f, .2f).SetEase(Ease.OutQuad)).Join(art.DOFade(0f, .2f));
            s.AppendCallback(() =>
            {
                Layout(false);
                if (isCat)
                {
                    art.sprite = cat;
                    art.color = Color.white;
                    t.localScale = Vector3.one * .2f;
                }
                confetti.SetActive(isCat);
                headline.gameObject.SetActive(true);
                headline.SetKey(isCat ? "box_new" : "box_dup", refund);
                catName.gameObject.SetActive(isCat);
                rarity.gameObject.SetActive(isCat);
                if (isCat)
                {
                    catName.SetKey(catKey);
                    rarity.SetKey(rarityKey);
                }
                laterLabel.SetKey("common_ok");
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

        void Layout(bool compact)
        {
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, compact ? CompactHeight : panelHeight);
            openRect.anchoredPosition = new Vector2(openRect.anchoredPosition.x, compact ? CompactOpenY : openY);
            laterRect.anchoredPosition = new Vector2(laterRect.anchoredPosition.x, compact ? CompactLaterY : laterY);
        }

        public void SetOpenAvailable(bool available) => openButton.gameObject.SetActive(available);
    }
}
