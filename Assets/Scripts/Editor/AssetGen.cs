using System;
using System.IO;
using Nyangjari.App;
using UnityEditor;
using UnityEngine;
using UnityEditor.Build;
using static UnityEngine.Mathf;

namespace Nyangjari.EditorTools
{
    /// <summary>
    /// Placeholder art, drawn in code at the FINAL asset paths. Files that already exist are skipped, so later art can overwrite the
    /// bytes in place and keep the .meta (GUID + import settings). To regenerate a placeholder, delete its png first.
    /// </summary>
    public static class AssetGen
    {
        const string Root = "Assets/Art";
        const string ConfigPath = "Assets/Content/GameConfig.asset";
        static readonly string[] Slots = { "wallpaper", "floor", "window", "sofa", "cattower", "rug", "plant", "lamp" };
        // (file, GameConfigAsset.icons field)
        static readonly string[][] Icons =
        {
            new[] { "heart", "heart" }, new[] { "heart_empty", "heartEmpty" }, new[] { "coin", "coin" }, new[] { "x_mark", "xMark" },
            new[] { "undo", "undo" }, new[] { "hint_x", "hintX" }, new[] { "hint_cat", "hintCat" }, new[] { "hint_think", "hintThink" },
            new[] { "play_triangle", "playTriangle" }, new[] { "lock", "padlock" }, new[] { "stamp", "stamp" }, new[] { "box", "box" },
            new[] { "settings", "settings" }, new[] { "back", "back" },
        };

        [MenuItem("Nyangjari/Art/Generate Placeholders")]
        public static void Generate()
        {
            for (var i = 0; i < GameConfigAsset.CatCount; i++) Gen($"{Root}/Cats/cat_{i:00}.png", 512, 512, 512, () => DrawCat(i));
            for (var s = 0; s < Slots.Length; s++)
            for (var i = 0; i < 3; i++)
                Gen($"{Root}/Furniture/{Slots[s]}_{i}.png", 512, 512, 512, () => DrawFurniture(s, i));
            Gen($"{Root}/Room/room_base.png", 1024, 1024, 1024, DrawRoom);
            for (var i = 0; i < 3; i++) Gen($"{Root}/Events/event_banner_{i}.png", 1024, 512, 1024, () => DrawBanner(i));
            foreach (var icon in Icons) Gen($"{Root}/Icons/{icon[0]}.png", 128, 128, 256, () => DrawIcon(icon[0]));
            Gen($"{Root}/Icons/cat_head.png", 128, 128, 256, () => DrawIcon("cat_head")); // referenced by the PuzzleScreen prefab, not the config
            Gen($"{Root}/AppIcon/app_icon.png", 1024, 1024, 1024, DrawAppIcon);

            AssignConfig();
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/AppIcon/app_icon.png") }, UnityEditor.IconKind.Application);
            AssetDatabase.SaveAssets();
            Debug.Log("[Nyangjari] Placeholder art ready");
        }

        static void AssignConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfigAsset>(ConfigPath);
            var so = new SerializedObject(config);
            Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
            void SetArray(string prop, Func<int, string> path, int n)
            {
                var arr = so.FindProperty(prop);
                arr.arraySize = n;
                for (var i = 0; i < n; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = Load(path(i));
            }
            SetArray("catSprites", i => $"{Root}/Cats/cat_{i:00}.png", GameConfigAsset.CatCount);
            SetArray("furnitureSprites", i => $"{Root}/Furniture/{Slots[i / 3]}_{i % 3}.png", Slots.Length * 3);
            SetArray("eventBanners", i => $"{Root}/Events/event_banner_{i}.png", 3);
            so.FindProperty("roomBase").objectReferenceValue = Load($"{Root}/Room/room_base.png");
            foreach (var icon in Icons) so.FindProperty($"icons.{icon[1]}").objectReferenceValue = Load($"{Root}/Icons/{icon[0]}.png");
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(config);
        }

