using UnityEngine;
using UnityEngine.InputSystem;

namespace Chess
{
    public sealed partial class ChessBoard
    {
        static readonly Color Ink = new Color32(13,12,18,255);
        static readonly Color Scarlet = new Color32(228,16,49,255);
        static readonly Color Cream = new Color32(255,248,222,255);
        Texture2D poster, actions;
        bool titleOpen=true, instructions;
        int choice;
        float opened;
        Vector2 lastMouse;
        bool PortraitTitle => Screen.width < Screen.height*1.1f;

        void LoadTitle()
        {
            poster=Resources.Load<Texture2D>("TitlePoster");
            actions=Resources.Load<Texture2D>("TitleActions");
            opened=Time.unscaledTime;
        }

        void OpenTitle()
        {
            confirm=false;
            Select(-1);
            choice=0;
            titleOpen=true;
            instructions=false;
            opened=Time.unscaledTime;
        }

        // Keep the same design coordinates for pointer input and rendering.
        Rect TitleFrame()
        {
            float aspect=PortraitTitle ? Mathf.Clamp((float)Screen.width/Screen.height,.5f,.83f)
                                       : Mathf.Clamp((float)Screen.width/Screen.height,1.4f,2.05f);
            float w=Mathf.Min(Screen.width,Screen.height*aspect);
            float h=w/aspect;
            return new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);
        }

        Rect TitleButton(int i)
        {
            if (PortraitTitle) return new Rect(70+i*30,649+i*184,760,171);
            return new Rect(34+i*24,406+i*140,608,137);
        }

        Rect BackButton => PortraitTitle ? new Rect(160,1060,580,130) : new Rect(540,677,520,117);

        void TitleInput()
        {
            var kb=Keyboard.current;
            bool accept=kb!=null && (kb.enterKey.wasPressedThisFrame ||
                kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            var device=Pointer.current;
            bool click=device!=null && device.press.wasPressedThisFrame;
            Vector2 mouse=lastMouse;
            if (device!=null) mouse=device.position.ReadValue();
            bool moved=(mouse-lastMouse).sqrMagnitude>1;
            lastMouse=mouse;
            Rect frame=TitleFrame();
            Vector2 point=new Vector2((mouse.x-frame.x)/frame.width*(PortraitTitle ? 900 : 1600),
                (Screen.height-mouse.y-frame.y)/frame.height*(PortraitTitle ? 1280 : 960));
            if (instructions)
            {
                if (accept || kb?.escapeKey.wasPressedThisFrame==true || (click && BackButton.Contains(point)))
                    instructions=false;
                return;
            }
            if (moved || click)
            {
                int over=-1;
                for (int i=0;i<3;i++)
                    if (TitleButton(i).Contains(point)) over=i;
                if (over>=0) choice=over;
                else if (click) return;
            }
            if (kb!=null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) choice=(choice+2)%3;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) choice=(choice+1)%3;
            }
            if (!accept && !click) return;
            if (choice==2) { instructions=true; return; }
            titleOpen=false;
            if (choice==1) GoTo(game.History.Count);
        }

        void Banner(Rect r,int row,bool active)
        {
            GUI.DrawTextureWithTexCoords(r,actions,new Rect(active ? .5f : 0,(4-row)*.2f,.5f,.2f));
        }

        void DrawTitle()
        {
            Rect frame=TitleFrame();
            bool tall=PortraitTitle;
            float width=tall ? 900 : 1600, height=tall ? 1280 : 960;
            Box(new Rect(0,0,Screen.width,Screen.height),Ink);
            var prior=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(frame.position,Quaternion.identity,
                new Vector3(frame.width/width,frame.height/height,1));
            if (tall) Box(new Rect(0,0,width,height),Scarlet);
            GUI.DrawTexture(new Rect(0,0,width,tall ? 540 : height),poster,ScaleMode.StretchToFill,false);

            if (!instructions)
            {
                for (int i=0;i<3;i++)
                {
                    Rect r=TitleButton(i);
                    float enter=Mathf.Clamp01((Time.unscaledTime-opened-i*.045f)/.24f);
                    r.x-=720*(1-enter)*(1-enter);
                    if (i==choice) r.x+=24+5*Mathf.Sin(Time.unscaledTime*5);
                    int row=i==0 && game.History.Count>0 ? 3 : i;
                    Banner(r,row,i==choice);
                }
            }
            else
            {
                Box(new Rect(0,0,width,height),new Color(0,0,0,.75f));
                float x=width/2-420, y=tall ? 102 : 116;
                Box(new Rect(x+13,y+13,840,height-2*y),Scarlet);
                Box(new Rect(x,y,840,height-2*y),Ink);
                Text(new Rect(x,y+28,840,88),"HOW TO PLAY",58,Cream,true);
                HelpLine(x,y+130,"01   /   LOCAL PLAY","Two players share the board. White starts.");
                HelpLine(x,y+(tall ? 340 : 257),"02   /   MOVE","Pick a piece, then a marked square to move.");
                HelpLine(x,y+(tall ? 550 : 384),"03   /   WIN","Checkmate the king so it cannot escape check.");
                if (tall) HelpLine(x,y+760,"04   /   REVIEW","Step through moves and see the top replies.");
                Banner(BackButton,4,true);
            }
            GUI.matrix=prior;
        }

        void HelpLine(float x,float y,string heading,string detail)
        {
            Text(new Rect(x+58,y,730,44),heading,30,Coral,true,TextAnchor.MiddleLeft);
            Text(new Rect(x+58,y+45,730,48),detail,29,Cream,false,TextAnchor.MiddleLeft);
        }
    }
}
