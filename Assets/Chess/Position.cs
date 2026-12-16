using System;
using System.Collections.Generic;
using System.Linq;

namespace Chess
{
    public readonly struct Move
    {
        public readonly int From, To;
        public readonly char Promotion;

        public Move(int from, int to, char promotion = '\0')
        {
            From = from;
            To = to;
            Promotion = promotion;
        }

        public static string Square(int i) => "abcdefgh"[i % 8].ToString() + (1 + i / 8);
        public override string ToString() => Square(From) + Square(To) +
            (Promotion == 0 ? "" : Promotion.ToString());
    }

    // a1 = 0, h8 = 63. Uppercase pieces belong to White.
    public sealed class Position
    {
        public const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        char[] board = new char[64];
        string rights;
        int ep;
        public bool White { get; private set; }
        public int HalfMoves { get; private set; }
        public char this[int i] => board[i];

        public Position(string fen = Start)
        {
            var fields = fen.Split(' ');
            int i = 56;
            foreach (char c in fields[0])
            {
                if (c == '/') i -= 16;
                else if (char.IsDigit(c)) i += c - '0';
                else board[i++] = c;
            }
            White = fields[1] == "w";
            rights = fields[2].Replace("-", "");
            ep = fields[3] == "-" ? -1 : fields[3][0] - 'a' + 8 * (fields[3][1] - '1');
            HalfMoves = int.Parse(fields[4]);
        }

        static readonly (int x,int y)[] Rays = {
            (1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)
        };
        static readonly (int x,int y)[] Jumps = {
            (2,1),(2,-1),(-2,1),(-2,-1),(1,2),(1,-2),(-1,2),(-1,-2)
        };

        static int Step(int i, int dx, int dy)
        {
            int x = i % 8 + dx, y = i / 8 + dy;
            return (uint)x < 8 && (uint)y < 8 ? y * 8 + x : -1;
        }

        bool Attacked(int target, bool byWhite) => Attacker(target,byWhite)>=0;

        // Prefer the moved piece in a double check. A discovered check can
        // come from a different square, including a rook moved by castling.
        public int Checker(int preferred)
        {
            int king=King(White);
            int direct=Attacker(king,!White,preferred);
            return direct>=0 ? direct : Attacker(king,!White);
        }

        int Attacker(int target, bool byWhite, int only=-1)
        {
            foreach (var d in Jumps)
            {
                int j = Step(target,d.x,d.y);
                if (j >= 0 && (only<0 || only==j) && board[j] == (byWhite ? 'N' : 'n')) return j;
            }
            foreach (var d in Rays)
            {
                bool diagonal = d.x * d.y != 0;
                int first = Step(target,d.x,d.y);
                for (int j = first; j >= 0; j = Step(j,d.x,d.y))
                {
                    char c = board[j];
                    if (c == 0) continue;
                    if (char.IsUpper(c) != byWhite || (only>=0 && only!=j)) break;
                    char p = char.ToLowerInvariant(c);
                    if (p == 'q' || p == (diagonal ? 'b' : 'r')) return j;
                    if (j == first && (p == 'k' ||
                        (p == 'p' && diagonal && d.y == (byWhite ? -1 : 1)))) return j;
                    break;
                }
            }
            return -1;
        }

        public int King(bool white) => Array.IndexOf(board,white ? 'K' : 'k');
        public bool Check => Attacked(King(White), !White);
        public bool Own(int i) => board[i] != 0 && char.IsUpper(board[i]) == White;

        IEnumerable<Move> Candidates(int i)
        {
            char p = char.ToLowerInvariant(board[i]);
            if (p == 'p')
            {
                int dy = White ? 1 : -1;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int j = Step(i,dx,dy);
                    if (j < 0 || Own(j)) continue;
                    if (dx == 0 ? board[j] != 0 : board[j] == 0 && j != ep) continue;
                    if (j < 8 || j >= 56)
                        foreach (char piece in "qrbn") yield return new Move(i,j,piece);
                    else yield return new Move(i,j);
                    if (dx == 0 && i / 8 == (White ? 1 : 6) && board[j+8*dy] == 0)
                        yield return new Move(i,j+8*dy);
                }
                yield break;
            }

