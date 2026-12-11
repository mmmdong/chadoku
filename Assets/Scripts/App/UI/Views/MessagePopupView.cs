using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using StatefulUISupport.Scripts.Components;
using TMPro;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public sealed class MessagePopupView : MonoBehaviour, IMessagePopupView
    {
        [SerializeField] StatefulComponent stateful;

        TMP_Text body;
        RectTransform panel, cancelRect, bodyRect;
        float panelHeight, cancelY, bodyHeight;

        void Awake()
        {
            var cancel = stateful.GetButton(ButtonRole.Cancel).Button;
            panel = (RectTransform)cancel.transform.parent;
            cancelRect = (RectTransform)cancel.transform;
            body = stateful.GetText(TextRole.Body).TMP;
            bodyRect = body.rectTransform;
            panelHeight = panel.sizeDelta.y;
            cancelY = cancelRect.anchoredPosition.y;
            bodyHeight = bodyRect.sizeDelta.y;
        }

        public Observable<Unit> CoinsClicked => stateful.OnClickAsObservable(ButtonRole.Coins);
        public Observable<Unit> RewardClicked => stateful.OnClickAsObservable(ButtonRole.Reward);
        public Observable<Unit> CancelClicked => stateful.OnClickAsObservable(ButtonRole.Cancel);

        public void Show(MessageArgs m)
        {
            stateful.Label(TextRole.Title).SetKey(m.TitleKey);
            stateful.Label(TextRole.Body).SetKey(m.BodyKey, m.Args);
            stateful.GetButton(ButtonRole.Coins).Button.gameObject.SetActive(m.CoinCost > 0);
            // Unaffordable also drops the outline: the disabled tint is see-through.
            stateful.SetStateAsync(m.CanAfford ? StateRole.CoinsAffordable : StateRole.CoinsUnaffordable).Forget();
            stateful.Label(TextRole.CoinLabel).Format(m.CoinCost); // "msg_coins": 코인 {0}
            stateful.GetButton(ButtonRole.Reward).Button.gameObject.SetActive(m.ShowReward);
            stateful.GetImage(ImageRole.Icon).Image.gameObject.SetActive(m.Icon != null); // optional picture
            stateful.SetImageByRole(ImageRole.Icon, m.Icon);
            stateful.Label(TextRole.CancelLabel).SetKey(m.CoinCost > 0 || m.ShowReward ? "common_cancel" : "common_ok"); // "common_ok" for an info box
            FitInfoBox(m.CoinCost <= 0 && !m.ShowReward && m.Icon == null);
        }

        // An OK-only box without a picture: the Panel shrinks to the text so OK sits right under it; every other layout keeps the prefab's.
        void FitInfoBox(bool tight)
        {
            var height = bodyHeight;
            if (tight)
            {
                body.ForceMeshUpdate();
                height = Mathf.Clamp(body.preferredHeight, 80f, bodyHeight);
            }
            bodyRect.sizeDelta = new Vector2(bodyRect.sizeDelta.x, height);
            var y = tight ? -170f - height - 60f : cancelY;
            cancelRect.anchoredPosition = new Vector2(cancelRect.anchoredPosition.x, y);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, tight ? -y + cancelRect.sizeDelta.y + 60f : panelHeight);
        }
    }
}
