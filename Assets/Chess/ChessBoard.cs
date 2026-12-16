using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chess
{
    public sealed partial class ChessBoard : MonoBehaviour
    {
        const int Cell = 84, Size = Cell*8;
        static readonly Color Paper = new Color32(242,232,207,255);
        static readonly Color Green = new Color32(105,148,134,255);
        static readonly Color Gold = new Color32(246,195,104,255);
        static readonly Color Night = new Color32(21,30,37,255);
        static readonly Color Panel = new Color32(33,46,54,255);
        static readonly Color Muted = new Color32(165,188,188,255);
        static readonly Color Button = new Color32(51,70,78,255);

        [SerializeField] Camera boardCamera;
        [Tooltip("a1 through h8, in rank order")]
        [SerializeField] SpriteRenderer[] squares;
        [Tooltip("Starting pieces on ranks 1, 2, 7 and 8, in file order")]
        [SerializeField] SpriteRenderer[] men;

        readonly Color[] baseColors = new Color[64];
        readonly Vector3[] centers = new Vector3[64];
        readonly Vector3[] offsets = new Vector3[32];
        readonly Sprite[] original = new Sprite[32];
        readonly int[] occupants = new int[64];
        Match game;
        int selected = -1, promotion = -1;
        bool flipped, confirm;
        Texture2D pieces;
        GUIStyle label;
        float scale;
        Vector2 origin, pointer;
        Rect panel;
        bool wide;
        readonly bool[] targets = new bool[64];

        void Awake()
        {
            LoadTitle();
            LoadFinish();
            pieces = Resources.Load<Texture2D>("ChessPieces");
            for (int i=0;i<64;i++)
            {
                baseColors[i] = squares[i].color;
                centers[i] = transform.InverseTransformPoint(squares[i].transform.position);
            }
            for (int j=0;j<32;j++)
            {
                original[j] = men[j].sprite;
                offsets[j] = transform.InverseTransformPoint(men[j].transform.position) - centers[Home(j)];
            }
            game = new Match();
        }

        static int Home(int j) => j < 16 ? j : j+32;

        // Reconstruct piece identities from the move list so undo also restores
        // captured pieces, castling rooks and the original pawn after promotion.
        void SyncBoard()
        {
            for (int i=0;i<64;i++) occupants[i] = -1;
            for (int j=0;j<32;j++)
            {
                occupants[Home(j)] = j;
                men[j].sprite = original[j];
            }
            int count = Reviewing ? reviewPly : game.History.Count;
            for (int k=0;k<count;k++)
            {
                var m = game.History[k];
                int a=m.From, b=m.To, id=occupants[a];
                int home = Home(id);
                if ((home==4 || home==60) && Mathf.Abs(b-a)==2)
                {
                    int rook = b>a ? a+3 : a-4;
                    occupants[(a+b)/2] = occupants[rook];
                    occupants[rook] = -1;
                }
                bool pawn = home/8==1 || home/8==6;
                if (pawn && men[id].sprite==original[id] && a%8!=b%8 && occupants[b]<0)
                    occupants[a/8*8+b%8] = -1;
                if (m.Promotion!=0)
                    men[id].sprite = original[(home<16 ? 0 : 24)+"rnbq".IndexOf(m.Promotion)];
                occupants[b] = id;
                occupants[a] = -1;
            }

            Move last = count == 0 ? default : game.History[count-1];
            Position shown = game.At(count);
            int check = shown.Check ? shown.King(shown.White) : -1;
            for (int j=0;j<32;j++) men[j].gameObject.SetActive(false);
            for (int i=0;i<64;i++)
            {
                var center = centers[flipped ? 63-i : i];
                squares[i].transform.position = transform.TransformPoint(center);
                Color c = baseColors[i];
                if (count>0 && (i==last.From || i==last.To)) c=Color.Lerp(c,Gold,.56f);
                if (targets[i] && occupants[i]>=0) c=Color.Lerp(c,new Color32(235,124,82,255),.75f);
                if (i==selected) c=Gold;
                if (i==check) c=new Color32(237,119,99,255);
                squares[i].color=c;
                int id=occupants[i];
                if (id<0) continue;
                men[id].transform.position=transform.TransformPoint(center+offsets[id]);
                men[id].gameObject.SetActive(true);
            }
        }

        void LateUpdate()
        {
            Layout();
            float pixelsPerUnit = Cell*scale/transform.lossyScale.x;
            boardCamera.orthographicSize = Screen.height/(2*pixelsPerUnit);
            var offset = (new Vector2(Screen.width,Screen.height)*.5f-origin-Vector2.one*(368*scale))/pixelsPerUnit;
            boardCamera.transform.position = transform.position + new Vector3(offset.x,-offset.y,-10);
        }

        int Pick(Vector2 screen)
        {
            var world = boardCamera.ScreenToWorldPoint(new Vector3(screen.x,screen.y,10));
            for (int i=0;i<64;i++)
            {
                var local = squares[i].transform.InverseTransformPoint(world);
                if (Mathf.Abs(local.x)<=.5f && Mathf.Abs(local.y)<=.5f) return i;
            }
            return -1;
        }

        void Layout()
        {
            wide = Screen.width >= Screen.height;
            Vector2 design = wide ? new Vector2(Reviewing ? 1088 : 1040,736) :
                new Vector2(736,Reviewing ? 1152 : 1024);
            scale = Mathf.Min(Screen.width/design.x,Screen.height/design.y);
            origin = (new Vector2(Screen.width,Screen.height) - design*scale)*0.5f;
            panel = wide ? new Rect(736,32,Reviewing ? 320 : 272,672) :
                new Rect(32,736,672,Reviewing ? 384 : 256);
        }

        Rect ActionRect(int n) => new Rect(panel.x+16+n*(panel.width-24)/3,
            panel.yMax-66,(panel.width-48)/3,48);
        Rect ClaimRect => new Rect(panel.x+16,panel.yMax-124,panel.width-32,44);
        Rect Secondary(int i)
        {
            float step=(ClaimRect.width+8)/(game.Claim==null ? 2 : 3);
            return new Rect(ClaimRect.x+i*step,ClaimRect.y,step-8,44);
        }
        Rect Option(int n) => new Rect(168+100*n,338,92,92);
        Rect Cancel => new Rect(268,451,200,46);
        int Square(int x,int y) => flipped ? y*8+7-x : (7-y)*8+x;

        void Select(int square)
        {
            selected = square;
            promotion = -1;
            System.Array.Clear(targets,0,64);
            foreach (var m in game.Legal)
                if (m.From == selected) targets[m.To] = true;
            SyncBoard();
        }

        void Update()
        {
            if (finishing) { FinishInput(); return; }
            if (titleOpen) { TitleInput(); return; }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (promotion>=0) Select(-1);
                else if (Reviewing) GoTo(-1);
                else OpenTitle();
                return;
            }
            if (Reviewing) PollReview();
            var input = Pointer.current;
            if (input == null) return;
            Layout();
            var pos = input.position.ReadValue();
            pointer = (new Vector2(pos.x,Screen.height-pos.y)-origin)/scale;
            if (!input.press.wasPressedThisFrame) return;
            if (Reviewing) { ReviewInput(); return; }
            if (promotion >= 0)
            {
                for (int i=0;i<4;i++)
                {
                    if (!Option(i).Contains(pointer)) continue;
                    Commit(new Move(selected,promotion,"qrbn"[i]));
                    return;
                }
                if (Cancel.Contains(pointer)) Select(-1);
                return;
            }
            if (Secondary(1).Contains(pointer)) { OpenTitle(); return; }
            if (Secondary(0).Contains(pointer))
            {
                confirm=false;
                GoTo(game.History.Count);
                return;
            }
            if (ActionRect(2).Contains(pointer))
            {
                if (!confirm && game.History.Count > 0 && game.Result == null)
                {
                    confirm = true;
                    return;
                }
                game = new Match();
                analyses.Clear();
                confirm = flipped = false;
                Select(-1);
                return;
            }
            confirm = false;
            if (ActionRect(0).Contains(pointer))
            {
                analyses.Remove(game.Current);
                game.Undo();
                Select(-1);
                return;
            }
            if (ActionRect(1).Contains(pointer)) { flipped = !flipped; SyncBoard(); return; }
            if (game.Checkmate && ReplayRect.Contains(pointer)) { StartFinish(); return; }
            if (game.Result != null) return;
            if (game.Claim != null && Secondary(2).Contains(pointer))
            {
                game.ClaimDraw();
                Select(-1);
                return;
            }
            int to = Pick(pos);
            if (to<0) { Select(-1); return; }
            if (!targets[to])
            {
                Select(game.Current.Own(to) && selected != to ? to : -1);
                return;
            }
            var move = game.Legal.First(m => m.From == selected && m.To == to);
            if (move.Promotion != 0) promotion = to;
            else Commit(move);
        }

        static void Box(Rect r,Color c,float radius=0)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }

        void Text(Rect r,string value,int size,Color color,bool bold=false,
                  TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            label.normal.textColor = color;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = anchor;
            GUI.Label(r,value,label);
        }

        void Piece(Rect r,char p)
        {
            int index = "prnbqk".IndexOf(char.ToLowerInvariant(p));
            GUI.DrawTextureWithTexCoords(r,pieces,new Rect(index/6f,char.IsUpper(p) ? .5f : 0,1f/6,.5f));
        }

        void DrawBoard()
        {
            for (int y=0;y<8;y++)
            for (int x=0;x<8;x++)
            {
                var r = new Rect(32+x*Cell,32+y*Cell,Cell,Cell);
                int i = Square(x,y);
                if (targets[i] && game.Current[i]==0)
                {
                    Vector3 screen = boardCamera.WorldToScreenPoint(squares[i].transform.position);
                    Vector2 point = (new Vector2(screen.x,Screen.height-screen.y)-origin)/scale;
                    Box(new Rect(point.x-10,point.y-10,20,20),new Color(0,.16f,.16f,.42f),10);
                }
                if (x==0) Text(new Rect(0,r.y,32,Cell),(1+i/8).ToString(),16,Muted,true);
                if (y==7) Text(new Rect(r.x,704,Cell,32),"abcdefgh"[i%8].ToString(),16,Muted,true);
            }
        }

        void Control(Rect r,string title,bool accent=false)
        {
            Color c = accent ? Gold : Button;
            if (r.Contains(pointer)) c = Color.Lerp(c,Color.white,.15f);
            Box(r,c,8);
            Text(r,title,17,accent ? Night : Paper,true);
        }

        void DrawPanel()
        {
            Box(panel,Panel,14);
            float x=panel.x, y=panel.y, w=panel.width;
            Text(new Rect(x,y+14,w,26),"L O C A L    C H E S S",15,Gold,true);
            string status = game.Result ?? game.Side + " to move";
            Text(new Rect(x,y+44,w,42),status,game.Result == null ? 29 : 23,Paper,true);
            string hint = confirm ? "Restart? Press Yes to reset." :
                game.Result != null ? "Game over" :
                game.Current.Check ? "Check" :
                selected < 0 ? "Select a piece" : "Choose a destination";
            if (game.Checkmate) Control(ReplayRect,"Replay finisher");
            else Text(new Rect(x,y+88,w,28),hint,18,Muted);
            int n = game.History.Count;
            if (wide)
            {
                Box(new Rect(x+18,y+140,w-36,1),Button);
                Text(new Rect(x,y+155,w,30),"MOVE HISTORY",14,Muted,true);
                if (n==0) Text(new Rect(x,y+202,w,34),"White plays first",17,Muted);
                int rows = (n+1)/2, start = Mathf.Max(0,rows-10);
                for (int row=start;row<rows;row++)
                {
                    float top = y+196+(row-start)*34;
                    if (row%2==0) Box(new Rect(x+12,top,w-24,34),Night,5);
                    Text(new Rect(x+12,top,50,34),(row+1)+".",15,Muted);
                    for (int j=0;j<2 && 2*row+j<n;j++)
                    {
                        int k = 2*row+j;
                        Text(new Rect(x+62+j*96,top,96,34),game.History[k].ToString(),18,k==n-1 ? Gold : Paper);
                    }
                }
            }
            Control(Secondary(0),"Review");
            Control(Secondary(1),"Menu");
            if (game.Claim!=null) Control(Secondary(2),"Draw");
            Control(ActionRect(0),"Undo");
            Control(ActionRect(1),"Flip");
            Control(ActionRect(2),confirm ? "Yes" : "New",true);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Layout();
            label ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = false };
            if (titleOpen) { DrawTitle(); return; }
            if (finishing) { DrawFinish(); return; }

            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(scale,scale,1));
            DrawBoard();
            if (Reviewing) DrawReview();
            else DrawPanel();
            if (promotion >= 0)
            {
                Box(new Rect(32,32,Size,Size),new Color(0,0,0,.55f));
                Box(new Rect(132,254,472,270),Panel,16);
                Text(new Rect(132,270,472,54),"Promote pawn",28,Paper,true);
                for (int i=0;i<4;i++)
                {
                    Rect option = Option(i);
                    Box(option,option.Contains(pointer) ? Gold : Green,8);
                    Piece(option,(game.Current.White ? "QRBN" : "qrbn")[i]);
                }
                Control(Cancel,"Cancel");
            }
            GUI.matrix = previous;
        }
    }
}