        // Writes the png once and configures its Sprite import once; existing files are never touched.
        static void Gen(string path, int w, int h, int maxSize, Func<Canvas> draw)
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var canvas = draw();
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(canvas.Px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = maxSize;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ---------------------------------------------------------------- sfx
        const int SampleRate = 44100;
        static readonly string[] SfxNames = { "place", "x", "wrong", "clear", "box", "click" };

        /// <summary>Sine + ADSR WAVs (16-bit mono 44.1 kHz, -3 dB peak) at Assets/Audio/sfx_*.wav, assigned to the GameConfig clip slots. Regenerating is fine.</summary>
        [MenuItem("Nyangjari/Audio/Synthesize SFX")]
        public static void SynthesizeSfx()
        {
            Directory.CreateDirectory("Assets/Audio");
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameConfigAsset>(ConfigPath));
            foreach (var name in SfxNames)
            {
                var path = $"Assets/Audio/sfx_{name}.wav";
                WriteWav(path, Synth(name));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var sample = importer.defaultSampleSettings;
                sample.loadType = AudioClipLoadType.DecompressOnLoad;
                sample.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = sample;
                importer.forceToMono = true;
                importer.SaveAndReimport();
                so.FindProperty("sfx" + char.ToUpperInvariant(name[0]) + name.Substring(1)).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("[Nyangjari] SFX ready");
        }

        static float[] Synth(string name)
        {
            float[] buf;
            switch (name)
            {
                case "place": // soft pop: rising two-tone, 120 ms
                    buf = new float[SampleRate * 12 / 100];
                    Note(buf, 0f, .07f, 660f, 660f, 1f, .004f, .02f, .6f, .03f);
                    Note(buf, .05f, .07f, 990f, 990f, 1f, .004f, .02f, .6f, .03f);
                    break;
                case "x": // tiny tick, 60 ms
                    buf = new float[SampleRate * 6 / 100];
                    Note(buf, 0f, .06f, 1100f, 900f, 1f, .002f, .02f, .2f, .03f);
                    break;
                case "wrong": // low double buzz, 250 ms (two detuned sines beat against each other)
                    buf = new float[SampleRate * 25 / 100];
                    foreach (var start in new[] { 0f, .14f })
                    {
                        Note(buf, start, .11f, 150f, 140f, .6f, .005f, .02f, .8f, .03f);
                        Note(buf, start, .11f, 157f, 147f, .6f, .005f, .02f, .8f, .03f);
                    }
                    break;
                case "click": // soft bubble pop for buttons, 70 ms
                    buf = new float[SampleRate * 7 / 100];
                    Note(buf, 0f, .07f, 700f, 1300f, 1f, .002f, .02f, .3f, .04f);
                    break;
                case "clear": // C-E-G-C arpeggio, 900 ms
                    buf = new float[SampleRate * 9 / 10];
                    var notes = new[] { 523.25f, 659.25f, 783.99f, 1046.5f };
                    for (var i = 0; i < notes.Length; i++)
                        Note(buf, i * .15f, i < 3 ? .3f : .45f, notes[i], notes[i], 1f, .005f, .06f, .5f, i < 3 ? .2f : .3f);
                    break;
                default: // box: staggered sparkle chord + high twinkles, 1200 ms
                    buf = new float[SampleRate * 12 / 10];
                    var chord = new[] { 523.25f, 659.25f, 783.99f, 1046.5f };
                    for (var i = 0; i < chord.Length; i++)
                        Note(buf, i * .04f, 1.2f - i * .04f, chord[i], chord[i], .5f, .01f, .1f, .5f, .6f);
                    var twinkle = new[] { 2093f, 2637f, 3136f };
                    for (var i = 0; i < twinkle.Length; i++)
                        Note(buf, .15f + i * .12f, .25f, twinkle[i], twinkle[i], .3f, .003f, .05f, .3f, .15f);
                    break;
            }
            var peak = 0f;
            foreach (var v in buf) peak = Max(peak, Abs(v));
            var gain = Pow(10f, -3f / 20f) / peak; // -3 dB full-scale peak
            for (var i = 0; i < buf.Length; i++) buf[i] *= gain;
            return buf;
        }

        // Adds one sine note (frequency glides f0 -> f1) with an ADSR envelope over `len` seconds; the release ends at `len`.
        static void Note(float[] buf, float start, float len, float f0, float f1, float amp, float a, float d, float sustain, float r)
        {
            var from = RoundToInt(start * SampleRate);
            var n = Min(RoundToInt(len * SampleRate), buf.Length - from);
            var phase = 0.0;
            for (var i = 0; i < n; i++)
            {
                var t = (float)i / SampleRate;
                phase += 2.0 * PI * Lerp(f0, f1, t / len) / SampleRate;
                var env = t < a ? t / a : t < a + d ? 1f - (1f - sustain) * (t - a) / d : t < len - r ? sustain : sustain * Max(0f, (len - t) / r);
                buf[from + i] += amp * env * (float)System.Math.Sin(phase);
            }
        }

        static void WriteWav(string path, float[] samples)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                var bytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + bytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1); // PCM
                w.Write((short)1); // mono
                w.Write(SampleRate);
                w.Write(SampleRate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(bytes);
                foreach (var v in samples) w.Write((short)RoundToInt(v * 32767f));
            }
        }

