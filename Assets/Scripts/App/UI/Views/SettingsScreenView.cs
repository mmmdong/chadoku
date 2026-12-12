using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using R3;
using StatefulUI.Runtime.Core;
using UIFramework;
using UnityEngine;

namespace Nyangjari.App
{
    public sealed class SettingsScreenView : MonoBehaviour, ISettingsScreenView
    {
        static readonly string[] Codes = { "ko", "en", "ja" };
        static readonly ButtonRole[] LanguageButtons = { ButtonRole.LangKo, ButtonRole.LangEn, ButtonRole.LangJa };
        static readonly StateRole[] LanguageStates = { StateRole.LanguageKo, StateRole.LanguageEn, StateRole.LanguageJa }; // the chosen one is orange
        static readonly ToggleRole[] Toggles =
            { ToggleRole.AutoX, ToggleRole.Colorblind, ToggleRole.Haptics, ToggleRole.Notifications, ToggleRole.Sound }; // SettingToggle order

        [SerializeField] StatefulComponent stateful;

        public Observable<Unit> BackClicked => stateful.OnClickAsObservable(ButtonRole.Back);
        public Observable<Unit> TutorialClicked => stateful.OnClickAsObservable(ButtonRole.Tutorial);
        public Observable<string> LanguageClicked =>
            Observable.Merge(LanguageButtons.Select((role, i) => stateful.OnClickAsObservable(role).Select(_ => Codes[i])));
        public Observable<(SettingToggle, bool)> ToggleChanged =>
            Observable.Merge(Toggles.Select((role, i) => stateful.OnToggleAsObservable(role).Select(on => ((SettingToggle)i, on))));

        public void SetLanguage(string code)
        {
            var i = Array.IndexOf(Codes, code);
            if (i >= 0) stateful.SetStateAsync(LanguageStates[i]).Forget();
        }

        public void SetToggle(SettingToggle toggle, bool on) => stateful.GetToggleByRole(Toggles[(int)toggle]).SetIsOnWithoutNotify(on);

        public void SetVersion(string version) => stateful.SetTextByRole(TextRole.Version, version);
    }
}
