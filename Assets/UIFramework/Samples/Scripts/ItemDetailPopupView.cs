using R3;
using UnityEngine;
using UnityEngine.UI;

namespace UIFramework.Samples
{
    public sealed class ItemDetailPopupView : MonoBehaviour, IItemDetailPopupView
    {
        [SerializeField] Text nameText;
        [SerializeField] Text quantityText;
        [SerializeField] Toggle favoriteToggle;
        [SerializeField] Button deleteButton;
        [SerializeField] Button closeButton;

        // Not Toggle.OnValueChangedAsObservable: that one emits the current value on subscribe.
        public Observable<bool> FavoriteChanged => favoriteToggle.onValueChanged.AsObservable();
        public Observable<Unit> DeleteClicked => deleteButton.OnClickAsObservable();
        public Observable<Unit> CloseClicked => closeButton.OnClickAsObservable();

        public void SetName(string name) => nameText.text = name;
        public void SetQuantity(int quantity) => quantityText.text = "Quantity: " + quantity;
        public void SetFavorite(bool favorite) => favoriteToggle.SetIsOnWithoutNotify(favorite);
    }
}
