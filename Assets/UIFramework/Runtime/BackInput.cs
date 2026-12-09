using System;
using Cysharp.Threading.Tasks;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace UIFramework
{
    /// <summary>Routes an injected action (e.g. the UI input module's UI/Cancel: Escape, Android back) to <see cref="Navigator.BackAsync"/>.</summary>
    public sealed class BackInput : IInitializable, IDisposable
    {
        readonly InputAction cancelAction;
        readonly Navigator navigator;

        public BackInput(InputAction cancelAction, Navigator navigator)
        {
            this.cancelAction = cancelAction;
            this.navigator = navigator;
        }

        public void Initialize()
        {
            cancelAction.performed += OnBack;
            if (!cancelAction.enabled) cancelAction.Enable();
        }

        /// <summary>Unsubscribes only; never disables the action, which may be shared.</summary>
        public void Dispose() => cancelAction.performed -= OnBack;

        void OnBack(InputAction.CallbackContext _) => navigator.BackAsync().Forget();
    }
}
