using System;
using R3;

namespace UIFramework.Samples
{
    public interface IHomeScreenView : IScreenView
    {
        Observable<Unit> OpenInventoryClicked { get; }
        void SetItemCount(int count);
    }

    public interface IInventoryScreenView : IScreenView
    {
        Observable<Unit> AddClicked { get; }
        Observable<Unit> RemoveClicked { get; }
        Observable<(int Index, ItemData Item)> ItemClicked { get; }

        /// <summary>The one Passive View exception: a model-owned list handed over for binding only.</summary>
        IDisposable BindItems(ReactiveList<ItemData> items);

        void ScrollTo(int index);
        void PlayAddEffect();
    }

    public interface IItemDetailPopupView : IPopupView
    {
        Observable<bool> FavoriteChanged { get; }
        Observable<Unit> DeleteClicked { get; }
        Observable<Unit> CloseClicked { get; }
        void SetName(string name);
        void SetQuantity(int quantity);
        void SetFavorite(bool favorite);
    }

    public interface IConfirmPopupView : IPopupView
    {
        Observable<Unit> YesClicked { get; }
        Observable<Unit> NoClicked { get; }
        void SetMessage(string message);
    }
}
