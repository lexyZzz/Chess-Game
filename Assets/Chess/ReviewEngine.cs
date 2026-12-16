using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace Chess
{
    // Scores inside the search are centipawns for the player to move.
    public sealed class ReviewEngine
    {
        const int Mate = 30000, Infinity = 32000;
        readonly CancellationToken stop;
        public readonly Position Position;
        public readonly List<Line> Lines = new List<Line>();
        public readonly int Score;

        public readonly struct Line
        {
            public readonly Move Move;
            public readonly int Score;
            public Line(Move move,int score) { Move=move; Score=score; }
        }

        public ReviewEngine(Position p, CancellationToken token = default)
        {
            Position = p;
            stop = token;
            stop.ThrowIfCancellationRequested();
            if (p.Insufficient() || p.HalfMoves>=150 && p.Legal().Any()) return;
            // A full window per root move keeps lower-ranked scores comparable.
            foreach (Move m in p.Legal())
                Lines.Add(new Line(m,-Search(p.After(m),1,-Infinity,Infinity)));
            Lines.Sort((a,b)=>b.Score.CompareTo(a.Score));
            Score = Lines.Count>0 ? Lines[0].Score : p.Check ? -Mate : 0;
        }

        static int Value(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case 'p': return 100;
                case 'n': return 320;
                case 'b': return 335;
                case 'r': return 500;
                case 'q': return 900;
                default: return 0;
            }
        }

        static int Evaluate(Position p)
        {
            int score=0;
            for (int i=0;i<64;i++)
            {
                char c=p[i];
                if (c==0) continue;
                int file=i%8, rank=char.IsUpper(c) ? i/8 : 7-i/8;
                int center=14-Math.Abs(2*file-7)-Math.Abs(2*rank-7);
                int v=Value(c);
                switch (char.ToLowerInvariant(c))
                {
                    case 'p': v+=rank*rank*2+center*2; break;
                    case 'n': v+=center*5; break;
                    case 'b': v+=center*3; break;
                    case 'r': if (rank==6) v+=20; break;
                    case 'k': v+=rank==0 && (file==2 || file==6) ? 35 : -center*2; break;
                }
                score+=p.Own(i) ? v : -v;
            }
            return score;
        }

        // Three plies plus up to two extra captures, promotions or check evasions.
        int Search(Position p,int ply,int alpha,int beta)
        {
            stop.ThrowIfCancellationRequested();
            bool check=p.Check;
            if (p.Insufficient()) return 0;
            if (ply>=3 || p.HalfMoves>=150)
            {
                if (!p.Legal().Any()) return check ? -Mate+ply : 0;
                if (p.HalfMoves>=150) return 0;
                int stand=Evaluate(p);
                if (ply==5) return stand;
                if (!check)
                {
                    if (stand>=beta) return stand;
                    alpha=Math.Max(alpha,stand);
                }
            }
            bool tactical=ply>=3 && !check;
            var moves=p.Legal(tactical).ToList();
            if (!tactical && moves.Count==0) return check ? -Mate+ply : 0;
            int Priority(Move m) => Value(p[m.To])*10 + Value(m.Promotion) - Value(p[m.From])/10;
            moves.Sort((a,b)=>Priority(b).CompareTo(Priority(a)));
            foreach (Move m in moves)
            {
                int score=-Search(p.After(m),ply+1,-beta,-alpha);
                if (score>=beta) return score;
                alpha=Math.Max(alpha,score);
            }
            return alpha;
        }

        public static bool IsMate(int score) => Math.Abs(score)>Mate-100;
        public string Display(int score)
        {
            int white=Position.White ? score : -score;
            if (IsMate(white))
                return (white>0 ? "+" : "-")+"M"+((Mate-Math.Abs(white)+1)/2);
            return (white/100.0).ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture);
        }

        public string Grade(Move played,out string reason)
        {
            int score=Lines.First(l=>l.Move.Equals(played)).Score;
            int loss=Score-score;
            reason="Best was "+Lines[0].Move;
            if (Lines.Count==1) { reason="Only legal move"; return "Forced"; }
            if (loss==0)
            {
                // Require a unique strong move offering a net minor piece or more.
                // The search must still hold the position against accepting it.
                if (score>=0 && score-Lines[1].Score>=100 &&
                    Value(Position[played.From])-Value(Position[played.To])>=300 &&
                    Position.After(played).Legal().Any(m=>m.To==played.To))
                {
                    reason="Strong piece sacrifice";
                    return "Brilliant";
                }
                reason=IsMate(score) && score>0 ? "Forces checkmate" : "Matches the top score";
                return "Best";
            }
            if (IsMate(score) && score<0 && !IsMate(Score)) return "Blunder";
            if (IsMate(Score) && Score>0 && !IsMate(score)) return "Missed mate";
            if (loss>=200) return "Blunder";
            if (loss>=100) return "Mistake";
            if (loss>=50) return "Inaccuracy";
            if (loss>=20) return "Good";
            return "Excellent";
        }
    }
}
