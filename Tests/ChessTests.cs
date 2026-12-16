using System;
using System.Linq;
using Chess;

class ChessTests
{
    static int Count(Position p, int depth) => depth == 1 ? p.Legal().Count() :
        p.Legal().Sum(m => Count(p.After(m),depth-1));

    static void Verify(string name, bool passed)
    {
        if (!passed) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    static Position Play(Position p,string moves)
    {
        foreach (var s in moves.Split(' '))
            p = p.After(p.Legal().Single(m => m.ToString() == s));
        return p;
    }

    static void Play(Match game,string moves)
    {
        foreach (var s in moves.Split(' '))
            if (!game.Play(game.Legal.Single(m => m.ToString() == s))) throw new Exception(s);
    }

    static void Main()
    {
        var start = new Position();
        Verify("Initial perft 4",Count(start,4) == 197281);
        var castle = new Position("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
        Verify("Kiwipete perft 3",Count(castle,3) == 97862);
        Verify("Rook endgame perft 4",Count(new Position("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1"),4) == 43238);
        var mate = Play(start,"f2f3 e7e5 g2g4 d8h4");
        Verify("Mate",mate.Check && !mate.Legal().Any());
        var stale = new Position("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
        Verify("Stalemate",!stale.Check && !stale.Legal().Any());
        var pinned = new Position("4r2k/8/8/3pP3/8/8/8/4K3 w - d6 0 2");
        Verify("Pinned en passant",!pinned.Legal().Any(m => m.ToString()=="e5d6"));
        var through = new Position("5r1k/8/8/8/8/8/8/4K2R w K - 0 1");
        Verify("Castling through attack",!through.Legal().Any(m => m.ToString()=="e1g1"));
        var promoted = Play(new Position("7k/P7/8/8/8/8/8/K7 w - - 0 1"),"a7a8n");
        Verify("Underpromotion",promoted[56]=='N' && promoted.Insufficient());
        var again = Play(start,"g1f3 g8f6 f3g1 f6g8");
        Verify("Repetition key",again.Key(again.Legal())==start.Key(start.Legal()) && again.HalfMoves==4);
        var game = new Match();
        Verify("Reject illegal move",!game.Play(new Move(12,36)) && game.History.Count==0);
        Play(game,"f2f3 e7e5 g2g4 d8h4");
        Verify("Mate ends game",game.Result=="Black wins by mate");
        Verify("Queen delivers mate",game.Checkmate && game.Current.Checker(31)==31);
        Verify("No stalemate finisher",!new Match(stale).Checkmate);
        var discovered=Play(new Position("7k/5K2/6B1/8/8/8/7B/7R w - - 0 1"),"h2g3");
        Verify("Discovered rook check",discovered.Checker(22)==7);
        var doubled=new Position("7k/5N2/8/8/8/8/8/K6R b - - 0 1");
        Verify("Prefer moving checker",doubled.Checker(7)==7);
        game.Undo();
        Verify("Undo mate",game.Result==null && !game.Current.White && game.History.Count==3);
        game = new Match();
        const string cycle = "g1f3 g8f6 f3g1 f6g8";
        Play(game,cycle);
        Play(game,cycle);
        Verify("Threefold claim available",game.Result==null && game.Claim!=null);
        game.ClaimDraw();
        Verify("Claim blocks moves",game.Result!=null && !game.Play(game.Legal.First()));
        game.Undo();
        Verify("Undo clears claim",game.Claim==null && game.Result==null);
        Play(game,"f6g8");
        Play(game,cycle);
        Play(game,cycle);
        Verify("Fivefold automatic draw",game.Result=="Draw by repetition");
        game = new Match(new Position("7k/8/8/8/8/8/R7/K7 w - - 99 51"));
        Play(game,"a2a3");
        Verify("50-move claim",game.Claim!=null && game.Result==null);
        game = new Match(new Position("7k/8/8/8/8/8/R7/K7 w - - 149 76"));
        Play(game,"a2a3");
        Verify("75-move draw",game.Result=="Draw by 75 moves");
        var review = new ReviewEngine(start);
        Verify("Rank all legal opening moves",review.Lines.Count==20 &&
            review.Lines.All(l=>l.Score<=review.Score && start.Legal().Contains(l.Move)));
        var trap = Play(start,"f2f3 e7e5");
        var bad = trap.Legal().Single(m=>m.ToString()=="g2g4");
        Verify("Allows mate",new ReviewEngine(trap).Grade(bad,out _)=="Blunder");
        var win = new ReviewEngine(trap.After(bad));
        Verify("Black mate sign",win.Display(win.Score)=="-M1" && win.Lines[0].Move.ToString()=="d8h4");
        Verify("Terminal analysis",new ReviewEngine(mate).Lines.Count==0 && new ReviewEngine(stale).Score==0);
        var sacrifice = new ReviewEngine(new Position("5r1k/6pp/4Q2N/8/8/8/8/K7 w - - 0 1"));
        Verify("Smothered mate sacrifice",sacrifice.Grade(sacrifice.Lines.Single(l=>l.Move.ToString()=="e6g8").Move,out _)=="Brilliant");
        var stopped = new System.Threading.CancellationToken(true);
        try { new ReviewEngine(start,stopped); throw new Exception("Did not cancel"); }
        catch (OperationCanceledException) { Verify("Cancel analysis",true); }
    }
}

