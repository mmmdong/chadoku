using System.Collections;
using NUnit.Framework;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
#endif

namespace Nyangjari.Tests
{
    // Loads strings from the built Addressables catalog ("Use Existing Build"), i.e. what the APK ships.
    public class AddressablesBuiltContentTests : IPrebuildSetup, IPostBuildCleanup
    {
        const string PrevPlayModeKey = "Nyangjari.PrevPlayModeBuilder";

        public void Setup()
        {
#if UNITY_EDITOR
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            SessionState.SetInt(PrevPlayModeKey, settings.ActivePlayModeDataBuilderIndex);
            AddressableAssetSettings.BuildPlayerContent(out var result);
            Assert.IsTrue(string.IsNullOrEmpty(result.Error), result.Error);
            settings.ActivePlayModeDataBuilderIndex = settings.DataBuilders.FindIndex(b => b is BuildScriptPackedPlayMode);
#endif
        }

        public void Cleanup()
        {
#if UNITY_EDITOR
            AddressableAssetSettingsDefaultObject.Settings.ActivePlayModeDataBuilderIndex = SessionState.GetInt(PrevPlayModeKey, 0);
#endif
        }

        [UnityTest, Explicit("Builds Addressables content")]
        public IEnumerator LocalizedStringLoadsFromBuiltContent()
        {
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("ko");
            yield return LocalizationSettings.InitializationOperation;
            Assert.AreEqual("냥자리", LocalizationSettings.StringDatabase.GetLocalizedString("UI", "app_name"));
        }
    }
}
