using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Nyangjari.Core;
using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>
    /// Board cells: a fill Image (region colour) with a child mark Image per cell, anchored in an n×n grid and reused across levels.
    /// Input: pointer events of every pointerId bubble up from the cell Images to this object and feed a pure <see cref="BoardGesture"/>.
    /// There is deliberately no IPointerClickHandler: uGUI counts clicks per GameObject and clicks after a drag.
    /// Tap / double tap / drag results go to the Board and out on <see cref="Moved"/>. Zoom scales and pans the content
    /// (Cells + Lines) inside the BoardArea RectMask2D; the Board rect itself never scales.
    /// </summary>
    public sealed class BoardView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        /// <summary>Test seam: screen dpi for the 44 pt zoom rules. 0 = <see cref="Screen.dpi"/>.</summary>
        public static float DpiOverride;

        [SerializeField] RectTransform cellRoot;
        [SerializeField] BoardGraphic lines;
        [SerializeField] Color xColor = new Color(.30f, .30f, .40f), wrongXColor = new Color(.90f, .25f, .25f), flashColor = new Color(.95f, .35f, .35f), highlightColor = new Color(1f, .45f, .1f), conflictColor = new Color(1f, .87f, .25f);
        [SerializeField] Sprite outline; // 9-slice rounded frame for the Think highlight (drawn without its centre)

        readonly List<Image> fills = new List<Image>(), marks = new List<Image>();
        readonly List<int> preview = new List<int>();
        readonly Dictionary<int, Image> highlights = new Dictionary<int, Image>(); // lazily created, one per ever-highlighted cell
        readonly BoardGesture gesture = new BoardGesture();
        readonly Subject<MoveResult> moved = new Subject<MoveResult>();
        Sprite xSprite, catSprite;
        Canvas canvas;
        BoardLayout layout;

        public Board Board { get; private set; }

        /// <summary>The canvas camera, for screen-to-cell mapping (<c>pressEventCamera</c> is null under ExecuteEvents).</summary>
        public Camera WorldCamera { get; private set; }

        /// <summary>Every Board call made by input (tap, double tap, drag commit). The presenter refreshes cells and HUD from it.</summary>
        public Observable<MoveResult> Moved => moved;

        /// <summary>Cell mapping and zoom state. Rebuilt (zoom reset) when the board size or the canvas scale changes.</summary>
        public BoardLayout Layout
        {
            get
            {
                var r = cellRoot.rect;
                if (layout == null || layout.Size != r.width || layout.PxPerUnit != canvas.scaleFactor)
                {
                    layout = new BoardLayout(Board.Grid.N, r.x, r.y, r.width, canvas.scaleFactor, DpiOverride > 0f ? DpiOverride : Screen.dpi);
                    Place(1f, Vector2.zero);
                }
                return layout;
            }
        }

        void Awake()
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            WorldCamera = canvas.worldCamera;
            gesture.Tap += c =>
            {
                if (Accepts(c)) moved.OnNext(Board.Tap(c));
            };
            gesture.DoubleTap += c =>
            {
                if (Accepts(c) && !TapsOnly) moved.OnNext(Board.DoubleTap(c));
            };
            gesture.DragPreview += ShowPreview;
            gesture.DragCancel += ClearPreview;
            gesture.DragCommit += cells =>
            {
                var r = Board.DragX(cells.Where(Accepts));
                ClearPreview();
                moved.OnNext(r);
            };
            gesture.Zoom += (f, x, y) => Zoom(f, new Vector2(x, y));
        }

        /// <summary>Tutorial: only these cells react to taps and drags; null = every cell.</summary>
        public ICollection<int> Only { get; set; }

        /// <summary>Tutorial X steps: a double tap is ignored (its first tap's X stays), so no cat or red X lands on a lesson cell.</summary>
        public bool TapsOnly { get; set; }

        bool Accepts(int cell) => Only == null || Only.Contains(cell);

        public Image Fill(int cell) => fills[cell];
        public Image MarkImage(int cell) => marks[cell];

        /// <summary>World position of a cell's centre as drawn now (zoom included).</summary>
        public Vector3 CellCentre(int cell)
        {
            var rt = fills[cell].rectTransform;
            return rt.TransformPoint(rt.rect.center);
        }

        /// <summary>Lays out and redraws every cell of <paramref name="board"/>, unzoomed.</summary>
        public void Render(Board board, Color[] palette, Sprite xMark, Sprite cat)
        {
            Board = board;
            xSprite = xMark;
            catSprite = cat;
            layout = null;
            preview.Clear();
            ClearHighlight();
            Place(1f, Vector2.zero);
            var n = board.Grid.N;
            while (fills.Count < n * n) AddCell();
            for (var i = 0; i < fills.Count; i++)
            {
                fills[i].gameObject.SetActive(i < n * n);
                if (i >= n * n) continue;
                float row = i / n, col = i % n;
                fills[i].rectTransform.anchorMin = new Vector2(col / n, 1f - (row + 1) / n);
                fills[i].rectTransform.anchorMax = new Vector2((col + 1) / n, 1f - row / n);
                fills[i].DOKill();
                fills[i].rectTransform.DOKill(true);
                marks[i].transform.DOKill(true);
                fills[i].color = palette[board.Grid.Region[i]];
                RefreshCell(i);
            }
            lines.SetGrid(board.Grid);
        }

        /// <summary>Redraws the marks of <paramref name="cells"/>, e.g. <c>MoveResult.Changed</c>. A cat that just appeared pops, a new X scales in.</summary>
        public void RefreshCells(IEnumerable<int> cells)
        {
            foreach (var cell in cells)
            {
                var image = marks[cell];
                var before = image.enabled && image.color.a >= 1f ? image.sprite : null; // a drag-preview X (faint) counts as nothing yet
                RefreshCell(cell);
                var now = image.enabled ? image.sprite : null;
                if (now == null || now == before) continue;
                var t = image.transform;
                t.DOKill(true);
                if (now == catSprite) t.DOPunchScale(Vector3.one * .35f, .3f, 6).SetUpdate(true).SetLink(image.gameObject);
                else
                {
                    t.localScale = Vector3.one * .6f;
                    t.DOScale(1f, .15f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(image.gameObject);
                }
            }
        }

        /// <summary>Outlines <paramref name="cells"/> (Think hint) with a pulsing frame, replacing any earlier highlight. The region colour stays visible.</summary>
        public void Highlight(IEnumerable<int> cells)
        {
            ClearHighlight();
            foreach (var cell in cells)
            {
                if (!highlights.TryGetValue(cell, out var overlay))
                {
                    overlay = NewImage("Highlight", fills[cell].rectTransform, Vector2.zero, Vector2.one);
                    overlay.sprite = outline;
                    overlay.type = Image.Type.Sliced;
                    overlay.fillCenter = false;
                    overlay.raycastTarget = false;
                    overlay.transform.SetAsFirstSibling();
                    highlights[cell] = overlay;
                }
                overlay.pixelsPerUnitMultiplier = Board.Grid.N / 2.5f; // the frame stays about an eighth of a cell wide
                overlay.color = highlightColor;
                overlay.gameObject.SetActive(true);
                if (!IdleMotion.Still) overlay.DOFade(.3f, .6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(overlay.gameObject);
            }
        }

        public void ClearHighlight()
        {
            foreach (var overlay in highlights.Values)
            {
                overlay.DOKill();
                overlay.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Flashes the cell's fill red and back while the cell shakes (wrong cat), or yellow twice for a <paramref name="conflict"/>
        /// (a cat the wrong one clashes with).
        /// </summary>
        public void Flash(int cell, bool conflict = false)
        {
            var fill = fills[cell];
            fill.DOKill(true);
            fill.DOColor(conflict ? conflictColor : flashColor, conflict ? .2f : .12f).SetLoops(conflict ? 4 : 2, LoopType.Yoyo).SetUpdate(true).SetLink(fill.gameObject);
            if (conflict) return;
            fill.rectTransform.DOKill(true);
            fill.rectTransform.DOPunchAnchorPos(new Vector2(fill.rectTransform.rect.width * .12f, 0f), .4f, 12, .5f).SetUpdate(true).SetLink(fill.gameObject);
        }

        /// <summary>Completed units: their fills glow and their marks pop in a wave spreading from <paramref name="origin"/> (the move's cell).</summary>
        public void Wave(IEnumerable<int> cells, int origin)
        {
            var g = Board.Grid;
            foreach (var cell in cells)
            {
                Image fill = fills[cell], mark = marks[cell];
                fill.DOKill(true); // a wave or flash still running ends first, so the yoyo comes back to the region colour
                mark.transform.DOKill(true);
                var delay = Mathf.Max(Mathf.Abs(g.Row(cell) - g.Row(origin)), Mathf.Abs(g.Col(cell) - g.Col(origin))) * .05f;
                fill.DOColor(Color.Lerp(fill.color, Color.white, .6f), .12f).SetDelay(delay).SetLoops(2, LoopType.Yoyo).SetUpdate(true).SetLink(fill.gameObject);
                mark.transform.DOPunchScale(Vector3.one * .3f, .3f, 6).SetDelay(delay).SetUpdate(true).SetLink(mark.gameObject);
            }
        }

        /// <summary>
        /// Clear celebration: a soft white glow sweeps the board corner to corner while the placed cats pop, staggered along the sweep.
        /// The returned tween lasts exactly <paramref name="duration"/> (unscaled).
        /// </summary>
        public Tween Celebrate(float duration)
        {
            var n = Board.Grid.N;
            var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            var sweep = duration * .55f; // the last cell starts here and still has time to finish
            for (var i = 0; i < n * n; i++)
            {
                var at = sweep * (i / n + i % n) / (2f * (n - 1));
                var glow = Color.Lerp(fills[i].color, Color.white, .65f);
                s.Insert(at, fills[i].DOColor(glow, duration * .2f).SetLoops(2, LoopType.Yoyo));
                if (Board.Marks[i] != Mark.Cat) continue;
                marks[i].transform.DOKill(true); // the last cat's pop ends first, so this punch starts (and ends) at rest
                s.Insert(at, marks[i].transform.DOPunchScale(Vector3.one * .4f, duration * .35f, 6));
            }
            s.InsertCallback(duration, () => { });
            return s;
        }

        public void OnPointerDown(PointerEventData e) => Forward(e, gesture.Down);
        public void OnDrag(PointerEventData e) => Forward(e, gesture.Move);
        public void OnPointerUp(PointerEventData e) => Forward(e, gesture.Up);

        /// <summary>Editor mouse wheel: the same zoom as a pinch, around the pointer.</summary>
        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y != 0f) Zoom(e.scrollDelta.y > 0f ? 1.1f : 1f / 1.1f, BoardPoint(e.position));
        }

        // Gesture x/y are in the unscaled Board space (stable while zooming); the cell comes from the scaled content space.
        void Forward(PointerEventData e, Action<int, float, float, int, double> send)
        {
            var p = BoardPoint(e.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cellRoot, e.position, WorldCamera, out var q);
            send(e.pointerId, p.x, p.y, Layout.CellAt(q.x, q.y), Time.unscaledTimeAsDouble);
        }

        Vector2 BoardPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, WorldCamera, out var p);
            return p;
        }

        void Zoom(float factor, Vector2 focal)
        {
            var old = Layout.Scale;
            var s = layout.Zoom(factor);
            // Keep the content point under the focal point fixed, then clamp per axis against the viewport (BoardArea, which the
            // board is centred in): content larger than it covers it, smaller content stays inside it and never off the board.
            var pan = focal - (focal - cellRoot.anchoredPosition) * (s / old);
            var view = ((RectTransform)transform.parent).rect.size / 2f;
            var half = s * layout.Size / 2f;
            float Limit(float v) => Mathf.Min(Mathf.Abs(half - v), half - layout.Size / 2f);
            Place(s, new Vector2(Mathf.Clamp(pan.x, -Limit(view.x), Limit(view.x)), Mathf.Clamp(pan.y, -Limit(view.y), Limit(view.y))));
        }

        void Place(float scale, Vector2 pan)
        {
            foreach (var rt in new[] { cellRoot, lines.rectTransform })
            {
                rt.localScale = new Vector3(scale, scale, 1f);
                rt.anchoredPosition = pan;
            }
        }

        // Provisional Xs on the Empty cells of a drag in progress, drawn lighter than real ones.
        void ShowPreview(IReadOnlyList<int> cells)
        {
            preview.Clear();
            preview.AddRange(cells);
            foreach (var cell in cells)
            {
                if (Board.Marks[cell] != Mark.Empty) continue;
                var image = marks[cell];
                image.enabled = true;
                image.sprite = xSprite;
                image.color = new Color(xColor.r, xColor.g, xColor.b, .4f);
            }
        }

        void ClearPreview()
        {
            RefreshCells(preview);
            preview.Clear();
        }

        void RefreshCell(int cell)
        {
            var mark = Board.Marks[cell];
            var image = marks[cell];
            image.enabled = mark != Mark.Empty;
            image.sprite = mark == Mark.Cat ? catSprite : xSprite;
            image.color = mark == Mark.WrongX ? wrongXColor : mark == Mark.X ? xColor : Color.white;
        }

        void AddCell()
        {
            var fill = NewImage("Cell", cellRoot, Vector2.zero, Vector2.one);
            var mark = NewImage("Mark", fill.rectTransform, new Vector2(.12f, .12f), new Vector2(.88f, .88f));
            mark.preserveAspect = true;
            mark.raycastTarget = false;
            fills.Add(fill);
            marks.Add(mark);
        }

        static Image NewImage(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.gameObject.layer = parent.gameObject.layer;
            var rt = image.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.sizeDelta = rt.anchoredPosition = Vector2.zero;
            return image;
        }
    }
}