        // ---------------------------------------------------------------- cats
        // One silhouette (head, 2 ears, body, tail) reused with variants: commons solid, rares patterned + bell, limited with an accessory.
        static Sd CatSd() => Union(Circle(.5f, .62f, .2f), Tri(.31f, .72f, .30f, .95f, .47f, .80f), Tri(.69f, .72f, .70f, .95f, .53f, .80f),
            Ellipse(.5f, .31f, .27f, .30f), Cap(.74f, .14f, .90f, .28f, .05f), Cap(.90f, .28f, .86f, .50f, .045f));

        static void Eyes(Canvas c, Color body, float cx = .5f, float cy = .5f, float s = 1f)
        {
            var light = Color.Lerp(body, Color.white, .75f);
            c.Fill(Place(Circle(.42f, .65f, .032f), cx, cy, s), light);
            c.Fill(Place(Circle(.58f, .65f, .032f), cx, cy, s), light);
        }

        static void PlainCat(Canvas c, float cx, float cy, float s, Color col)
        {
            c.Fill(Place(CatSd(), cx, cy, s), col);
            Eyes(c, col, cx, cy, s);
        }

        static readonly Color[][] Rares =
        {   // base, mark, bell
            new[] { Rgb(.95f, .62f, .28f), Rgb(.72f, .40f, .15f), Rgb(.9f, .3f, .3f) },
            new[] { Rgb(.62f, .55f, .50f), Rgb(.28f, .24f, .24f), Rgb(1f, .8f, .25f) },
            new[] { Rgb(.35f, .45f, .62f), Rgb(.62f, .72f, .90f), Rgb(1f, .8f, .25f) },
            new[] { Rgb(.25f, .60f, .58f), Rgb(.12f, .38f, .40f), Rgb(.95f, .5f, .6f) },
            new[] { Rgb(.85f, .45f, .55f), Rgb(.60f, .20f, .35f), Rgb(1f, .85f, .3f) },
            new[] { Rgb(.50f, .33f, .25f), Rgb(.85f, .65f, .40f), Rgb(.4f, .7f, .95f) },
            new[] { Rgb(.28f, .28f, .34f), Rgb(.97f, .95f, .88f), Rgb(.9f, .3f, .3f) },
        };
        static readonly string[] RarePattern = { "stripe", "spot", "two", "stripe", "spot", "two", "patch" };

        static Canvas DrawCat(int i)
        {
            var c = new Canvas(512, 512);
            var cat = CatSd();
            if (i < 20)
            {
                var even = i % 2 == 0;
                PlainCat(c, .5f, .5f, 1f, Color.HSVToRGB(i / 20f, even ? .55f : .35f, even ? .55f : .70f));
            }
            else if (i < 27)
            {
                var col = Rares[i - 20];
                c.Fill(cat, col[0]);
                switch (RarePattern[i - 20])
                {
                    case "stripe":
                        for (var t = 0; t < 4; t++) c.Fill(Box(.5f, .12f + .1f * t, .4f, .022f), col[1], cat);
                        foreach (var dx in new[] { -.05f, 0f, .05f }) c.Fill(Box(.5f + dx, .79f, .012f, .05f), col[1], cat);
                        break;
                    case "spot":
                        c.Fill(Union(Circle(.4f, .3f, .06f), Circle(.6f, .2f, .05f), Circle(.6f, .42f, .045f), Circle(.62f, .70f, .05f)), col[1], cat);
                        break;
                    case "two":
                        c.Fill(Box(.25f, .5f, .25f, .5f), col[1], cat);
                        break;
                    default:
                        c.Fill(Union(Ellipse(.5f, .25f, .13f, .18f), Ellipse(.5f, .55f, .09f, .06f)), col[1], cat);
                        break;
                }
                Eyes(c, col[0]);
                c.Fill(Circle(.5f, .44f, .035f), col[2]); // bell
            }
            else
            {
                var k = i - 27;
                var base_ = new[] { Rgb(.45f, .30f, .62f), Rgb(.22f, .32f, .55f), Rgb(.28f, .48f, .45f) }[k];
                c.Fill(cat, base_);
                Eyes(c, base_);
                if (k == 0) // ribbon bow
                {
                    var rose = Rgb(1f, .55f, .7f);
                    c.Fill(Union(Tri(.5f, .44f, .35f, .52f, .35f, .36f), Tri(.5f, .44f, .65f, .52f, .65f, .36f), Circle(.5f, .44f, .035f)), rose);
                }
                else if (k == 1) // crown
                {
                    var gold = Rgb(1f, .82f, .25f);
                    c.Fill(Union(Box(.5f, .83f, .09f, .025f), Tri(.41f, .84f, .43f, .95f, .46f, .84f), Tri(.46f, .84f, .5f, .97f, .54f, .84f), Tri(.54f, .84f, .57f, .95f, .59f, .84f)), gold);
                }
                else // scarf
                {
                    c.Fill(Union(Box(.5f, .45f, .19f, .05f, .04f), Box(.62f, .33f, .055f, .13f, .03f, -.15f)), Rgb(1f, .85f, .30f));
                }
            }
            return c;
        }

