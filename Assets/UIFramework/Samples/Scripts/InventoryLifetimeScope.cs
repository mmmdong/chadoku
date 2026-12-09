using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using VContainer;
using VContainer.Unity;

namespace UIFramework.Samples
{
    public sealed class InventoryLifetimeScope : LifetimeScope
    {
        [SerializeField] ViewRegistry registry;
        [SerializeField] RectTransform screenLayer;
        [SerializeField] RectTransform popupLayer;
        [SerializeField] InputSystemUIInputModule uiInput;

        protected override void Configure(IContainerBuilder builder)
        {
            // Fallback when the module's actions are not assigned yet; makes no execution-order assumption.
            if (uiInput.cancel == null || uiInput.cancel.action == null) uiInput.AssignDefaultActions();

            builder.RegisterInstance(registry);
            builder.Register<IViewLoader, RegistryViewLoader>(Lifetime.Singleton);
            builder.RegisterInstance(new UILayers(screenLayer, popupLayer));
            builder.Register<Navigator>(Lifetime.Singleton);
            builder.RegisterEntryPoint<BackInput>().WithParameter(uiInput.cancel.action);
            builder.Register<InventoryModel>(Lifetime.Singleton);

            builder.RegisterView<IHomeScreenView, HomeScreenPresenter>();
            builder.RegisterView<IInventoryScreenView, InventoryScreenPresenter>();
            builder.RegisterView<IItemDetailPopupView, ItemDetailPopupPresenter>();
            builder.RegisterView<IConfirmPopupView, ConfirmPopupPresenter>();

            builder.RegisterEntryPoint<InventoryEntryPoint>();
        }
    }

    public sealed class InventoryEntryPoint : IStartable
    {
        readonly Navigator navigator;

        public InventoryEntryPoint(Navigator navigator) => this.navigator = navigator;

        public void Start() => navigator.PushAsync<IHomeScreenView>().Forget();
    }
}
