using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using UnityEngine;

namespace UIFramework.Samples
{
    /// <summary>The same contract as before, implemented on a StatefulComponent: the presenter did not change.</summary>
    public sealed class ItemDetailPopupView : MonoBehaviour, IItemDetailPopupView
    {
        [SerializeField] StatefulComponent stateful;

        public Observable<bool> FavoriteChanged => stateful.OnToggleAsObservable(ItemDetailRoles.Toggles.Favorite);
        public Observable<Unit> DeleteClicked => stateful.OnClickAsObservable(ItemDetailRoles.Buttons.Delete);
        public Observable<Unit> CloseClicked => stateful.OnClickAsObservable(ItemDetailRoles.Buttons.Close);

        // Presentational only, like a toggle's checkmark: the star follows the toggle.
        void Awake() => stateful.OnToggleAsObservable(ItemDetailRoles.Toggles.Favorite).Subscribe(ApplyFavorite).AddTo(this);

        public void SetName(string name) => stateful.SetTextByRole(ItemDetailRoles.Texts.Name, name);
        public void SetQuantity(int quantity) => stateful.SetTextByRole(ItemDetailRoles.Texts.Quantity, "Quantity: " + quantity);

        public void SetFavorite(bool favorite)
        {
            stateful.GetToggleByRole(ItemDetailRoles.Toggles.Favorite).SetIsOnWithoutNotify(favorite);
            ApplyFavorite(favorite);
        }

        void ApplyFavorite(bool favorite) =>
            stateful.SetStateAsync(favorite ? ItemDetailRoles.States.Favorite : ItemDetailRoles.States.NotFavorite).Forget();
    }
}
