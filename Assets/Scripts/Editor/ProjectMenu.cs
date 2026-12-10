using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.CSV.Columns;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Platform.Android;
using UnityEngine.Localization.Settings;
using UnityEngine.TextCore.LowLevel;
using TMPro;

namespace Nyangjari.EditorTools
{
    public static class ProjectMenu
    {
        const string LocalizationDir = "Assets/Localization";
        static readonly string[] LocaleCodes = { "ko", "en", "ja" };

        [MenuItem("Nyangjari/Build APK")]
        public static void BuildApk() => Build(false);

        [MenuItem("Nyangjari/Build APK (Dev)")]
        public static void BuildApkDev() => Build(true);

        static void Build(bool dev)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            AddressableAssetSettings.BuildPlayerContent(out var content);
            if (!string.IsNullOrEmpty(content.Error))
            {
                Fail($"Addressables content: {content.Error}");
                return;
            }

            var path = $"Builds/nyangjari-{PlayerSettings.bundleVersion}{(dev ? "-dev" : "")}.apk";
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = dev ? BuildOptions.Development : BuildOptions.None,
            });
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Nyangjari] Build succeeded: {Path.GetFullPath(path)}");
                return;
            }
            Fail($"{report.summary.result} ({report.summary.totalErrors} errors)");
        }

        static void Fail(string why)
        {
            Debug.LogError($"[Nyangjari] Build failed: {why}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        // Idempotent: creates the settings, ko/en/ja locales and the "UI" table when missing, then imports strings.csv (the source of truth).
        [MenuItem("Nyangjari/Localization/Import CSV")]
        public static void ImportLocalizationCsv()
        {
            Directory.CreateDirectory($"{LocalizationDir}/Locales");
            Directory.CreateDirectory($"{LocalizationDir}/Tables");
            AssetDatabase.Refresh();

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, $"{LocalizationDir}/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }
            var selectors = settings.GetStartupLocaleSelectors();
            if (!(selectors.Count == 3 && selectors[0] is PlayerPrefLocaleSelector && selectors[1] is SystemLocaleSelector
                  && selectors[2] is SpecificLocaleSelector { LocaleId: { Code: "en" } }))
            {
                selectors.Clear();
                selectors.Add(new PlayerPrefLocaleSelector());
                selectors.Add(new SystemLocaleSelector());
                selectors.Add(new SpecificLocaleSelector { LocaleId = "en" });
                EditorUtility.SetDirty(settings);
            }

            // strings.csv headers are plain codes (Key,ko,en,ja); the default mapping expects "Korean (ko)".
            var columns = new List<CsvColumns> { new KeyIdColumns() };
            foreach (var code in LocaleCodes)
            {
                if (LocalizationEditorSettings.GetLocale(code) == null)
                {
                    var locale = Locale.CreateLocale(new LocaleIdentifier(code));
                    AssetDatabase.CreateAsset(locale, $"{LocalizationDir}/Locales/{locale.LocaleName} ({code}).asset");
                    LocalizationEditorSettings.AddLocale(locale);
                }
                columns.Add(new LocaleColumns { LocaleIdentifier = code, FieldName = code });
            }

            var collection = LocalizationEditorSettings.GetStringTableCollection("UI")
                ?? LocalizationEditorSettings.CreateStringTableCollection("UI", $"{LocalizationDir}/Tables");
            using (var reader = new StreamReader($"{LocalizationDir}/strings.csv"))
                Csv.ImportInto(reader, collection, columns, removeMissingEntries: true);
            // Preloaded, so Boot's wait on InitializationOperation also covers the table: no flash of baked prefab text.
            foreach (var table in collection.StringTables) LocalizationEditorSettings.SetPreloadTableFlag(table, true);
            // Launcher name per device language (also silences the "Android App Info has not been configured" build warning).
            var metadata = settings.GetMetadata();
            var appInfo = metadata.GetMetadata<AppInfo>();
            if (appInfo == null) metadata.AddMetadata(appInfo = new AppInfo());
            appInfo.DisplayName.SetReference("UI", "app_name");
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Nyangjari] Imported strings.csv: {collection.SharedData.Entries.Count} keys");
        }

        // Idempotent: dynamic SDF font assets from Assets/Fonts. Jua (ko/en) is the TMP default; M PLUS Rounded (ja), then Noto KR/JP
        // cover the glyphs it lacks.
        [MenuItem("Nyangjari/Fonts/Create TMP Fonts")]
        public static void CreateTmpFonts()
        {
            var jua = EnsureFontAsset("Jua-Regular.ttf");
            jua.fallbackFontAssetTable = new List<TMP_FontAsset>
            {
                EnsureFontAsset("MPLUSRounded1c-Bold.ttf"), EnsureFontAsset("NotoSansKR-Regular.otf"), EnsureFontAsset("NotoSansJP-Regular.otf"),
            };
            EditorUtility.SetDirty(jua);

            var settings = new SerializedObject(TMP_Settings.instance);
            settings.FindProperty("m_defaultFontAsset").objectReferenceValue = jua;
            settings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("[Nyangjari] TMP fonts ready: Jua default + M PLUS Rounded, Noto KR/JP fallbacks");
        }

        static TMP_FontAsset EnsureFontAsset(string file)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var path = $"Assets/Fonts/{name} SDF.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"Assets/Fonts/{file}");
                asset = TMP_FontAsset.CreateFontAsset(font, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                asset.name = $"{name} SDF";
                AssetDatabase.CreateAsset(asset, path);
                asset.atlasTexture.name = $"{name} Atlas";
                asset.material.name = $"{name} Material";
                AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            var so = new SerializedObject(asset);
            so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = true;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
