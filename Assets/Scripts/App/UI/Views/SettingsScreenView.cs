using System.Linq;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    public sealed class SettingsScreenView : MonoBehaviour, ISettingsScreenView
    {
        static readonly Color LangOn = new Color(1f, 0.78f, 0.35f, 1f);
        static readonly string[] Codes = { "ko", "en", "ja" };

        [SerializeField] Button backButton;
        [SerializeField] Button[] languageButtons = new Button[3]; // ko, en, ja
        [SerializeField] Toggle[] toggles = new Toggle[5];         // SettingToggle order
        [SerializeField] TMP_Text versionText;

        public Observable<Unit> BackClicked => backButton.OnClickAsObservable();
        public Observable<string> LanguageClicked => Observable.Merge(languageButtons.Select((b, i) => b.OnClickAsObservable().Select(_ => Codes[i])));
        public Observable<(SettingToggle, bool)> ToggleChanged =>
            Observable.Merge(toggles.Select((t, i) => t.onValueChanged.AsObservable().Select(on => ((SettingToggle)i, on))));

        public void SetLanguage(string code)
        {
            for (var i = 0; i < languageButtons.Length; i++) languageButtons[i].image.color = Codes[i] == code ? LangOn : Color.white;
        }

        public void SetToggle(SettingToggle toggle, bool on) => toggles[(int)toggle].SetIsOnWithoutNotify(on);

        public void SetVersion(string version) => versionText.text = version;
    }
}