        // ---------------------------------------------------------------- furniture
        static Canvas DrawFurniture(int slot, int i)
        {
            var c = new Canvas(512, 512);
            switch (slot)
            {
                case 0: // wallpaper: full tile
                    if (i == 0) { c.Clear(Rgb(1f, .93f, .93f)); c.Fill((x, y) => (Abs(Frac(x * 6) - .5f) - .18f) / 6, Rgb(.98f, .82f, .85f)); }
                    else if (i == 1) { c.Clear(Rgb(.88f, .95f, .93f)); c.Fill((x, y) => (Hyp(Frac(x * 8) - .5f, Frac(y * 8) - .5f) - .16f) / 8, Rgb(.70f, .88f, .82f)); }
                    else { c.Clear(Rgb(.93f, .90f, 1f)); c.Fill((x, y) => (Abs(Frac(x * 6) - .5f) + Abs(Frac(y * 6) - .5f) - .28f) / 8.4f, Rgb(.80f, .76f, .95f)); }
                    break;
                case 1: // floor: full tile
                    if (i == 0)
                    {
                        c.Clear(Rgb(.88f, .72f, .52f));
                        c.Fill(Union((x, y) => Min(Frac(y * 4), 1 - Frac(y * 4)) / 4 - .004f,
                            (x, y) => Min(Frac(x * 2 + (Floor(y * 4) % 2) * .5f), 1 - Frac(x * 2 + (Floor(y * 4) % 2) * .5f)) / 2 - .004f), Rgb(.70f, .55f, .38f));
                    }
                    else if (i == 1) { c.Clear(Rgb(.95f, .90f, .80f)); c.Fill((x, y) => (Floor(x * 4) + Floor(y * 4)) % 2 == 0 ? -.01f : .01f, Rgb(.85f, .78f, .65f)); }
                    else { c.Clear(Rgb(.80f, .84f, .88f)); c.Fill((x, y) => (Max(Abs(Frac(x * 4) - .5f), Abs(Frac(y * 4) - .5f)) - .46f) / 4, Rgb(.93f, .95f, .98f)); }
                    break;
                case 2: // window
                    if (i == 0)
                    {
                        c.Fill(Box(.5f, .5f, .4f, .42f, .03f), Rgb(.85f, .70f, .50f));
                        c.Fill(Box(.5f, .5f, .34f, .36f, .01f), Rgb(.70f, .88f, 1f));
                        c.Fill(Union(Box(.5f, .5f, .012f, .36f), Box(.5f, .5f, .34f, .012f)), Rgb(.85f, .70f, .50f));
                        c.Fill(Box(.5f, .07f, .44f, .025f), Rgb(.78f, .62f, .42f));
                    }
                    else if (i == 1)
                    {
                        c.Fill(Circle(.5f, .5f, .42f), Rgb(.75f, .60f, .50f));
                        c.Fill(Circle(.5f, .5f, .35f), Rgb(1f, .82f, .70f));
                        c.Fill(Circle(.5f, .4f, .12f), Rgb(1f, .70f, .55f), Circle(.5f, .5f, .35f));
                        c.Fill(Union(Box(.5f, .5f, .012f, .35f), Box(.5f, .5f, .35f, .012f)), Rgb(.75f, .60f, .50f));
                    }
                    else
                    {
                        c.Fill(Box(.5f, .5f, .30f, .45f, .03f), Rgb(.80f, .72f, .90f));
                        var glass = Box(.5f, .5f, .25f, .40f, .01f);
                        c.Fill(glass, Rgb(.25f, .28f, .50f));
                        c.Fill(Union(Circle(.60f, .70f, .07f), Circle(.38f, .55f, .012f), Circle(.45f, .82f, .012f), Circle(.62f, .45f, .012f)), Rgb(1f, .95f, .70f));
                        c.Fill(Union(Box(.24f, .5f, .06f, .42f, .02f), Box(.76f, .5f, .06f, .42f, .02f)), Rgb(.98f, .75f, .80f));
                    }
                    break;
                case 3: // sofa
                {
                    var col = new[] { Rgb(.98f, .74f, .80f), Rgb(.70f, .90f, .80f), Rgb(.75f, .72f, .95f) }[i];
                    var dark = Color.Lerp(col, Color.black, .15f);
                    c.Fill(Union(Box(.20f, .15f, .025f, .04f), Box(.80f, .15f, .025f, .04f)), Rgb(.55f, .42f, .35f));
                    c.Fill(Box(.5f, .55f, .36f, .20f, .08f), dark);
                    c.Fill(Box(.5f, .32f, .38f, .10f, .04f), col);
                    c.Fill(Union(Box(.13f, .38f, .08f, .18f, .05f), Box(.87f, .38f, .08f, .18f, .05f)), Color.Lerp(col, Color.black, .05f));
                    if (i == 1) c.Fill(Box(.35f, .50f, .08f, .08f, .02f, .3f), Rgb(1f, .92f, .6f));
                    if (i == 2) c.Fill(Union(Box(.5f, .32f, .004f, .10f), Circle(.5f, .55f, .015f)), dark);
                    break;
                }
                case 4: // cat tower
                {
                    var col = new[] { Rgb(.75f, .85f, 1f), Rgb(1f, .82f, .85f), Rgb(.80f, .93f, .80f) }[i];
                    c.Fill(Box(.5f, .06f, .30f, .035f, .015f), Rgb(.85f, .78f, .70f));
                    c.Fill(Box(.5f, .40f, .04f, .34f), Rgb(.90f, .80f, .60f));
                    if (i == 0) c.Fill(Box(.5f, .74f, .22f, .03f, .015f), col);
                    else if (i == 1)
                    {
                        c.Fill(Box(.5f, .42f, .20f, .03f, .015f), col);
                        c.Fill(Union(Box(.5f, .83f, .14f, .09f, .02f), Tri(.34f, .92f, .5f, .99f, .66f, .92f)), col);
                        c.Fill(Circle(.5f, .82f, .045f), Rgb(.45f, .40f, .45f));
                    }
                    else
                    {
                        c.Fill(Union(Box(.5f, .80f, .20f, .03f, .015f), Box(.5f, .55f, .26f, .03f, .015f), Box(.5f, .30f, .20f, .03f, .015f)), col);
                        c.Fill(Union(Box(.74f, .66f, .004f, .1f), Circle(.74f, .55f, .035f)), Rgb(.95f, .40f, .40f), null);
                    }
                    break;
                }
                case 5: // rug
                {
                    var col = new[] { Rgb(.95f, .70f, .75f), Rgb(.70f, .85f, .95f), Rgb(.85f, .78f, .95f) }[i];
                    var light = Color.Lerp(col, Color.white, .5f);
                    if (i == 1)
                    {
                        c.Fill(Box(.5f, .5f, .45f, .22f, .03f), col);
                        c.Fill(Box(.5f, .5f, .38f, .16f, .02f), light);
                        c.Fill(Union(Box(.5f, .5f, .02f, .16f), Box(.38f, .5f, .02f, .16f), Box(.62f, .5f, .02f, .16f)), col);
                    }
                    else
                    {
                        c.Fill(Ellipse(.5f, .5f, .46f, .22f), col);
                        c.Fill(Ellipse(.5f, .5f, .37f, .16f), light);
                        if (i == 2) c.Fill(Union(Ellipse(.5f, .47f, .08f, .05f), Circle(.42f, .56f, .02f), Circle(.48f, .6f, .02f), Circle(.54f, .6f, .02f), Circle(.6f, .56f, .02f)), col);
                    }
                    break;
                }
                case 6: // plant
                {
                    c.Fill(Box(.5f, .14f, .15f, .10f, .03f), Rgb(.85f, .55f, .40f));
                    c.Fill(Box(.5f, .24f, .17f, .025f, .01f), Rgb(.78f, .48f, .35f));
                    var green = Rgb(.45f, .75f, .50f);
                    if (i == 0)
                    {
                        foreach (var t in new[] { new[] { .28f, .62f }, new[] { .40f, .82f }, new[] { .5f, .9f }, new[] { .60f, .82f }, new[] { .72f, .62f } })
                            c.Fill(Cap(.5f, .27f, t[0], t[1], .05f), green);
                    }
                    else if (i == 1)
                    {
                        c.Fill(Union(Circle(.5f, .45f, .20f), Circle(.36f, .40f, .14f), Circle(.64f, .40f, .14f)), green);
                        c.Fill(Union(Circle(.40f, .50f, .035f), Circle(.60f, .55f, .035f), Circle(.52f, .38f, .035f)), Rgb(1f, .70f, .80f));
                    }
                    else
                    {
                        c.Fill(Union(Box(.5f, .5f, .09f, .26f, .09f), Cap(.41f, .40f, .30f, .40f, .04f), Cap(.30f, .40f, .30f, .56f, .04f),
                            Cap(.59f, .46f, .70f, .46f, .04f), Cap(.70f, .46f, .70f, .62f, .04f)), Rgb(.50f, .78f, .55f));
                        c.Fill(Circle(.5f, .78f, .04f), Rgb(1f, .60f, .75f));
                    }
                    break;
                }
                default: // lamp
                {
                    var col = new[] { Rgb(1f, .90f, .60f), Rgb(.98f, .80f, .90f), Rgb(.70f, .90f, .80f) }[i];
                    var metal = Rgb(.60f, .55f, .55f);
                    if (i == 0)
                    {
                        c.Fill(Union(Ellipse(.5f, .05f, .13f, .03f), Box(.5f, .45f, .012f, .40f)), metal);
                        c.Fill(Union(Tri(.5f, .95f, .26f, .68f, .74f, .68f), Box(.5f, .68f, .24f, .015f)), col);
                    }
                    else if (i == 1)
                    {
                        c.Fill(Union(Box(.5f, .10f, .15f, .06f, .03f), Box(.5f, .30f, .02f, .15f)), metal);
                        c.Fill(Inter(Circle(.5f, .55f, .22f), Box(.5f, .80f, .5f, .25f)), col);
                    }
                    else
                    {
                        c.Fill(Box(.5f, .82f, .006f, .18f), metal);
                        c.Fill(Circle(.5f, .56f, .07f), Rgb(1f, .96f, .65f));
                        c.Fill(Inter(Circle(.5f, .62f, .22f), Box(.5f, .80f, .5f, .18f)), col);
                    }
                    break;
                }
            }
            return c;
        }

