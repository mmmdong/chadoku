using System.Collections.Generic;
using System.Linq;

namespace Nyangjari.Core
{
    /// <summary>
    /// Hint logic (spec AC-C5..C7). Hint state = the player's cats + correct X's (+ red X's, proven empty).
    /// An X the player put on a solution cell is ignored, so a wrong X never feeds a deduction.
    /// Nothing here changes the board: the App applies the X hint with <see cref="Board.DragX"/>, the cat hint with <see cref="Board.DoubleTap"/>.
    /// </summary>
    public static class Hints
    {
        public static SolverState State(Board board)
        {
            var m = board.Marks;
            var cells = Enumerable.Range(0, m.Count);
            return new SolverState(board.Grid,
                cells.Where(c => m[c] == Mark.Cat),
                cells.Where(c => m[c] == Mark.WrongX || m[c] == Mark.X && System.Array.IndexOf(board.Level.solution, c) < 0));
        }

        /// <summary>
        /// Unfiltered X hint: every cell the placed cats block (T1 until it stops), plus the eliminations of the first
        /// step that clears a cell the player hasn't marked (steps that only place cats are applied and skipped, so a T1
        /// around a forced cat counts — empty only when nothing more is provable).
        /// Only cells currently Empty on the board, ascending. Must never contain a solution cell (property-tested).
        /// </summary>
        public static List<int> XHintRaw(Board board, bool allowT6)
        {
            var s = State(board);
            var raw = new List<int>();
            for (Step st; (st = TechniqueSolver.Find(s, 1)) != null; s.Apply(st)) raw.AddRange(st.Eliminated);
            for (Step st; (st = TechniqueSolver.NextStep(s, allowT6)) != null; s.Apply(st))
                if (st.Eliminated.Any(c => board.Marks[c] == Mark.Empty)) // incl. T1 after a forced cat: still proven empty
                {
                    raw.AddRange(st.Eliminated);
                    break;
                }
            return raw.Where(c => board.Marks[c] == Mark.Empty).Distinct().OrderBy(c => c).ToList();
        }

        /// <summary><see cref="XHintRaw"/> minus solution cells (safety belt). <paramref name="dropped"/> = the filter removed
        /// something, i.e. a solver bug: the App logs an error.</summary>
        public static List<int> XHint(Board board, bool allowT6, out bool dropped)
        {
            var raw = XHintRaw(board, allowT6);
            var safe = raw.Except(board.Level.solution).ToList();
            dropped = safe.Count != raw.Count;
            return safe;
        }

        /// <summary>Lowest solution cell without a cat (an X on it counts as unplaced), or -1 when every cat is placed.</summary>
        public static int CatHint(Board board) =>
            board.Level.solution.Where(c => board.Marks[c] != Mark.Cat).DefaultIfEmpty(-1).Min();

        /// <summary>Think hint: the next logical step from the hint state (Technique, Highlight, ReasonKey "think_T&lt;n&gt;",
        /// Eliminated, Placed), or null when stuck. T6 only where the level allows it (main ≥ 151 or two-cat): the caller decides.</summary>
        public static Step Think(Board board, bool allowT6) => TechniqueSolver.NextStep(State(board), allowT6);
    }
}
