using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

// Original cut-paper title assets. Run from the project root using Unity's Mono.
class DrawTitle
{
    static Graphics g;
    static Color red=Color.FromArgb(228,16,49), black=Color.FromArgb(13,12,18),
        white=Color.FromArgb(255,248,222), shadow=Color.FromArgb(165,10,37);
    static PointF[] Points(int[] p) => Enumerable.Range(0,p.Length/2)
        .Select(i=>new PointF(p[i*2],p[i*2+1])).ToArray();
    static void Shape(Color color,params int[] p)
    {
        using(var b=new SolidBrush(color)) g.FillPolygon(b,Points(p));
    }
    static void Edge(Color color,float width,params int[] p)
    {
        using(var pen=new Pen(color,width){LineJoin=LineJoin.Bevel}) g.DrawPolygon(pen,Points(p));
    }
    static void Star(int x,int y,float s,float angle,Color color)
    {
        var save=g.Save();
        g.TranslateTransform(x,y); g.RotateTransform(angle); g.ScaleTransform(s,s);
        Shape(color,0,-55,11,-13,48,-14,17,6,30,44,0,20,-32,44,-18,7,-50,-14,-11,-12);
        g.Restore(save);
    }
    static void Word(string word,int x,int y,int w,int h,Color color,float angle=0,int stroke=0)
    {
        using(var path=new GraphicsPath())
        using(var font=new FontFamily("Impact"))
        using(var brush=new SolidBrush(color))
        using(var m=new Matrix())
        {
            path.AddString(word,font,0,180,Point.Empty,StringFormat.GenericTypographic);
            var bounds=path.GetBounds();
            m.Translate(x,y); m.Rotate(angle); m.Scale(w/bounds.Width,h/bounds.Height);
            m.Translate(-bounds.X,-bounds.Y);
            path.Transform(m);
            if(stroke>0) using(var pen=new Pen(black,stroke){LineJoin=LineJoin.Bevel}) g.DrawPath(pen,path);
            g.FillPath(brush,path);
        }
    }
    static void Knight()
    {
        int[] silhouette={793,392,861,315,913,223,966,187,955,78,1033,140,1111,54,
            1106,131,1211,102,1168,142,1348,132,1291,172,1447,194,1395,215,1544,296,
            1447,286,1584,422,1498,391,1617,580,1522,508,1590,741,1509,621,1536,786,
            1160,850,1071,773,1118,666,1218,544,1236,451,1207,407,1142,456,
            1050,470,954,508,907,565,825,563,776,500,761,456};
        Edge(black,45,silhouette);
        Edge(white,29,silhouette);
        Shape(black,silhouette);
        Shape(white,785,466,880,332,933,235,1000,208,943,276,939,311,849,413,812,484,844,540,819,519);
        Shape(white,976,112,1013,155,998,175);
        Shape(white,1027,188,1096,90,1077,171,1073,128);
        Shape(white,832,535,900,536,941,489,1034,448,942,471,901,513);
        Shape(white,840,452,883,436,858,466,848,483);
        Shape(white,952,420,1059,344,1105,322,1070,365);
        Shape(white,1009,440,1120,399,1181,329,1168,386,1124,428);
        Shape(white,1114,169,1298,151,1223,185,1356,197,1271,211,1395,271,
            1252,230,1199,198);
        Shape(white,1345,276,1490,352,1400,330,1512,495,1358,361,1401,375);
        Shape(red,1139,221,1246,242,1332,318,1263,289,1346,420,1241,313);
        Shape(white,1214,386,1288,451,1277,545,1210,674,1298,618,1182,759,1134,747,
            1162,675,1247,553,1265,463);
        Shape(white,1340,465,1398,551,1382,537,1416,699,1377,601);
        Shape(red,1137,245,989,321,897,349,993,285);
        Shape(white,982,302,1030,283,997,314,971,318);
        Shape(red,963,320,692,378,944,313);
        Shape(white,942,316,684,373,940,308);
        Shape(black,982,857,1023,762,1517,689,1576,773,1581,824,989,934);
        Shape(white,1044,775,1502,705,1523,731,1029,798);
        Shape(white,1008,840,1532,764,1558,800,991,902);
        Shape(black,1062,854,1586,766,1640,838,907,984);
        Shape(white,1020,894,1396,842,934,933);
    }
    static void Poster()
    {
        g.Clear(red);
        Shape(shadow,0,36,1101,497,0,204);
        Shape(shadow,1600,0,1600,232,1081,425);
        Shape(shadow,0,720,1002,477,0,951);
        using(var b=new SolidBrush(shadow))
        for(int y=0;y<970;y+=15)
        for(int x=0;x<1610;x+=15)
        {
            float d=Math.Min(12,Math.Max(0,(x-750)*.02f-y*.012f));
            if(x<600) d=Math.Max(0,11-y*.025f-x*.012f);
            if(d>1) g.FillEllipse(b,x+y%2*7,y,d,d);
        }
        Shape(black,0,0,644,0,0,84);
        Shape(white,0,78,340,46,0,100);
        Shape(black,1600,0,1600,232,1456,225,1558,124,1262,164);
        Shape(white,1600,65,1258,266,1600,117);
        Shape(white,1600,304,1208,370,1600,336);
        Shape(black,0,960,0,864,961,681,717,827,1600,557,1600,960);
        Shape(white,0,901,774,760,588,810,0,957);
        Shape(red,0,960,870,794,626,907,1214,808,1129,960);
        Shape(black,0,960,685,872,405,960);
        Shape(white,440,960,1082,821,932,960);
        Shape(black,508,960,1057,842,868,960);
        Star(758,134,1.24f,18,black); Star(758,134,.78f,18,white);
        Star(839,184,.5f,2,white);
        Star(776,665,1.85f,-15,black); Star(776,665,1.26f,-15,white);
        Star(784,662,.67f,-15,red); Star(677,722,.52f,12,white);
        Knight();
        Shape(red,1600,592,1238,710,1600,638);
        Shape(white,1600,626,1351,685,1600,643);
        Shape(red,1600,784,1190,886,1600,831);
        for(int row=0;row<4;row++)
        for(int col=0;col<16;col++)
        {
            int x=966+col*51+row*25, y=937-col*10+row*34;
            Shape((row+col)%2==0 ? white : black,x,y,x+51,y-10,x+76,y+24,x+25,y+34);
        }
        Shape(black,25,181,701,120,684,326,43,442,78,331);
        Shape(white,24,417,685,325,601,352,45,439);
        Word("C",55,153,141,229,white,-9,25);
        Word("H",202,128,124,237,white,3,23);
        Word("E",318,156,116,198,white,-8,21);
        Word("S",447,105,126,226,white,3,23);
        Word("S",571,123,129,196,white,-10,22);
        Shape(red,3,409,534,364,54,421);
        Star(672,338,.6f,12,white);
    }
    static void Buttons()
    {
        string[] names={"LOCAL PLAY","REVIEW","HOW TO PLAY","RESUME","BACK"};
        for(int i=0;i<names.Length;i++)
        for(int j=0;j<2;j++)
        {
            var save=g.Save();
            g.TranslateTransform(j*640,i*144);
            bool active=j==1;
            Color bg=active ? white : black, fg=active ? black : white;
            Shape(black,39,56,629,16,585,121,60,142,82,113);
            Shape(bg,44,43,620,6,568,109,30,132,64,88);
            Shape(active ? red : white,86,60,129,84,81,111,96,85);
            Word(names[i],154,50,new[]{322,215,343,223,150}[i],57,fg,-3);
            if(active)
            {
                Star(546,58,.83f,10,red); Star(546,58,.38f,10,black);
                Shape(white,0,44,60,64,24,68);
                Shape(white,5,106,53,88,33,108);
            }
            g.Restore(save);
        }
    }
    static void Render(string name,int w,int h,Action draw)
    {
        using(var bmp=new Bitmap(w,h))
        using(g=Graphics.FromImage(bmp))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            draw();
            bmp.Save("Assets/Chess/Resources/"+name+".png",ImageFormat.Png);
        }
    }
    static void Burst()
    {
        g.Clear(red);
        var rand=new Random(87);
        for (int i=0;i<100;i++)
        {
            var save=g.Save();
            g.TranslateTransform(884,351);
            g.RotateTransform(i*3.6f);
            Shape(i%7==0 ? black : shadow,rand.Next(120,580),0,1300,-rand.Next(5,75),1300,28);
            g.Restore(save);
        }
        using(var b=new SolidBrush(Color.FromArgb(105,black)))
            for(int y=0;y<720;y+=13)
            for(int x=0;x<1280;x+=13)
            {
                float d=Math.Min(11,Math.Abs(y-360)*.035f);
                g.FillEllipse(b,x+y%2*6,y,d,d);
            }
        Shape(black,0,0,1280,0,1280,30,945,55,1127,22,0,119);
        Shape(white,0,117,722,64,0,136);
        Shape(black,0,631,533,588,334,642,1280,538,1280,720,0,720);
        Shape(white,678,620,1280,546,1280,567);
        Star(1100,145,1.6f,9,black); Star(1100,145,1.1f,9,white);
        Star(1177,185,.42f,8,white);
        Star(90,536,.84f,-14,white);
    }
    static void Verdict()
    {
        Shape(black,0,110,905,16,840,105,921,95,834,255,47,314,71,231);
        Shape(white,19,303,775,254,164,320);
        Word("CHECK",38,102,416,173,white,-5,16);
        Word("MATE",455,53,395,185,red,-4,17);
        Star(871,225,.9f,12,white);
    }
    static void Main(string[] args)
    {
        if (args.Length>0)
        {
            Render("MateBurst",1280,720,Burst);
            Render("MateVerdict",928,320,Verdict);
            return;
        }
        Render("TitlePoster",1600,960,Poster);
        Render("TitleActions",1280,720,Buttons);
    }
}

