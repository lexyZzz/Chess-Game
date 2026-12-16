using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Chess
{
    public sealed partial class ChessBoard
    {
        int reviewPly=-1;
        bool Reviewing => reviewPly>=0;
        readonly Dictionary<Position,ReviewEngine> analyses = new Dictionary<Position,ReviewEngine>();
        CancellationTokenSource cancellation;
        Task<ReviewEngine> search;
        string analysisError;
        static readonly Color Mint = new Color32(113,218,183,255);
        static readonly Color Coral = new Color32(255,139,115,255);
        static readonly string[] NavLabels = { "First", "Prev", "Next", "Last" };

        void OnDestroy()
        {
            CancelSearch();
            if (finishSound!=null) Destroy(finishSound.clip);
        }

        void CancelSearch()
        {
            cancellation?.Cancel();
            cancellation?.Dispose();
            cancellation=null;
            search=null;
        }

        void GoTo(int ply)
        {
            CancelSearch();
            reviewPly=ply;
            analysisError=null;
            Select(-1);
            if (Reviewing) PollReview();
        }

        void PollReview()
        {
            if (analysisError!=null) return;
            if (search!=null)
            {
                if (!search.IsCompleted) return;
                if (search.IsFaulted)
                {
                    Debug.LogException(search.Exception);
                    analysisError="Analysis unavailable";
                    CancelSearch();
                    return;
                }
                var ready=search.Result;
                analyses[ready.Position]=ready;
                CancelSearch();
            }
            // Only pass immutable position snapshots to the worker.
            Position next=game.At(reviewPly);
            if (analyses.ContainsKey(next))
            {
                if (reviewPly==0) return;
                next=game.At(reviewPly-1);
                if (analyses.ContainsKey(next)) return;
            }
            cancellation=new CancellationTokenSource();
            var token=cancellation.Token;
            search=Task.Run(()=>new ReviewEngine(next,token),token);
        }

        Rect Nav(int i) => new Rect(panel.x+16+i*(panel.width-24)/4,panel.yMax-122,
            (panel.width-56)/4,48);
        Rect ExitReview => new Rect(panel.x+16,panel.yMax-64,panel.width-32,48);

        void ReviewInput()
        {
            int last=game.History.Count;
            if (ExitReview.Contains(pointer)) GoTo(-1);
            else if (Nav(0).Contains(pointer)) GoTo(0);
            else if (Nav(1).Contains(pointer)) GoTo(Math.Max(0,reviewPly-1));
            else if (Nav(2).Contains(pointer)) GoTo(Math.Min(last,reviewPly+1));
            else if (Nav(3).Contains(pointer)) GoTo(last);
        }

        void DrawReview()
        {
            Box(panel,Panel,14);
            float x=panel.x+16, y=panel.y+12, w=wide ? panel.width-32 : 306;
            int last=game.History.Count;
            Position p=game.At(reviewPly);
            string end=reviewPly==last ? game.Result : null;
            string waiting=analysisError ?? "Analyzing...";
            analyses.TryGetValue(p,out var current);
            Text(new Rect(x,y,w,28),"GAME REVIEW     "+reviewPly+" / "+last,17,Gold,true);
            string move=reviewPly==0 ? "Starting position" :
                ((reviewPly+1)/2)+(p.White ? "...  " : ".  ")+game.History[reviewPly-1];
            Text(new Rect(x,y+30,w,34),move,24,Paper,true);

            string grade=reviewPly==0 ? "Opening" : waiting;
            string reason=reviewPly==0 ? "White plays first" : "";
            if (reviewPly>0 && analyses.TryGetValue(game.At(reviewPly-1),out var before))
                grade=before.Grade(game.History[reviewPly-1],out reason);
            Color tint=grade=="Blunder" || grade=="Mistake" || grade=="Missed mate" ? Coral :
                grade=="Inaccuracy" ? Gold : grade=="Brilliant" ? Color.cyan : Mint;
            Box(new Rect(x,y+70,w,70),Night,9);
            Text(new Rect(x,y+72,w,36),grade,23,tint,true);
            Text(new Rect(x,y+106,w,30),reason,17,Paper);

            float bar=y+(wide ? 168 : 148);
            bool draw=end!=null && end.StartsWith("Draw");
            int score=draw || current==null ? 0 : current.Score*(p.White ? 1 : -1);
            string value=end ?? (current==null ? waiting : current.Display(current.Score));
            Text(new Rect(x,bar,w,30),value,20,Paper,true);
            float share=.5f+.48f*(float)Math.Tanh(score/500.0);
            Box(new Rect(x,bar+36,w,16),Night,6);
            Box(new Rect(x,bar+36,w*share,16),Paper,6);
            Box(new Rect(x+w/2-1,bar+33,2,22),Gold);
            Text(new Rect(x,bar+55,w,25),"White  +",15,Paper,true,TextAnchor.MiddleLeft);
            Text(new Rect(x,bar+55,w,25),"Black  -",15,Muted,true,TextAnchor.MiddleRight);

            float top=wide ? y+278 : y+4;
            if (!wide) x=panel.xMax-w-16;
            Text(new Rect(x,top,w,30),p.White ? "TOP MOVES  /  WHITE" : "TOP MOVES  /  BLACK",16,Muted,true);
            if (end!=null || current==null)
                Text(new Rect(x,top+64,w,38),end!=null ? "Game over" : waiting,19,Paper);
            else for (int i=0;i<Math.Min(3,current.Lines.Count);i++)
            {
                var line=current.Lines[i];
                float row=top+38+i*50;
                Box(new Rect(x,row,w,44),i==0 ? Button : Night,7);
                Text(new Rect(x,row,40,44),(i+1).ToString(),16,Muted);
                Text(new Rect(x+46,row,116,44),line.Move.ToString(),21,Paper,true,TextAnchor.MiddleLeft);
                Text(new Rect(x+w-108,row,92,44),current.Display(line.Score),19,i==0 ? Mint : Paper,true,TextAnchor.MiddleRight);
            }
            Text(new Rect(x,top+192,w,26),"Local estimate  /  3-ply search",15,Muted);
            for (int i=0;i<4;i++) Control(Nav(i),NavLabels[i]);
            Control(ExitReview,"Back to game",true);
        }
    }
}