        // ---------------------------------------------------------------- room / banners / app icon
        static Canvas DrawRoom()
        {
            var c = new Canvas(1024, 1024);
            c.Clear(Rgb(.98f, .93f, .90f));                              // wall
            c.Fill(Box(.5f, .15f, .5f, .15f), Rgb(.90f, .78f, .62f));    // floor
            c.Fill(Box(.5f, .31f, .5f, .014f), Rgb(.80f, .66f, .52f));   // baseboard
            return c;
        }

        static Canvas DrawBanner(int i)
        {
            var c = new Canvas(1024, 512); // unit = height, so x runs 0..2
            var top = new[] { Rgb(1f, .85f, .90f), Rgb(.20f, .22f, .45f), Rgb(.82f, .95f, .90f) }[i];
            var bottom = new[] { Rgb(1f, .97f, .88f), Rgb(.50f, .45f, .72f), Rgb(1f, .95f, .78f) }[i];
            c.Gradient(top, bottom);
            var rnd = new System.Random(100 + i);
            for (var n = 0; n < 14; n++)
            {
                var x = (float)rnd.NextDouble() * 1.9f + .05f;
                var y = (float)rnd.NextDouble() * .8f + .1f;
                if (i == 0) c.Fill(Union(Circle(x, y, .03f), Circle(x + .03f, y, .02f), Circle(x - .03f, y, .02f), Circle(x, y + .03f, .02f), Circle(x, y - .03f, .02f)), Rgb(1f, .72f, .80f));
                else if (i == 1) c.Fill(Circle(x, y, .008f + .006f * (n % 3)), Rgb(1f, .95f, .75f));
                else c.Fill(Abs2(Circle(x, y, .03f + .01f * (n % 3)), .004f), Rgb(.60f, .85f, .80f));
            }
            if (i == 1) c.Fill(Circle(.45f, .72f, .1f), Rgb(1f, .95f, .75f));
            PlainCat(c, 1.5f, .48f, .85f, i == 1 ? Rgb(.10f, .10f, .22f) : Rgb(.35f, .30f, .42f));
            return c;
        }