            foreach (var d in p == 'n' ? Jumps : Rays)
            {
                bool diagonal = d.x * d.y != 0;
                if ((p == 'b' && !diagonal) || (p == 'r' && diagonal)) continue;
                for (int j = Step(i,d.x,d.y); j >= 0 && !Own(j); j = Step(j,d.x,d.y))
                {
                    yield return new Move(i,j);
                    if (p == 'k' || p == 'n' || board[j] != 0) break;
                }
            }

            if (p != 'k' || i != (White ? 4 : 60) || Check) yield break;
            foreach (int side in new[] { 1,-1 })
            {
                char flag = side == 1 ? 'K' : 'Q';
                if (!rights.Contains((White ? flag : char.ToLowerInvariant(flag)).ToString())) continue;
                int rook = i + (side == 1 ? 3 : -4);
                if (board[rook] != (White ? 'R' : 'r')) continue;
                if (board[i+side] != 0 || board[i+2*side] != 0 || (side < 0 && board[i-3] != 0)) continue;
                if (!Attacked(i+side,!White)) yield return new Move(i,i+2*side);
            }
        }

        public IEnumerable<Move> Legal(bool tacticalOnly = false)
        {
            for (int i = 0; i < 64; i++)
            {
                if (!Own(i)) continue;
                foreach (var move in Candidates(i))
                {
                    if (tacticalOnly && board[move.To] == 0 && move.Promotion == 0 &&
                        !(move.To == ep && char.ToLowerInvariant(board[i]) == 'p')) continue;
                    var next = After(move);
                    if (!next.Attacked(next.King(White), !White)) yield return move;
                }
            }
        }

        void RemoveRights(int square)
        {
            switch (square)
            {
                case 0: rights = rights.Replace("Q",""); break;
                case 7: rights = rights.Replace("K",""); break;
                case 56: rights = rights.Replace("q",""); break;
                case 63: rights = rights.Replace("k",""); break;
            }
        }

        // Only call with a move returned by Legal(). Preserve this position for undo.
        public Position After(Move move)
        {
            var next = (Position)MemberwiseClone();
            var b = next.board = (char[])board.Clone();
            int a = move.From, z = move.To;
            char piece = char.ToLowerInvariant(b[a]);
            next.HalfMoves = piece == 'p' || b[z] != 0 ? 0 : HalfMoves + 1;
            next.ep = -1;
            if (piece == 'p')
            {
                if (z == ep) b[z + (White ? -8 : 8)] = '\0';
                if (Math.Abs(z-a) == 16) next.ep = (a+z)/2;
            }
            if (piece == 'k')
            {
                next.rights = White ? rights.Replace("K","").Replace("Q","")
                                    : rights.Replace("k","").Replace("q","");
                if (Math.Abs(z-a) == 2)
                {
                    int rook = z > a ? a+3 : a-4;
                    b[(a+z)/2] = b[rook];
                    b[rook] = '\0';
                }
            }
            next.RemoveRights(a);
            next.RemoveRights(z);
            b[z] = move.Promotion == 0 ? b[a] :
                (White ? char.ToUpperInvariant(move.Promotion) : move.Promotion);
            b[a] = '\0';
            next.White = !White;
            return next;
        }

        public string Key(IEnumerable<Move> legal)
        {
            bool canCapture = ep >= 0 && legal.Any(m => m.To == ep &&
                char.ToLowerInvariant(board[m.From]) == 'p');
            return new string(board) + (White ? "w" : "b") + rights + (canCapture ? ep : -1);
        }

        public bool Insufficient()
        {
            int knights = 0, bishopColor = -1;
            for (int i = 0; i < 64; i++)
            {
                switch (char.ToLowerInvariant(board[i]))
                {
                    case '\0': case 'k': break;
                    case 'n': knights++; break;
                    case 'b':
                        int color = (i%8 + i/8) % 2;
                        if (bishopColor >= 0 && bishopColor != color) return false;
                        bishopColor = color;
                        break;
                    default: return false;
                }
            }
            return knights == 0 || (knights == 1 && bishopColor < 0);
        }
    }
}
