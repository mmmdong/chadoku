using R3;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class MessagePopupView : MonoBehaviour, IMessagePopupView
    {
        [SerializeField] Button coinsButton, rewardButton, cancelButton;
        [SerializeField] LocalizeStringEvent title, body;
        [SerializeField] LocalizeStringEvent coinLabel;   // "msg_coins": 코인 {0}
        [SerializeField] LocalizeStringEvent cancelLabel; // "common_cancel", or "common_ok" for an info box
        [SerializeField] Image icon; // optional picture (MessageArgs.Icon)

        RectTransform panel, cancelRect, bodyRect;
        float panelHeight, cancelY, bodyHeight;

        void Awake()
        {
            panel = (RectTransform)cancelButton.transform.parent;
            cancelRect = (RectTransform)cancelButton.transform;
            bodyRect = (RectTransform)body.transform;
            panelHeight = panel.sizeDelta.y;
            cancelY = cancelRect.anchoredPosition.y;
            bodyHeight = bodyRect.sizeDelta.y;
        }

        public Observable<Unit> CoinsClicked => coinsButton.OnClickAsObservable();
        public Observable<Unit> RewardClicked => rewardButton.OnClickAsObservable();
        public Observable<Unit> CancelClicked => cancelButton.OnClickAsObservable();

        public void Show(MessageArgs m)
        {
            title.SetKey(m.TitleKey);
            body.SetKey(m.BodyKey, m.Args);
            coinsButton.gameObject.SetActive(m.CoinCost > 0);
            coinsButton.interactable = m.CanAfford;
            coinsButton.GetComponent<Outline>().enabled = m.CanAfford; // the disabled tint is see-through
            coinLabel.Format(m.CoinCost);
            rewardButton.gameObject.SetActive(m.ShowReward);
            icon.gameObject.SetActive(m.Icon != null);
            icon.sprite = m.Icon;
            cancelLabel.SetKey(m.CoinCost > 0 || m.ShowReward ? "common_cancel" : "common_ok");
            FitInfoBox(m.CoinCost <= 0 && !m.ShowReward && m.Icon == null);
        }

        // An OK-only box without a picture: the Panel shrinks to the text so OK sits right under it; every other layout keeps the prefab's.
        void FitInfoBox(bool tight)
        {
            var text = body.GetComponent<TMP_Text>();
            var height = bodyHeight;
            if (tight)
            {
                text.ForceMeshUpdate();
                height = Mathf.Clamp(text.preferredHeight, 80f, bodyHeight);
            }
            bodyRect.sizeDelta = new Vector2(bodyRect.sizeDelta.x, height);
            var y = tight ? -170f - height - 60f : cancelY;
            cancelRect.anchoredPosition = new Vector2(cancelRect.anchoredPosition.x, y);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, tight ? -y + cancelRect.sizeDelta.y + 60f : panelHeight);
        }
    }
}