        static Canvas DrawAppIcon()
        {
            var c = new Canvas(1024, 1024);
            c.Gradient(Rgb(1f, .85f, .90f), Rgb(.80f, .88f, 1f));
            c.Fill(Circle(.5f, .5f, .46f), Rgb(1f, .97f, .90f));
            PlainCat(c, .5f, .5f, .78f, Rgb(.35f, .30f, .42f));
            return c;
        }

        // ---------------------------------------------------------------- icons (mono ones are dark slate, coloured ones carry their own colour)
        static Sd HeartSd(float cx, float cy, float a) =>
            Union((x, y) => (Abs(x - cx) + Abs(y - cy) - a) * .7071f, Circle(cx - a / 2, cy + a / 2, a * .7071f), Circle(cx + a / 2, cy + a / 2, a * .7071f));

        static Canvas DrawIcon(string name)
        {
            var c = new Canvas(128, 128);
            var ink = Rgb(.30f, .30f, .40f);
            var pink = Rgb(.95f, .45f, .55f);
            var red = Rgb(.90f, .30f, .30f);
            var badge = Rgb(1f, .90f, .55f);
            switch (name)
            {
                case "heart":
                    c.Fill(HeartSd(.5f, .42f, .30f), pink);
                    c.Fill(Circle(.33f, .68f, .045f), new Color(1, 1, 1, .6f));
                    break;
                case "heart_empty":
                    c.Fill(Abs2(HeartSd(.5f, .42f, .30f), .03f, -.03f), pink);
                    break;
                case "coin":
                    c.Fill(Circle(.5f, .5f, .40f), Rgb(1f, .80f, .25f));
                    c.Fill(Abs2(Circle(.5f, .5f, .29f), .025f), Rgb(.90f, .65f, .15f));
                    c.Fill(Circle(.36f, .66f, .05f), new Color(1, 1, 1, .6f));
                    break;
                case "x_mark": // white: BoardView tints it (slate X, red wrong X)
                    c.Fill(Union(Cap(.25f, .25f, .75f, .75f, .07f), Cap(.25f, .75f, .75f, .25f, .07f)), Color.white);
                    break;
                case "undo":
                {
                    var segs = new Sd[12];
                    for (var k = 0; k < segs.Length; k++)
                    {
                        float a0 = (150f - 280f * k / segs.Length) * Deg2Rad, a1 = (150f - 280f * (k + 1) / segs.Length) * Deg2Rad;
                        segs[k] = Cap(.5f + .27f * Cos(a0), .5f + .27f * Sin(a0), .5f + .27f * Cos(a1), .5f + .27f * Sin(a1), .055f);
                    }
                    c.Fill(Union(segs), ink);
                    float px = .5f + .27f * Cos(150 * Deg2Rad), py = .5f + .27f * Sin(150 * Deg2Rad);
                    float tx = -Sin(150 * Deg2Rad), ty = Cos(150 * Deg2Rad), rx = Cos(150 * Deg2Rad), ry = Sin(150 * Deg2Rad);
                    c.Fill(Tri(px + tx * .16f, py + ty * .16f, px + rx * .12f, py + ry * .12f, px - rx * .12f, py - ry * .12f), ink);
                    break;
                }
                case "hint_x":
                case "hint_cat":
                case "hint_think":
                    c.Fill(Circle(.5f, .5f, .44f), badge);
                    c.Fill(Abs2(Circle(.5f, .5f, .44f), .02f), Rgb(.95f, .70f, .25f));
                    if (name == "hint_x") c.Fill(Union(Cap(.35f, .35f, .65f, .65f, .055f), Cap(.35f, .65f, .65f, .35f, .055f)), red);
                    else if (name == "hint_cat") PlainCat(c, .5f, .5f, .62f, ink);
                    else c.Fill(Union(Circle(.30f, .5f, .06f), Circle(.5f, .5f, .06f), Circle(.70f, .5f, .06f)), ink);
                    break;
                case "cat_head": // white face, dark outline: the Puzzle's region row tints it with the region colour
                {
                    var head = Union(Ellipse(.5f, .44f, .34f, .29f), Tri(.20f, .52f, .22f, .90f, .46f, .66f), Tri(.80f, .52f, .78f, .90f, .54f, .66f));
                    var ink2 = Rgb(.35f, .23f, .16f);
                    c.Fill((x, y) => head(x, y) - .05f, ink2);
                    c.Fill(head, Color.white);
                    c.Fill(Union(Ellipse(.38f, .46f, .035f, .05f), Ellipse(.62f, .46f, .035f, .05f), Tri(.46f, .37f, .54f, .37f, .50f, .32f)), ink2);
                    break;
                }
                case "play_triangle": // white: tinted per use (orange on tool tiles)
                    c.Fill(Tri(.32f, .20f, .32f, .80f, .80f, .50f), Color.white);
                    break;
                case "lock":
                    c.Fill(Inter(Abs2(Circle(.5f, .58f, .16f), .05f), Box(.5f, .8f, .5f, .35f)), Rgb(.50f, .50f, .62f));
                    c.Fill(Box(.5f, .36f, .26f, .20f, .05f), ink);
                    c.Fill(Union(Circle(.5f, .38f, .045f), Box(.5f, .30f, .016f, .05f)), Rgb(.80f, .80f, .90f));
                    break;
                case "stamp":
                    c.Fill(Abs2(Circle(.5f, .5f, .42f), .03f), red);
                    c.Fill(Union(Ellipse(.5f, .40f, .14f, .11f), Circle(.33f, .58f, .055f), Circle(.45f, .66f, .055f), Circle(.55f, .66f, .055f), Circle(.67f, .58f, .055f)), red);
                    break;
                case "box":
                    c.Fill(Box(.5f, .35f, .34f, .20f, .03f), Rgb(.95f, .75f, .50f));
                    c.Fill(Box(.5f, .60f, .38f, .08f, .03f), Rgb(.90f, .60f, .40f));
                    c.Fill(Union(Box(.5f, .45f, .05f, .30f), Circle(.43f, .72f, .06f), Circle(.57f, .72f, .06f)), red);
                    break;
                case "settings":
                {
                    var teeth = new Sd[4];
                    for (var k = 0; k < 4; k++) teeth[k] = Box(.5f, .5f, .07f, .38f, 0, k * 45 * Deg2Rad);
                    c.Fill(Sub(Union(Circle(.5f, .5f, .28f), Union(teeth)), Circle(.5f, .5f, .12f)), ink);
                    break;
                }
                default: // back
                    c.Fill(Union(Cap(.62f, .22f, .36f, .50f, .06f), Cap(.36f, .50f, .62f, .78f, .06f)), ink);
                    break;
            }
            return c;
        }

