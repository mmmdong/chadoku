using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DG.Tweening;
using NUnit.Framework;
using Nyangjari.App;
using Nyangjari.Core;
using StatefulUI.Runtime.Core;
using TMPro;
using UIFramework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;

namespace Nyangjari.Tests
{
    public class ProjectTests
    {
        const string UiPrefabs = "Assets/Prefabs/UI";

        /// <summary>Dynamic-text convention: a TMP_Text whose object name ends with this is set by code (or is a language-neutral glyph) and needs no LocalizeStringEvent.</summary>
        const string DynamicSuffix = "_Dyn";
        [Test]
        public void PlayerSettings_MatchSpec()
        {
            Assert.AreEqual("냥자리", PlayerSettings.productName);
            Assert.AreEqual("Chadoku", PlayerSettings.companyName);
            Assert.AreEqual("com.chadoku.nyangjari", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.AreEqual("0.1.0", PlayerSettings.bundleVersion);
            Assert.AreEqual(1, PlayerSettings.Android.bundleVersionCode);
        }

        [Test]
        public void Localization_AllKeysHaveKoEnJa()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            Assert.IsNotNull(collection, "UI string table collection missing; run Nyangjari/Localization/Import CSV");
            Assert.IsNotEmpty(collection.SharedData.Entries);
            foreach (var code in new[] { "ko", "en", "ja" })
            {
                var table = collection.GetTable(code) as StringTable;
                Assert.IsNotNull(table, $"No {code} table");
                foreach (var key in collection.SharedData.Entries)
                    Assert.IsFalse(string.IsNullOrEmpty(table.GetEntry(key.Id)?.Value), $"{key.Key} has no {code} value");
            }
        }

        [Test]
        public void Sfx_FiveClipsAssigned_Under1500ms()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfigAsset>("Assets/Content/GameConfig.asset");
            var clips = new[] { config.sfxPlace, config.sfxX, config.sfxWrong, config.sfxClear, config.sfxBox };
            var names = new[] { "place", "x", "wrong", "clear", "box" };
            for (var i = 0; i < clips.Length; i++)
            {
                Assert.IsNotNull(clips[i], $"sfx{names[i]} unassigned; run Nyangjari/Audio/Synthesize SFX");
                Assert.AreEqual($"sfx_{names[i]}", clips[i].name);
                Assert.Less(clips[i].length, 1.5f, clips[i].name);
            }
        }

