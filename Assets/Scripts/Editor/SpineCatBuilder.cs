using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Nyangjari.EditorTools
{
    /// <summary>
    /// Builds the shared cat skeleton (Spine 4.2 JSON + straight-alpha atlas) from ArtSource/Spine/Cats/cat_XX/*.png (Kinds):
    /// one rig and one set of animations for every cat, one skin per cat. The parts are 512 canvases aligned with
    /// Art/Cats/cat_XX.png (made by .omc/handoffs/tools/spine_parts.py), each with its own white sticker stroke part; every cat shares cat_00's sitting pose, so the
    /// bones measured on cat_00 fit them all. Body and tail are weighted meshes; the closed eyes are a region on the head.
    /// The mascot poses (Art/Mascot/mascot_*.png) ride along as skins mascot_* with their own skin bones and an animation of
    /// the same name: each pose is one mesh over the whole picture, bent by its head, tail and props.
    /// Every picture's skeleton origin is 36 px above its bottom centre (a cat's feet), which is where SpineCat puts it.
    /// </summary>
    public static class SpineCatBuilder
    {
        const int Canvas = 512, PageSize = 4096, Pad = 2;
        const string Source = "ArtSource/Spine/Cats", MascotSource = "Assets/Art/Mascot", Output = "Assets/Spine/Cat", Name = "cat";
        // Draw order. The white sticker strokes sit under all line art, so the parts read as one sticker at rest
        // and each stroke follows its part when it moves.
        static readonly string[] Kinds = { "tailStroke", "bodyStroke", "tail", "body", "eyes" };

        // Rig in source pixels (x right, y down) on cat_00. The skeleton origin is the feet (Feet) at the canvas centre.
        const float Feet = 476f;
        static readonly Vector2 CatOrigin = new Vector2(Canvas / 2f, Feet);
        static readonly Bone[] CatBones =
        {
            new Bone("root", null, 256, Feet),
            new Bone("hip", "root", 256, 420),
            new Bone("chest", "hip", 256, 350),
            new Bone("head", "chest", 256, 322, "noScale"), // the head rides the breathing chest without squashing
            new Bone("earL", "head", 160, 118),
            new Bone("earR", "head", 392, 112),
            new Bone("tail1", "hip", 132, 428),
            new Bone("tail2", "tail1", 66, 372),
            new Bone("tail3", "tail2", 92, 300),
        };
        static readonly Vector2 EarTipL = new Vector2(138, 62), EarTipR = new Vector2(410, 58);

        // Mascot poses in their own picture's pixels: hip, neck (head pivot) and the line under the chin, tail root to tip, props.
        static readonly Pose[] Poses =
        {
            new Pose("mascot_cheer", 512, 512, hip: (256, 400), neck: (256, 305), tail: ((140, 375), (70, 290)),
                props: new[] { ("star0", (285f, 48f), 26f), ("star1", (76f, 166f), 26f), ("star2", (437f, 152f), 26f) }),
            new Pose("mascot_cry", 512, 512, hip: (256, 410), neck: (256, 320), tail: ((150, 400), (70, 320))),
            new Pose("mascot_peek", 512, 320, hip: (256, 300), neck: (256, 258), tail: null), // cut off at the bottom: only the head moves
            new Pose("mascot_think", 512, 512, hip: (262, 420), neck: (262, 330), tail: ((120, 420), (45, 330)),
                props: new[] { ("bulb", (418f, 80f), 40f) }),
        };
        static readonly Bone[] Bones = CatBones.Concat(Poses.SelectMany(p => p.Bones())).ToArray();

        [MenuItem("Nyangjari/Spine/Build Cat Skeleton")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var skins = Directory.GetDirectories(Source).Select(Path.GetFileName).Where(n => n.StartsWith("cat_")).OrderBy(n => n).ToArray();
            if (skins.Length == 0) throw new Exception($"No cat parts under {Source}");
            var parts = skins.ToDictionary(s => s, s => Kinds.Select(k => Part.Load(Path.Combine(Source, s, k + ".png"), s, k, k.EndsWith("Stroke") ? 2 : 1)).ToArray());
            var mascots = Poses.ToDictionary(p => p, p => Part.Load(Path.Combine(MascotSource, p.Name + ".png"), p.Name, "mascot", 1));
            foreach (var m in mascots)
                if (m.Value.Origin != m.Key.Origin) throw new Exception($"{m.Key.Name}: picture size changed, re-measure its pose");

            var pages = Pack(skins.Select(s => parts[s]).Concat(mascots.Values.Select(m => new[] { m })).ToList());
            // SkeletonGraphic draws one texture per CanvasRenderer: a second page would render with the first one's pixels.
            if (pages.Count > 1) throw new Exception($"{skins.Length} cats need {pages.Count} atlas pages; SkeletonGraphic needs one. Downsample more parts.");
            Directory.CreateDirectory(Output);
            var atlas = new StringBuilder();
            for (var i = 0; i < pages.Count; i++)
            {
                var file = i == 0 ? $"{Name}.png" : $"{Name}_{i + 1}.png";
                File.WriteAllBytes(Path.Combine(Output, file), pages[i].Encode());
                if (i > 0) atlas.Append('\n');
                atlas.Append($"{file}\nsize:{PageSize},{PageSize}\nfilter:Linear,Linear\npma:false\n");
                foreach (var p in pages[i].Parts) atlas.Append($"{p.Region}\nbounds:{p.Packed.x},{p.Packed.y},{p.Size.x},{p.Size.y}\n");
            }
            File.WriteAllText(Path.Combine(Output, $"{Name}.atlas.txt"), atlas.ToString());
            File.WriteAllText(Path.Combine(Output, $"{Name}.json"), Json(skins, parts, mascots));
            AssetDatabase.Refresh();
            // Linear colour space: straight-alpha sRGB pages (spine-unity's PMA default would wash the colours out).
            for (var i = 0; i < pages.Count; i++)
            {
                var path = $"{Output}/" + (i == 0 ? $"{Name}.png" : $"{Name}_{i + 1}.png");
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = PageSize;
                importer.SaveAndReimport();
            }
            return $"Spine cat: {skins.Length} cat skins + {mascots.Count} mascot skins, {pages.Count} atlas page(s) -> {Output}";
        }

        // ---- rig -------------------------------------------------------------------------------------------------------

        sealed class Bone
        {
            public readonly string Name, Parent, Inherit;
            public readonly Vector2 Image, Origin; // source pixels of its picture, and that picture's skeleton origin
            public readonly bool Skin; // a mascot pose's bone: only active with that pose's skin

            public Bone(string name, string parent, float x, float y, string inherit = null, Vector2? origin = null)
            {
                Name = name;
                Parent = parent;
                Image = new Vector2(x, y);
                Inherit = inherit;
                Origin = origin ?? CatOrigin;
                Skin = origin != null;
            }

            public Vector2 World => ToSkeleton(Image, Origin);
            public int Index => Array.IndexOf(Bones, this);
        }

        static Bone B(string name) => Bones.First(b => b.Name == name);
        static Vector2 ToSkeleton(Vector2 image, Vector2 origin) => new Vector2(image.x - origin.x, origin.y - image.y);
        static Vector2 OriginOf(int width, int height) => new Vector2(width / 2f, height - (Canvas - Feet));
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>Body vertex weights: hip below, chest at the shoulders, head above the neck, ears at their tips.</summary>
        static List<(Bone bone, float w)> BodyWeights(Vector2 p)
        {
            var head = 1f - Smooth(298f, 362f, p.y);
            var rest = 1f - head;
            var chest = rest * (1f - Smooth(362f, 440f, p.y));
            var earL = head * Mathf.Clamp01(1f - Vector2.Distance(p, EarTipL) / 95f);
            var earR = head * Mathf.Clamp01(1f - Vector2.Distance(p, EarTipR) / 95f);
            return new List<(Bone, float)>
            {
                (B("hip"), rest - chest), (B("chest"), chest), (B("head"), head - earL - earR), (B("earL"), earL), (B("earR"), earR),
            };
        }

        /// <summary>Tail vertex weights: inverse-square distance to the three tail joints, pinned to the hip where the tail
        /// meets this cat's body. The tail was cut out along the body's edge, so that edge must not swing out into view
        /// (big fluffy tails would show a ragged cut); the rest of the tail bends away from it.</summary>
        static List<(Bone bone, float w)> TailWeights(Vector2 p, Part body)
        {
            const int pinRadius = 24;
            var pin = 1f - Smooth(4f, pinRadius, DistanceToOpaque(body, p, pinRadius));
            var tail = new[] { B("tail1"), B("tail2"), B("tail3") }.Select(b => (bone: b, w: 1f / ((p - b.Image).sqrMagnitude + 400f))).ToList();
            var sum = tail.Sum(t => t.w);
            return tail.Select(t => (t.bone, t.w / sum * (1f - pin))).Append((B("hip"), pin)).ToList();
        }

        /// <summary>Distance (source pixels, capped at radius + 1) from p to the nearest opaque pixel of part.</summary>
        static float DistanceToOpaque(Part part, Vector2 p, int radius)
        {
            var best = radius + 1f;
            for (var dy = -radius; dy <= radius; dy += 2)
            for (var dx = -radius; dx <= radius; dx += 2)
            {
                var d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < best && part.Alpha(Mathf.RoundToInt(p.x) + dx, Mathf.RoundToInt(p.y) + dy) >= 128) best = d;
            }
            return best;
        }

        // ---- parts and packing -----------------------------------------------------------------------------------------

        sealed class Part
        {
            public string Skin, Kind;
            public RectInt Rect; // trimmed, in source pixels (y down)
            public Vector2Int Size; // packed size: Rect shrunk by the part's downsample factor
            public Color32[] Pixels; // Size pixels, rows top-down, straight alpha
            public Vector2Int Packed; // top-left in its page
            public Vector2 Origin; // skeleton origin in source pixels
            public int Down = 1;
            public string Region => $"{Skin}/{Kind}";

            /// <summary>Alpha at a source pixel (0 outside the part).</summary>
            public byte Alpha(int x, int y) =>
                Rect.Contains(new Vector2Int(x, y)) ? Pixels[(y - Rect.y) / Down * Size.x + (x - Rect.x) / Down].a : (byte)0;

            /// <param name="down">Box downsample factor. The white sticker strokes are flat silhouettes, so half resolution
            /// looks the same on screen and lets all 30 cats share one page (one texture: cats batch together in a room).</param>
            public static Part Load(string file, string skin, string kind, int down)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(file));
                int w = tex.width, h = tex.height;
                if (kind != "mascot" && (w != Canvas || h != Canvas)) throw new Exception($"{skin}/{kind}: {w}x{h}, expected {Canvas}");
                var src = tex.GetPixels32(); // rows bottom-up
                UnityEngine.Object.DestroyImmediate(tex);
                int x0 = w, y0 = h, x1 = -1, y1 = -1;
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    if (src[(h - 1 - y) * w + x].a > 2)
                    {
                        x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
                    }
                if (x1 < 0) throw new Exception($"{skin}/{kind} is empty");
                var rect = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
                var size = new Vector2Int((rect.width + down - 1) / down, (rect.height + down - 1) / down);
                var px = new Color32[size.x * size.y];
                for (var y = 0; y < size.y; y++)
                for (var x = 0; x < size.x; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (var dy = 0; dy < down; dy++)
                    for (var dx = 0; dx < down; dx++)
                    {
                        int sx = rect.x + x * down + dx, sy = rect.y + y * down + dy;
                        if (sx >= w || sy >= h) continue;
                        var c = src[(h - 1 - sy) * w + sx];
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; // alpha-weighted, no dark fringe
                    }
                    px[y * size.x + x] = a <= 0 ? new Color32(255, 255, 255, 0)
                        : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / (down * down)));
                }
                return new Part { Skin = skin, Kind = kind, Rect = rect, Size = size, Pixels = px, Down = down, Origin = OriginOf(w, h) };
            }
        }

        sealed class Page
        {
            public readonly List<Part> Parts = new List<Part>();

            public byte[] Encode()
            {
                var page = new Color32[PageSize * PageSize]; // rows bottom-up
                foreach (var p in Parts)
                for (var y = 0; y < p.Size.y; y++)
                    Array.Copy(p.Pixels, y * p.Size.x, page, (PageSize - 1 - (p.Packed.y + y)) * PageSize + p.Packed.x, p.Size.x);
                var tex = new Texture2D(PageSize, PageSize, TextureFormat.RGBA32, false);
                tex.SetPixels32(page);
                var png = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);
                return png;
            }
        }

        /// <summary>Shelf packing; a cat's parts always share a page, so a skin draws in one batch.</summary>
        static List<Page> Pack(List<Part[]> groups)
        {
            var pages = new List<Page>();
            Page page = null;
            int x = 0, y = 0, shelf = 0;
            foreach (var group in groups)
            {
                for (var attempt = 0; ; attempt++)
                {
                    if (page == null || attempt > 0)
                    {
                        if (attempt > 1) throw new Exception($"{group[0].Skin} does not fit a {PageSize} page");
                        if (page != null) page.Parts.RemoveAll(p => p.Skin == group[0].Skin);
                        page = new Page();
                        pages.Add(page);
                        x = y = shelf = 0;
                    }
                    var fits = true;
                    foreach (var p in group.OrderByDescending(p => p.Size.y))
                    {
                        if (x + p.Size.x + Pad > PageSize) { x = 0; y += shelf + Pad; shelf = 0; }
                        if (y + p.Size.y + Pad > PageSize) { fits = false; break; }
                        p.Packed = new Vector2Int(x + Pad, y + Pad);
                        page.Parts.Add(p);
                        x += p.Size.x + Pad;
                        shelf = Math.Max(shelf, p.Size.y);
                    }
                    if (fits) break;
                }
            }
            return pages;
        }

        // ---- JSON ------------------------------------------------------------------------------------------------------

        static string F(float v) => Math.Round(v, 3).ToString(CultureInfo.InvariantCulture);

        static string Json(string[] skins, Dictionary<string, Part[]> parts, Dictionary<Pose, Part> mascots)
        {
            var j = new StringBuilder();
            j.Append("{\n\"skeleton\":{\"hash\":\"nyangjari-cat\",\"spine\":\"4.2.43\",\"x\":-256,\"y\":0,\"width\":512,\"height\":").Append(F(Feet)).Append(",\"images\":\"\",\"audio\":\"\"},\n");
            j.Append("\"bones\":[\n");
            j.Append(string.Join(",\n", Bones.Select(b =>
            {
                var local = b.Parent == null ? Vector2.zero : b.World - B(b.Parent).World;
                return $"{{\"name\":\"{b.Name}\"" + (b.Parent == null ? "" : $",\"parent\":\"{b.Parent}\",\"x\":{F(local.x)},\"y\":{F(local.y)}") +
                       (b.Inherit == null ? "" : $",\"inherit\":\"{b.Inherit}\"") + (b.Skin ? ",\"skin\":true" : "") + "}";
            })));
            j.Append("\n],\n\"slots\":[\n");
            j.Append(string.Join(",\n", Kinds.Select(k => k == "eyes" ? "{\"name\":\"eyes\",\"bone\":\"head\"}"
                : $"{{\"name\":\"{k}\",\"bone\":\"{(k.StartsWith("tail") ? "tail1" : "hip")}\",\"attachment\":\"{k}\"}}")));
            j.Append(",\n{\"name\":\"mascot\",\"bone\":\"root\",\"attachment\":\"mascot\"}\n],\n");
            j.Append("\"skins\":[\n");
            j.Append(string.Join(",\n", skins.Select(s =>
            {
                var p = parts[s];
                var attachments = Kinds.Select((k, i) => $"\"{k}\":{{\"{k}\":" + (k == "eyes" ? Region(p[i], B("head"))
                    : k.StartsWith("tail") ? Mesh(p[i], 6, 8, v => TailWeights(v, p[Array.IndexOf(Kinds, "body")])) : Mesh(p[i], 9, 10, BodyWeights)) + "}");
                return $"{{\"name\":\"{s}\",\"attachments\":{{\n{string.Join(",\n", attachments)}\n}}}}";
            }).Concat(mascots.Select(m =>
                $"{{\"name\":\"{m.Key.Name}\",\"bones\":[{string.Join(",", m.Key.Bones().Select(b => $"\"{b.Name}\""))}]," +
                $"\"attachments\":{{\"mascot\":{{\"mascot\":{Mesh(m.Value, 14, 14, m.Key.Weights)}}}}}}}"))));
            j.Append("\n],\n\"animations\":{\n").Append(Animations()).Append(",\n").Append(string.Join(",\n", Poses.Select(MascotAnimation))).Append("\n}\n}\n");
            return j.ToString();
        }

        static string Region(Part p, Bone bone)
        {
            var centre = ToSkeleton(new Vector2(p.Rect.x + p.Rect.width / 2f, p.Rect.y + p.Rect.height / 2f), p.Origin) - bone.World;
            return $"{{\"path\":\"{p.Region}\",\"x\":{F(centre.x)},\"y\":{F(centre.y)},\"width\":{p.Rect.width},\"height\":{p.Rect.height}}}";
        }

        /// <summary>A cols x rows grid over the part's trimmed rect, hull first, weighted to the rig (bone-local positions).</summary>
        static string Mesh(Part p, int cols, int rows, Func<Vector2, List<(Bone bone, float w)>> weigh)
        {
            var grid = new List<Vector2Int>();
            for (var c = 0; c <= cols; c++) grid.Add(new Vector2Int(c, 0));
            for (var r = 1; r <= rows; r++) grid.Add(new Vector2Int(cols, r));
            for (var c = cols - 1; c >= 0; c--) grid.Add(new Vector2Int(c, rows));
            for (var r = rows - 1; r >= 1; r--) grid.Add(new Vector2Int(0, r));
            var hull = grid.Count;
            for (var r = 1; r < rows; r++)
            for (var c = 1; c < cols; c++)
                grid.Add(new Vector2Int(c, r));
            var index = new Dictionary<Vector2Int, int>();
            for (var i = 0; i < grid.Count; i++) index[grid[i]] = i;

            var uvs = new List<string>();
            var vertices = new List<string>();
            foreach (var g in grid)
            {
                float u = (float)g.x / cols, v = (float)g.y / rows;
                uvs.Add(F(u));
                uvs.Add(F(v));
                var image = new Vector2(p.Rect.x + u * p.Rect.width, p.Rect.y + v * p.Rect.height);
                var world = ToSkeleton(image, p.Origin);
                var all = weigh(image);
                var total = all.Sum(w => w.w);
                var weights = all.Select(w => (w.bone, w: w.w / total)).Where(w => w.w > 0.005f).OrderByDescending(w => w.w).Take(4).ToList();
                var sum = weights.Sum(w => w.w);
                vertices.Add(weights.Count.ToString());
                foreach (var (bone, w) in weights)
                {
                    var local = world - bone.World; // bones are unrotated and unscaled in the setup pose
                    vertices.Add($"{bone.Index},{F(local.x)},{F(local.y)},{F(w / sum)}");
                }
            }
            var triangles = new List<int>();
            for (var r = 0; r < rows; r++)
            for (var c = 0; c < cols; c++)
            {
                int a = index[new Vector2Int(c, r)], b = index[new Vector2Int(c + 1, r)], d = index[new Vector2Int(c, r + 1)], e = index[new Vector2Int(c + 1, r + 1)];
                triangles.AddRange(new[] { a, b, e, a, e, d });
            }
            return $"{{\"type\":\"mesh\",\"path\":\"{p.Region}\",\"uvs\":[{string.Join(",", uvs)}],\"triangles\":[{string.Join(",", triangles)}]," +
                   $"\"vertices\":[{string.Join(",", vertices)}],\"hull\":{hull},\"width\":{p.Rect.width},\"height\":{p.Rect.height}}}";
        }

        // ---- animations ------------------------------------------------------------------------------------------------

        // Each key eases in and out (bezier handles at 40 % of the segment), so a handful of keys loop smoothly.
        static string Rotate(params (float t, float v)[] keys) => Timeline(keys.Select(k => (k.t, new[] { k.v })).ToArray(), "value");
        static string Two(params (float t, float x, float y)[] keys) => Timeline(keys.Select(k => (k.t, new[] { k.x, k.y })).ToArray(), "x", "y");

        static string Timeline((float t, float[] v)[] keys, params string[] names)
        {
            var parts = new List<string>();
            for (var i = 0; i < keys.Length; i++)
            {
                var k = keys[i];
                var s = new StringBuilder($"{{\"time\":{F(k.t)}");
                for (var n = 0; n < names.Length; n++) s.Append($",\"{names[n]}\":{F(k.v[n])}");
                if (i + 1 < keys.Length)
                {
                    var next = keys[i + 1];
                    var dt = next.t - k.t;
                    var curve = new List<string>();
                    for (var n = 0; n < names.Length; n++)
                        curve.AddRange(new[] { F(k.t + dt * .4f), F(k.v[n]), F(next.t - dt * .4f), F(next.v[n]) });
                    s.Append($",\"curve\":[{string.Join(",", curve)}]");
                }
                parts.Add(s.Append('}').ToString());
            }
            return "[" + string.Join(",", parts) + "]";
        }

        static string Blink(params (float t, bool shut)[] keys) =>
            "{\"attachment\":[" + string.Join(",", keys.Select(k => $"{{\"time\":{F(k.t)},\"name\":" + (k.shut ? "\"eyes\"" : "null") + "}")) + "]}";

        static string Animations()
        {
            // idle (3.2 s loop): two breaths, a slow head sway, a lazy tail, an ear twitch, one blink.
            var idle = new StringBuilder("\"idle\":{\"bones\":{");
            idle.Append($"\"chest\":{{\"scale\":{Two((0, 1, 1), (.8f, 1.012f, 1.035f), (1.6f, 1, 1), (2.4f, 1.012f, 1.035f), (3.2f, 1, 1))}}},");
            idle.Append($"\"head\":{{\"rotate\":{Rotate((0, 0), (.8f, 2.2f), (2.4f, -2.2f), (3.2f, 0))},\"translate\":{Two((0, 0, 0), (.8f, 0, 3), (1.6f, 0, 0), (2.4f, 0, 3), (3.2f, 0, 0))}}},");
            idle.Append($"\"earL\":{{\"rotate\":{Rotate((0, 0), (1.9f, 0), (1.98f, 14), (2.08f, -5), (2.2f, 0), (3.2f, 0))}}},");
            idle.Append($"\"earR\":{{\"rotate\":{Rotate((0, 0), (.6f, 0), (.68f, -10), (.8f, 0), (3.2f, 0))}}},");
            idle.Append($"\"tail1\":{{\"rotate\":{Rotate((0, -5), (1.6f, 7), (3.2f, -5))}}},");
            idle.Append($"\"tail2\":{{\"rotate\":{Rotate((0, -6), (.25f, -8), (1.85f, 9), (3.2f, -6))}}},");
            idle.Append($"\"tail3\":{{\"rotate\":{Rotate((0, -6), (.5f, -12), (2.1f, 12), (3.2f, -6))}}}");
            idle.Append($"}},\"slots\":{{\"eyes\":{Blink((0, false), (2.6f, true), (2.74f, false))}}}}}");

            // happy (0.8 s loop): a hop with squash on landing, head bob, quick tail wag, eyes shut in a smile.
            var happy = new StringBuilder("\"happy\":{\"bones\":{");
            happy.Append($"\"root\":{{\"translate\":{Two((0, 0, 0), (.1f, 0, 0), (.32f, 0, 46), (.54f, 0, 0), (.8f, 0, 0))}}},");
            happy.Append($"\"hip\":{{\"scale\":{Two((0, 1.06f, .94f), (.12f, .96f, 1.05f), (.32f, 1, 1), (.54f, 1.08f, .92f), (.66f, 1, 1), (.8f, 1.06f, .94f))}}},");
            happy.Append($"\"head\":{{\"rotate\":{Rotate((0, 0), (.32f, 5), (.54f, -3), (.8f, 0))}}},");
            happy.Append($"\"earL\":{{\"rotate\":{Rotate((0, 0), (.32f, 10), (.6f, -4), (.8f, 0))}}},");
            happy.Append($"\"earR\":{{\"rotate\":{Rotate((0, 0), (.32f, -10), (.6f, 4), (.8f, 0))}}},");
            happy.Append($"\"tail1\":{{\"rotate\":{Rotate((0, -10), (.2f, 14), (.4f, -10), (.6f, 14), (.8f, -10))}}},");
            happy.Append($"\"tail2\":{{\"rotate\":{Rotate((0, 8), (.2f, -12), (.4f, 8), (.6f, -12), (.8f, 8))}}}");
            happy.Append($"}},\"slots\":{{\"eyes\":{Blink((0, true))}}}}}");

            return idle + ",\n" + happy;
        }
        // ---- mascot ----------------------------------------------------------------------------------------------------

        sealed class Pose
        {
            public readonly string Name;
            public readonly Vector2 Origin, Hip, Neck, TailRoot, TailTip;
            public readonly bool Tail;
            public readonly (string name, Vector2 at, float radius)[] Props;

            public Pose(string name, int width, int height, (float x, float y) hip, (float x, float y) neck,
                ((float x, float y) root, (float x, float y) tip)? tail, (string, (float x, float y), float)[] props = null)
            {
                Name = name;
                Origin = OriginOf(width, height);
                Hip = new Vector2(hip.x, hip.y);
                Neck = new Vector2(neck.x, neck.y);
                Tail = tail != null;
                if (tail is { } t)
                {
                    TailRoot = new Vector2(t.root.x, t.root.y);
                    TailTip = new Vector2(t.tip.x, t.tip.y);
                }
                Props = (props ?? new (string, (float, float), float)[0]).Select(p => (p.Item1, new Vector2(p.Item2.x, p.Item2.y), p.Item3)).ToArray();
            }

            public string BoneName(string part) => part == null ? Name : $"{Name}_{part}";

            public IEnumerable<Bone> Bones()
            {
                yield return new Bone(Name, "root", Hip.x, Hip.y, null, Origin);
                yield return new Bone(BoneName("head"), Name, Neck.x, Neck.y, null, Origin);
                if (Tail) yield return new Bone(BoneName("tail"), Name, TailRoot.x, TailRoot.y, null, Origin);
                foreach (var p in Props) yield return new Bone(BoneName(p.name), "root", p.at.x, p.at.y, null, Origin);
            }

            /// <summary>Props take what lies within their radius, the tail what lies along it, then the head everything above
            /// the neck line (blended over 70 px) and the body the rest. The picture is one mesh, so the falloffs bend it smoothly.</summary>
            public List<(Bone bone, float w)> Weights(Vector2 p)
            {
                var list = new List<(Bone, float)>();
                var free = 1f;
                foreach (var prop in Props)
                {
                    var w = free * (1f - Smooth(prop.radius, prop.radius + 18f, Vector2.Distance(p, prop.at)));
                    list.Add((B(BoneName(prop.name)), w));
                    free -= w;
                }
                if (Tail)
                {
                    var w = free * (1f - Smooth(16f, 48f, DistanceToSegment(p, TailRoot, TailTip)));
                    list.Add((B(BoneName("tail")), w));
                    free -= w;
                }
                var head = free * (1f - Smooth(Neck.y - 35f, Neck.y + 35f, p.y));
                list.Add((B(BoneName("head")), head));
                list.Add((B(Name), free - head));
                return list;
            }
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + t * ab);
        }

        /// <summary>Each pose loops its own animation, named like its skin.</summary>
        static string MascotAnimation(Pose p)
        {
            var bones = new List<string>();
            void Key(string part, string timelines) => bones.Add($"\"{p.BoneName(part)}\":{{{timelines}}}");
            switch (p.Name)
            {
                case "mascot_cheer": // 0.9 s: jumping for joy, tail wagging, stars twinkling
                    Key(null, $"\"translate\":{Two((0, 0, 0), (.12f, 0, 0), (.36f, 0, 30), (.6f, 0, 0), (.9f, 0, 0))}," +
                              $"\"scale\":{Two((0, 1.05f, .95f), (.12f, .97f, 1.04f), (.36f, 1, 1), (.6f, 1.06f, .94f), (.72f, 1, 1), (.9f, 1.05f, .95f))}");
                    Key("head", $"\"rotate\":{Rotate((0, 0), (.36f, -5), (.6f, 4), (.9f, 0))}");
                    Key("tail", $"\"rotate\":{Rotate((0, -12), (.225f, 14), (.45f, -12), (.675f, 14), (.9f, -12))}");
                    Key("star0", $"\"scale\":{Two((0, 1, 1), (.45f, 1.25f, 1.25f), (.9f, 1, 1))},\"rotate\":{Rotate((0, -8), (.45f, 8), (.9f, -8))}");
                    Key("star1", $"\"scale\":{Two((0, 1.2f, 1.2f), (.45f, .9f, .9f), (.9f, 1.2f, 1.2f))},\"rotate\":{Rotate((0, 6), (.45f, -6), (.9f, 6))}");
                    Key("star2", $"\"scale\":{Two((0, .95f, .95f), (.3f, 1.22f, 1.22f), (.9f, .95f, .95f))},\"rotate\":{Rotate((0, -5), (.3f, 7), (.9f, -5))}");
                    break;
                case "mascot_cry": // 0.8 s: sobbing, the head shaking and dipping, shoulders heaving
                    Key(null, $"\"scale\":{Two((0, 1, 1), (.2f, 1.02f, .97f), (.4f, 1, 1), (.8f, 1, 1))}");
                    Key("head", $"\"rotate\":{Rotate((0, 0), (.1f, -3), (.2f, 3), (.3f, -2), (.4f, 0), (.8f, 0))}," +
                                $"\"translate\":{Two((0, 0, 0), (.2f, 0, -5), (.4f, 0, 0), (.8f, 0, 0))}");
                    Key("tail", $"\"rotate\":{Rotate((0, -4), (.4f, 4), (.8f, -4))}");
                    break;
                case "mascot_peek": // 2.8 s: looking around over the edge
                    Key("head", $"\"rotate\":{Rotate((0, 0), (.7f, 6), (2.1f, -6), (2.8f, 0))}," +
                                $"\"translate\":{Two((0, 0, 0), (1.4f, 0, 6), (2.8f, 0, 0))}");
                    break;
                case "mascot_think": // 3 s: pondering, the bulb flickering on
                    Key("head", $"\"rotate\":{Rotate((0, 0), (1f, -5), (2.2f, 3), (3f, 0))}");
                    Key("tail", $"\"rotate\":{Rotate((0, -6), (1.5f, 8), (3f, -6))}");
                    Key("bulb", $"\"scale\":{Two((0, 1, 1), (.3f, 1.15f, 1.15f), (.6f, 1, 1), (3f, 1, 1))},\"rotate\":{Rotate((0, -6), (1.5f, 6), (3f, -6))}");
                    break;
                default:
                    throw new Exception($"No animation for {p.Name}");
            }
            return $"\"{p.Name}\":{{\"bones\":{{{string.Join(",", bones)}}}}}";
        }
    }
}
