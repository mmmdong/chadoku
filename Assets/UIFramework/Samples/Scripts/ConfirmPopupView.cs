using R3;
using UnityEngine;
using UnityEngine.UI;

namespace UIFramework.Samples
{
    public sealed class ConfirmPopupView : MonoBehaviour, IConfirmPopupView
    {
        [SerializeField] Text messageText;
        [SerializeField] Button yesButton;
        [SerializeField] Button noButton;

        public Observable<Unit> YesClicked => yesButton.OnClickAsObservable();
        public Observable<Unit> NoClicked => noButton.OnClickAsObservable();

        public void SetMessage(string message) => messageText.text = message;
    }
}
