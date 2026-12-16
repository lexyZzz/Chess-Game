using System.Collections.Generic;
using System.Linq;

namespace Chess
{
    public sealed class Match
    {
        readonly List<Position> positions = new List<Position>();
        readonly List<string> keys = new List<string>();
        readonly List<Move> history = new List<Move>();
        public Position Current => positions[positions.Count-1];
        public Position At(int ply) => positions[ply];
        public IReadOnlyList<Move> History => history;
        public List<Move> Legal { get; private set; }
        public string Result { get; private set; }
        public string Claim { get; private set; }
        public string Side => Current.White ? "White" : "Black";
        public bool Checkmate => Legal.Count==0 && Current.Check;

        public Match(Position start = null) => Push(start ?? new Position());

        void Push(Position p)
        {
            positions.Add(p);
            Legal = p.Legal().ToList();
            keys.Add(p.Key(Legal));
            Evaluate();
        }

        void Evaluate()
        {
            int repeats = keys.Count(k => k == keys[keys.Count-1]);
            Result = Claim = null;
            if (Legal.Count == 0)
                Result = Current.Check ? (Current.White ? "Black" : "White") + " wins by mate" : "Draw by stalemate";
            else if (Current.Insufficient()) Result = "Draw by material";
            else if (repeats >= 5) Result = "Draw by repetition";
            else if (Current.HalfMoves >= 150) Result = "Draw by 75 moves";
            else if (repeats >= 3) Claim = "Draw by repetition";
            else if (Current.HalfMoves >= 100) Claim = "Draw by 50 moves";
        }

        public void ClaimDraw()
        {
            if (Claim == null) return;
            Result = Claim;
            Claim = null;
        }

        public bool Play(Move move)
        {
            if (Result != null || !Legal.Contains(move)) return false;
            history.Add(move);
            Push(Current.After(move));
            return true;
        }

        public void Undo()
        {
            if (history.Count == 0) return;
            history.RemoveAt(history.Count-1);
            positions.RemoveAt(positions.Count-1);
            keys.RemoveAt(keys.Count-1);
            Legal = Current.Legal().ToList();
            Evaluate();
        }
    }
}
