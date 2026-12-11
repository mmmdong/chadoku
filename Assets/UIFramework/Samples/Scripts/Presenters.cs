using Cysharp.Threading.Tasks;
using R3;

namespace UIFramework.Samples
{
    public sealed class HomeScreenPresenter : Presenter
    {
        readonly IHomeScreenView view;
        readonly InventoryModel model;
        readonly Navigator navigator;

        public HomeScreenPresenter(IHomeScreenView view, InventoryModel model, Navigator navigator)
        {
            this.view = view;
            this.model = model;
            this.navigator = navigator;
        }

        public override void Initialize()
        {
            Disposables.Add(model.ItemCount.Subscribe(view.SetItemCount));
            Disposables.Add(view.OpenInventoryClicked.Subscribe(_ => navigator.PushAsync<IInventoryScreenView>().Forget()));
        }
    }

    public sealed class InventoryScreenPresenter : Presenter
    {
        readonly IInventoryScreenView view;
        readonly InventoryModel model;
        readonly Navigator navigator;

        public InventoryScreenPresenter(IInventoryScreenView view, InventoryModel model, Navigator navigator)
        {
            this.view = view;
            this.model = model;
            this.navigator = navigator;
        }

        public override void Initialize()
        {
            Disposables.Add(view.BindItems(model.Items));
            Disposables.Add(view.AddClicked.Subscribe(_ =>
            {
                model.Add();
                view.ScrollTo(model.Items.Count - 1);
                view.PlayAddEffect();
            }));
            Disposables.Add(view.RemoveClicked.Subscribe(_ => model.RemoveFirst()));
            Disposables.Add(view.ItemClicked.Subscribe(e =>
                navigator.ShowPopupAsync<IItemDetailPopupView, ItemData, Unit>(e.Item).Forget()));
        }
    }

    public sealed class ItemDetailPopupPresenter : Presenter
    {
        readonly IItemDetailPopupView view;
        readonly ItemData item;
        readonly PopupResult<Unit> result;
        readonly InventoryModel model;
        readonly Navigator navigator;

        public ItemDetailPopupPresenter(IItemDetailPopupView view, ItemData item, PopupResult<Unit> result, InventoryModel model, Navigator navigator)
        {
            this.view = view;
            this.item = item;
            this.result = result;
            this.model = model;
            this.navigator = navigator;
        }

        public override void Initialize()
        {
            // Sets every display field: the view may be pooled.
            view.SetName(item.Name);
            view.SetQuantity(item.Quantity);
            view.SetFavorite(item.Favorite);
            Disposables.Add(view.FavoriteChanged.Subscribe(v => model.SetFavorite(item.Id, v)));
            Disposables.Add(view.CloseClicked.Subscribe(_ => result.Complete(Unit.Default)));
            Disposables.Add(view.DeleteClicked.Subscribe(_ => DeleteAsync().Forget()));
        }

        async UniTaskVoid DeleteAsync()
        {
            if (await navigator.ShowPopupAsync<IConfirmPopupView, string, bool>($"Delete {item.Name}?"))
            {
                model.Remove(item.Id);
                result.Complete(Unit.Default);
            }
        }
    }

    /// <summary>Yes → true, No → false; Back closes it with default (false).</summary>
    public sealed class ConfirmPopupPresenter : Presenter
    {
        readonly IConfirmPopupView view;
        readonly string message;
        readonly PopupResult<bool> result;

        public ConfirmPopupPresenter(IConfirmPopupView view, string message, PopupResult<bool> result)
        {
            this.view = view;
            this.message = message;
            this.result = result;
        }

        public override void Initialize()
        {
            view.SetMessage(message);
            Disposables.Add(view.YesClicked.Subscribe(_ => result.Complete(true)));
            Disposables.Add(view.NoClicked.Subscribe(_ => result.Complete(false)));
        }
    }
}
