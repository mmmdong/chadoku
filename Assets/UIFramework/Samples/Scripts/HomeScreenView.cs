using R3;
using UnityEngine;
using UnityEngine.UI;

namespace UIFramework.Samples
{
    public sealed class HomeScreenView : MonoBehaviour, IHomeScreenView
    {
        [SerializeField] Text countText;
        [SerializeField] Button openInventoryButton;

        public Observable<Unit> OpenInventoryClicked => openInventoryButton.OnClickAsObservable();

        public void SetItemCount(int count) => countText.text = "Items: " + count;
    }
}
