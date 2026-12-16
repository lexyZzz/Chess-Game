using UnityEngine;
using UnityEngine.InputSystem;

namespace Chess
{
    public sealed partial class ChessBoard
    {
        const float HitTime=1.32f, RevealTime=2.52f;
        const float KingSize=392;
        static readonly Vector2 Crown=new Vector2(890,350);
        static readonly string[] FinishButtons={"Replay","Review","Board","New game"};
        Texture2D burst, verdict;
        AudioSource finishSound;
        bool finishing;
        float finishStart;
        int checker, defeated;
        char hero, king;
        Rect ReplayRect => new Rect(panel.center.x-94,panel.y+88,188,36);

        void LoadFinish()
        {
            burst=Resources.Load<Texture2D>("MateBurst");
            verdict=Resources.Load<Texture2D>("MateVerdict");
            finishSound=gameObject.AddComponent<AudioSource>();
            finishSound.playOnAwake=false;
            finishSound.spatialBlend=0;
            finishSound.clip=MakeSting();
        }

        // A rising sweep, a descending bass transient, scattered high chimes
        // and a lower accent timed to the victory lettering.
        static AudioClip MakeSting()
        {
            const int rate=24000;
            var samples=new float[rate*4];
            var noise=new System.Random(31);
            float filtered=0;
            for (int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate, hit=t-HitTime, end=t-RevealTime;
                float white=(float)noise.NextDouble()*2-1;
                filtered+=.16f*(white-filtered);
                float value=0;
                if (hit<0)
                {
                    float gain=t/HitTime;
                    value=gain*gain*(filtered*.6f+.1f*Mathf.Sin(260*t+220*t*t));
                }
                else
                {
                    value=.53f*Mathf.Exp(-4*hit)*Mathf.Sin(305*hit+19*(1-Mathf.Exp(-43*hit)));
                    value+=white*.38f*Mathf.Exp(-18*hit);
                    for (int n=0;n<7;n++)
                    {
                        float s=hit-.035f*n*n;
                        if (s>0) value+=.055f*Mathf.Sin((5600+1173*n)*s)*Mathf.Exp(-12*s);
                    }
                }
                if (end>=0)
                    value+=Mathf.Exp(-4*end)*(.29f*Mathf.Sin(415*end)+.14f*Mathf.Sin(620*end)+filtered*.27f);
                samples[i]=value*.65f;
            }
            var clip=AudioClip.Create("Crown break",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void Commit(Move move)
        {
            if (!game.Play(move)) return;
            Select(-1);
            if (game.Checkmate) StartFinish();
        }

        void StartFinish()
        {
            var p=game.Current;
            checker=p.Checker(game.History[game.History.Count-1].To);
            if (checker<0) return;
            defeated=p.King(p.White);
            hero=p[checker];
            king=p[defeated];
            finishStart=Time.unscaledTime;
            finishing=true;
            finishSound.Play();
        }

        float FinishScale => Mathf.Min(Screen.width/1280f,Screen.height/720f);
        Vector2 FinishOrigin => new Vector2(Screen.width,Screen.height)*.5f-new Vector2(640,360)*FinishScale;
        static Rect FinishButton(int n) => new Rect(165+n*241,612,226,76);

        void FinishInput()
        {
            var device=Pointer.current;
            bool click=device!=null && device.press.wasPressedThisFrame;
            if (device!=null)
            {
                Vector2 pos=device.position.ReadValue();
                pointer=(new Vector2(pos.x,Screen.height-pos.y)-FinishOrigin)/FinishScale;
            }
            var kb=Keyboard.current;
            bool escape=kb?.escapeKey.wasPressedThisFrame==true;
            float t=Time.unscaledTime-finishStart;
            if (t<RevealTime)
            {
                if (click || escape || kb?.spaceKey.wasPressedThisFrame==true)
                {
                    finishSound.Stop();
                    finishStart=Time.unscaledTime-RevealTime-.4f;
                }
                return;
            }
            if (!click && !escape) return;
            int action=escape ? 2 : -1;
            for (int i=0;i<4;i++) if (click && FinishButton(i).Contains(pointer)) action=i;
            if (action<0) return;
            finishSound.Stop();
            finishing=false;
            if (action==0) StartFinish();
            if (action==1) GoTo(game.History.Count);
            if (action==3)
            {
                game=new Match();
                analyses.Clear();
                flipped=confirm=false;
                Select(-1);
            }
        }

        static float Ease(float t,float start,float duration) =>
            Mathf.SmoothStep(0,1,Mathf.Clamp01((t-start)/duration));

        static Rect Centered(Vector2 center,float size) =>
            new Rect(center.x-size/2,center.y-size/2,size,size);

        Vector2 OnStage(int square)
        {
            var screen=boardCamera.WorldToScreenPoint(men[occupants[square]].transform.position);
            return (new Vector2(screen.x,Screen.height-screen.y)-FinishOrigin)/FinishScale;
        }

        // Rotate around a point in the cinematic's design coordinates.
        static Matrix4x4 Turn(Vector2 pivot,float angle) =>
            Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-pivot);

        void Actor(char piece,Vector2 center,float size,float angle)
        {
            var m=GUI.matrix;
            GUI.matrix=m*Turn(center,angle);
            var r=Centered(center,size);
            var color=GUI.color;
            GUI.color=new Color(0,0,0,.48f);
            Piece(new Rect(r.x+13,r.y+16,size,size),piece);
            GUI.color=color;
            Piece(r,piece);
            GUI.matrix=m;
        }

        // Sample the king's actual atlas cell in fragments. Each shard has
        // its own launch speed and spin, with a shared gravity acceleration.
        void BreakCrown(float age)
        {
            if (age>1.12f) return;
            float t=Mathf.Max(0,age-.075f);
            float flight=.36f*t+1.1f*t*t;
            var m=GUI.matrix;
            var tint=GUI.color;
            GUI.color=new Color(1,1,1,1-Ease(age,.8f,.3f));
            const int columns=7,rows=9;
            const float w=KingSize/columns,h=KingSize/rows;
            for (int j=0;j<rows;j++)
            for (int i=1;i<columns-1;i++)
            {
                int seed=(j*31+i*73)%53;
                Vector2 offset=new Vector2((i-3)*w,(j-4)*h);
                Vector2 velocity=new Vector2(280+offset.x*3+seed*7,offset.y*3-420+seed*8);
                Vector2 pos=Crown+offset+velocity*flight+Vector2.up*(680*flight*flight);
                GUI.matrix=m*Turn(pos,(seed-26)*23*flight);
                Rect uv=new Rect((5+i/(float)columns)/6,(king=='K' ? .5f : 0)+(rows-j-1)*.5f/rows,
                    1f/(columns*6),.5f/rows);
                GUI.DrawTextureWithTexCoords(new Rect(pos.x-w/2,pos.y-h/2,w+.5f,h+.5f),pieces,uv);
            }
            GUI.matrix=m;
            GUI.color=tint;
        }

        void Impact(float age)
        {
            if (age<-.14f || age>.9f) return;
            var m=GUI.matrix;
            GUI.matrix=m*Turn(Crown,-16);
            float width=1800*Ease(age,-.14f,.17f);
            float height=46*(1-Ease(age,.03f,.23f));
            if (height>0)
            {
                Box(new Rect(0,350-height,width,height*2),Ink);
                Box(new Rect(0,350-height*.5f,width,height),Cream);
            }
            if (age>=0)
            {
                for (int i=0;i<41;i++)
                {
                    GUI.matrix=m*Turn(Crown,i*137.51f);
                    float dist=age*(420+i%9*120);
                    float length=(26+i%7*26)*(1-Ease(age,.1f,.8f));
                    Box(new Rect(Crown.x+dist,Crown.y,length,4+i%6),i%3==0 ? Ink : Cream);
                }
            }
            GUI.matrix=m;
        }

        void DrawFinish()
        {
            float t=Time.unscaledTime-finishStart, age=t-HitTime;
            float enter=Ease(t,.22f,.51f), strike=Ease(t,1.08f,.24f);
            float recover=Ease(age,.21f,.83f);
            var prior=GUI.matrix;
            var color=GUI.color;
            var screen=new Rect(0,0,Screen.width,Screen.height);
            Box(screen,new Color(0,0,0,enter));
            float shake=age<0 ? 0 : 17*(1-Ease(age,0,.36f));
            Vector2 jitter=new Vector2(Mathf.Sin(121*t),Mathf.Cos(95*t))*shake;
            float s=FinishScale;
            GUI.matrix=Matrix4x4.TRS(FinishOrigin+jitter*s,Quaternion.identity,new Vector3(s,s,1));
            GUI.color=new Color(1,1,1,Mathf.Min(1,2*enter));
            GUI.DrawTexture(new Rect(0,0,1280,720),burst);
            GUI.color=color;
            float cell=Cell*scale/s;
            Vector2 wind=new Vector2(335-94*Ease(t,.72f,.36f),346);
            Vector2 lead=Vector2.Lerp(OnStage(checker),wind,enter);
            lead=Vector2.Lerp(lead,new Vector2(745,353),strike);
            lead.y-=Mathf.Sin(strike*Mathf.PI)*84;
            lead=Vector2.Lerp(lead,new Vector2(238,342),recover);
            if (age<0) Actor(king,Vector2.Lerp(OnStage(defeated),Crown,enter),Mathf.Lerp(cell,KingSize,enter),0);
            else BreakCrown(age);
            float tilt=-17*Ease(t,.72f,.35f)+38*strike-29*recover;
            Actor(hero,lead,Mathf.Lerp(cell,416,enter)+80*recover,tilt);
            Impact(age);

            if (t<RevealTime)
                Text(new Rect(918,638,330,56),"TAP TO SKIP",23,Cream,true);
            else
            {
                float slam=1-Ease(t,RevealTime,.19f);
                GUI.DrawTexture(new Rect(408-150*slam,120-100*slam,842+300*slam,290+104*slam),verdict);
                Box(new Rect(505,421,635,92),Ink);
                Text(new Rect(505,421,635,92),game.Current.White ? "BLACK WINS" : "WHITE WINS",55,Cream,true);
                for (int i=0;i<4;i++)
                {
                    Rect r=FinishButton(i);
                    bool highlight=r.Contains(pointer) || i==3;
                    Box(r,highlight ? Cream : Scarlet);
                    Text(r,FinishButtons[i],31,highlight ? Ink : Cream,true);
                }
            }
            GUI.matrix=prior;
        }
    }
}