        [Test]
        public void ClearDelay_InSpecRange()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfigAsset>("Assets/Content/GameConfig.asset");
            Assert.That(config.clearDelay, Is.InRange(1f, 2f), "the spec's clear celebration lasts 1-2 s");
        }

        [Test]
        public void DOTweenModules_Referenceable()
        {
            Action fade = () => ((CanvasGroup)null).DOFade(0f, 1f); // compile-time check only
            Assert.IsNotNull(fade);
        }

        [Test]
        public void Fonts_RenderKoEnJa()
        {
            const string text = "냥자리 / Nyangjari / ニャン座 · …"; // "·" and "…" come from a fallback (Jua lacks them)
            var go = new GameObject("fontTest", typeof(RectTransform));
            try
            {
                var label = go.AddComponent<TextMeshProUGUI>();
                Assert.AreEqual("Jua-Regular SDF", label.font.name);
                label.text = text;
                label.ForceMeshUpdate();
                Assert.IsTrue(label.font.HasCharacters(text, out uint[] missing, true, true), $"missing codepoints: {(missing == null ? "" : string.Join(",", missing))}");
                LogAssert.NoUnexpectedReceived();
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void ViewRegistry_HasPrefabForEveryViewContract()
        {
            var registry = AssetDatabase.LoadAssetAtPath<ViewRegistry>($"{UiPrefabs}/ViewRegistry.asset");
            Assert.IsNotNull(registry);
            var contracts = typeof(Game).Assembly.GetTypes()
                .Where(t => t.IsInterface && (typeof(IScreenView).IsAssignableFrom(t) || typeof(IPopupView).IsAssignableFrom(t)))
                .ToArray();
            Assert.IsNotEmpty(contracts);
            foreach (var contract in contracts)
                Assert.IsNotNull(registry.Find(contract), $"No prefab in ViewRegistry has a {contract.Name} on its root");
        }

        /// <summary>Every View reaches its buttons, texts, images, toggles, objects and states through its root StatefulComponent (UIFramework.StatefulUI roles).</summary>
        [Test]
        public void ViewPrefabs_UseStatefulComponent()
        {
            var views = typeof(Game).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(t) && (typeof(IScreenView).IsAssignableFrom(t) || typeof(IPopupView).IsAssignableFrom(t)))
                .Append(typeof(DayCellView))
                .ToHashSet();
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabs }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var view in root.GetComponents<MonoBehaviour>().Where(v => v != null && views.Contains(v.GetType())))
                {
                    views.Remove(view.GetType());
                    var c = root.GetComponent<StatefulComponent>();
                    Assert.IsNotNull(c, $"{path}: no StatefulComponent on the root");
                    Assert.AreSame(c, new SerializedObject(view).FindProperty("stateful")?.objectReferenceValue, $"{path}: {view.GetType().Name}.stateful");
                    Assert.IsFalse(c.LocalizeOnEnable, $"{path}: Unity Localization fills the labels (StatefulUI's own would write ---)");
                    // Role 0 (Unknown) entries are StatefulUI's editor auto-collect of unreferenced children: harmless, skipped.
                    void Check(bool ok, string what) => Assert.IsTrue(ok, $"{path}: {what} is empty");
                    foreach (var r in c.Buttons.Where(r => r.Role != 0)) Check(r.Button != null, $"button {(ButtonRole)r.Role}");
                    foreach (var r in c.Texts.Where(r => r.Role != 0)) Check(r.TMP != null && !r.Localize, $"text {(TextRole)r.Role} (or Localize is on)");
                    foreach (var r in c.Images.Where(r => r.Role != 0)) Check(r.Image != null, $"image {(ImageRole)r.Role}");
                    foreach (var r in c.Toggles.Where(r => r.Role != 0)) Check(r.Toggle != null, $"toggle {(ToggleRole)r.Role}");
                    foreach (var r in c.Objects.Where(r => r.Role != 0)) Check(r.Object != null, $"object {(ObjectRole)r.Role}");
                    foreach (var s in c.States) Check(s.Role != 0 && s.Description.Count > 0 && s.Description.All(d => !d.IsEmpty), $"state {(StateRole)s.Role}");
                }
            }
            Assert.IsEmpty(views, "views without a prefab under " + UiPrefabs);
        }

        [Test]
        public void PrefabTexts_LocalizedOrDynamic()
        {
            var shared = LocalizationEditorSettings.GetStringTableCollection("UI").SharedData;
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabs });
            Assert.IsNotEmpty(guids);
            foreach (var path in guids.Select(AssetDatabase.GUIDToAssetPath))
            foreach (var text in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name.EndsWith(DynamicSuffix)) continue;
                var where = $"{path} › {text.name}";
                var localize = text.GetComponent<LocalizeStringEvent>();
                Assert.IsNotNull(localize, $"{where}: add a LocalizeStringEvent or name it *{DynamicSuffix}");
                Assert.IsNotNull(shared.GetEntryFromReference(localize.StringReference.TableEntryReference), $"{where}: key not in the UI table");
                Assert.AreEqual(1, localize.OnUpdateString.GetPersistentEventCount(), $"{where}: OnUpdateString not wired");
                Assert.AreSame(text, localize.OnUpdateString.GetPersistentTarget(0), $"{where}: OnUpdateString targets another object");
            }
        }

        [Test]
        public void ArtCatalog_AllSpritesAssigned()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfigAsset>("Assets/Content/GameConfig.asset");
            Assert.AreEqual(30, config.catSprites.Length);
            Assert.AreEqual(24, config.furnitureSprites.Length);
            Assert.AreEqual(3, config.eventBanners.Length);
            foreach (var group in new[] { config.catSprites, config.furnitureSprites, config.eventBanners })
                Assert.IsTrue(group.All(s => s != null), "Missing sprite; run Nyangjari/Art/Generate Placeholders");
            Assert.IsNotNull(config.roomBase);
            Assert.IsNotNull(config.mascotCheer, "mascotCheer unassigned");
            Assert.IsNotNull(config.mascotThink, "mascotThink unassigned");
            foreach (var field in typeof(IconSet).GetFields())
                Assert.IsNotNull(field.GetValue(config.icons), $"icons.{field.Name} unassigned");
            Assert.AreEqual(CatRarity.Common, GameConfigAsset.RarityOf(19));
            Assert.AreEqual(CatRarity.Rare, GameConfigAsset.RarityOf(26));
            Assert.AreEqual(CatRarity.Limited, GameConfigAsset.RarityOf(29));
            Assert.IsNotNull(PlayerSettings.GetIcons(NamedBuildTarget.Unknown, UnityEditor.IconKind.Application)[0], "default app icon unset");
        }

        [Test]
        public void Palettes_Have11DistinctColors()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfigAsset>("Assets/Content/GameConfig.asset");
            foreach (var (name, palette) in new[] { ("paletteNormal", config.paletteNormal), ("paletteCvd", config.paletteCvd) })
            {
                Assert.AreEqual(11, palette.Length, name);
                for (var a = 0; a < palette.Length; a++)
                for (var b = a + 1; b < palette.Length; b++)
                {
                    var (ca, cb) = (palette[a], palette[b]);
                    var distance = Mathf.Sqrt((ca.r - cb.r) * (ca.r - cb.r) + (ca.g - cb.g) * (ca.g - cb.g) + (ca.b - cb.b) * (ca.b - cb.b));
                    Assert.Greater(distance, 0.07f, $"{name}[{a}] and [{b}] look alike"); // RGB 0..1; the normal palette's closest pair is 0.08
                }
            }
        }

        /// <summary>AC-C9: fully offline, so no game script may touch the network.</summary>
        [Test]
        public void NoNetworkApis()
        {
            var banned = new Regex(@"UnityWebRequest|HttpClient|\bWWW\b|System\.Net\b|Socket|Application\.OpenURL");
            var hits = (from file in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories)
                        from line in File.ReadAllLines(file)
                        where banned.IsMatch(line)
                        select $"{file}: {line.Trim()}").ToArray();
            Assert.IsEmpty(hits, string.Join("\n", hits));
        }

        /// <summary>AC-U6: UI text lives in the localization tables; a Hangul syllable in code (outside comments) is a hard-coded string.</summary>
        [Test]
        public void NoHangulLiteralsInScripts()
        {
            var comments = new Regex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline);
            var hangul = new Regex("[가-힣]");
            var hits = Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories)
                .Where(file => hangul.IsMatch(comments.Replace(File.ReadAllText(file), "")))
                .ToArray();
            Assert.IsEmpty(hits, "Hangul literal outside comments in:\n" + string.Join("\n", hits));
        }

        [Test]
        public void Localization_AndroidAppInfoUsesAppName()
        {
            var info = LocalizationEditorSettings.ActiveLocalizationSettings.GetMetadata().GetMetadata<UnityEngine.Localization.Platform.Android.AppInfo>();
            Assert.IsNotNull(info, "run Nyangjari/Localization/Import CSV");
            Assert.AreEqual("app_name", info.DisplayName.TableEntryReference.Key);
        }

        [TestCase("LobbyScreen")]
        [TestCase("PuzzleScreen")]
        public void BannerSpace_EmptyInLobbyAndPuzzle(string screen)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiPrefabs}/Screens/{screen}.prefab");
            Assert.IsNotNull(prefab);
            var banner = prefab.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "BannerSpace");
            Assert.AreEqual(0f, banner.anchorMin.y, "BannerSpace must sit at the bottom");
            Assert.AreEqual(0f, banner.anchorMax.y, "BannerSpace must sit at the bottom");
            Assert.GreaterOrEqual(banner.rect.height, 140f);
            Assert.AreEqual(0, banner.childCount);
        }
    }
}