        // ---------------------------------------------------------------- tiny SDF rasteriser (unit = canvas height, y up)
        delegate float Sd(float x, float y);

        static Color Rgb(float r, float g, float b) => new Color(r, g, b, 1f);
        static float Frac(float v) => v - Floor(v);
        static float Hyp(float a, float b) => Sqrt(a * a + b * b);

        static Sd Circle(float cx, float cy, float r) => (x, y) => Hyp(x - cx, y - cy) - r;
        static Sd Ellipse(float cx, float cy, float rx, float ry) => (x, y) => (Hyp((x - cx) / rx, (y - cy) / ry) - 1f) * Min(rx, ry);
        static Sd Box(float cx, float cy, float hw, float hh, float r = 0f, float ang = 0f) => (x, y) =>
        {
            float px = x - cx, py = y - cy, ca = Cos(ang), sa = Sin(ang);
            float qx = Abs(px * ca + py * sa) - (hw - r), qy = Abs(-px * sa + py * ca) - (hh - r);
            return Hyp(Max(qx, 0f), Max(qy, 0f)) + Min(Max(qx, qy), 0f) - r;
        };
        static Sd Cap(float ax, float ay, float bx, float by, float r) => (x, y) =>
        {
            float dx = bx - ax, dy = by - ay;
            var t = Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Hyp(x - ax - dx * t, y - ay - dy * t) - r;
        };
        static Sd Tri(float ax, float ay, float bx, float by, float cx, float cy)
        {
            var s = Sign((bx - ax) * (cy - ay) - (by - ay) * (cx - ax));
            float[] p = { ax, ay, bx, by, cx, cy };
            return (x, y) =>
            {
                var d = float.MinValue;
                for (var k = 0; k < 3; k++)
                {
                    float x0 = p[k * 2], y0 = p[k * 2 + 1], x1 = p[(k * 2 + 2) % 6], y1 = p[(k * 2 + 3) % 6];
                    var len = Hyp(x1 - x0, y1 - y0);
                    d = Max(d, s * ((x - x0) * (y1 - y0) - (y - y0) * (x1 - x0)) / len);
                }
                return d;
            };
        }
        static Sd Place(Sd f, float cx, float cy, float s) => (x, y) => f((x - cx) / s + .5f, (y - cy) / s + .5f) * s;
        static Sd Union(params Sd[] fs) => (x, y) => { var d = float.MaxValue; foreach (var f in fs) d = Min(d, f(x, y)); return d; };
        static Sd Inter(Sd a, Sd b) => (x, y) => Max(a(x, y), b(x, y));
        static Sd Sub(Sd a, Sd b) => (x, y) => Max(a(x, y), -b(x, y));
        // Band of half-width w around f's boundary, optionally shifted by `shift` (negative = inside).
        static Sd Abs2(Sd f, float w, float shift = 0f) => (x, y) => Abs(f(x, y) - shift) - w;

        sealed class Canvas
        {
            public readonly Color[] Px;
            readonly int w, h;
            public Canvas(int w, int h) { this.w = w; this.h = h; Px = new Color[w * h]; }

            public void Clear(Color col) { for (var i = 0; i < Px.Length; i++) Px[i] = col; }

            public void Gradient(Color top, Color bottom)
            {
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++) Px[y * w + x] = Color.Lerp(bottom, top, (y + .5f) / h);
            }

            public void Fill(Sd sd, Color col, Sd clip = null)
            {
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float ux = (x + .5f) / h, uy = (y + .5f) / h;
                    var cov = Clamp01(.5f - sd(ux, uy) * h);
                    if (cov > 0f && clip != null) cov = Min(cov, Clamp01(.5f - clip(ux, uy) * h));
                    if (cov <= 0f) continue;
                    var a = cov * col.a;
                    var dst = Px[y * w + x];
                    var outA = a + dst.a * (1f - a);
                    var rgb = ((Vector3)(Vector4)col * a + (Vector3)(Vector4)dst * dst.a * (1f - a)) / outA;
                    Px[y * w + x] = new Color(rgb.x, rgb.y, rgb.z, outA);
                }
            }
        }
    }
}
