using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

// Regenerate the transparent 6 x 2 atlas from original vector outlines.
class DrawPieces
{
    static Graphics g;
    static Brush fill, detail;
    static Pen outline, ink;

    static Point[] Points(int[] xy) => Enumerable.Range(0,xy.Length/2)
        .Select(i=>new Point(xy[i*2],xy[i*2+1])).ToArray();
    static void Shape(params int[] xy)
    {
        var p = Points(xy);
        g.FillPolygon(fill,p);
        g.DrawPolygon(outline,p);
    }
    static void Line(params int[] xy) => g.DrawLines(ink,Points(xy));
    static void Ball(int x,int y,int r)
    {
        g.FillEllipse(fill,x-r,y-r,2*r,2*r);
        g.DrawEllipse(outline,x-r,y-r,2*r,2*r);
    }
    static void Piece(int type)
    {
        switch (type)
        {
            case 0:
                Shape(30,76,39,56,41,42,59,42,61,56,70,76);
                Ball(50,34,15);
                Shape(34,48,66,48,64,54,36,54);
                break;
            case 1:
                Shape(27,75,36,45,64,45,73,75);
                Shape(21,18,33,18,33,28,43,28,43,18,57,18,57,28,67,28,67,18,79,18,79,36,68,46,32,46,21,36);
                Line(27,39,73,39);
                break;
            case 2:
                Shape(25,75,31,65,48,52,51,43,42,47,30,49,23,55,15,48,18,40,
                      33,24,31,13,43,19,51,13,53,20,65,24,75,35,80,51,79,75);
                Line(54,27,63,32,70,43,72,57);
                g.FillEllipse(detail,35,30,6,6);
                Line(21,45,23,43);
                break;
            case 3:
                Ball(50,16,6);
                Shape(26,76,39,57,61,57,74,76);
                Shape(36,58,28,48,29,39,36,30,50,19,64,30,71,39,72,48,64,58);
                Line(60,28,46,44);
                Shape(31,55,69,55,66,62,34,62);
                break;
            case 4:
                Shape(27,75,33,59,19,29,39,44,34,21,46,40,50,15,54,40,66,21,61,44,81,29,67,59,73,75);
                Ball(19,29,5); Ball(34,21,5); Ball(50,15,5); Ball(66,21,5); Ball(81,29,5);
                Line(32,56,50,53,68,56);
                Line(33,63,50,60,67,63);
                break;
            case 5:
                Shape(46,37,46,24,37,24,37,17,46,17,46,9,54,9,54,17,63,17,63,24,54,24,54,37);
                Shape(28,76,32,59,21,46,21,37,27,31,37,30,50,37,63,30,73,31,79,37,79,46,68,59,72,76);
                Line(50,37,50,55);
                Line(31,58,50,55,69,58);
                Line(32,65,50,62,68,65);
                break;
        }
        int edge = type == 0 ? 26 : 17;
        Shape(edge,87,edge+2,80,edge+9,73,91-edge,73,98-edge,80,100-edge,87);
    }

    static void Main()
    {
        using (var image = new Bitmap(1536,512))
        using (g = Graphics.FromImage(image))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var dark = Color.FromArgb(26,33,42);
            var light = Color.FromArgb(255,249,226);
            for (int row=0; row<2; row++)
            {
                fill = new SolidBrush(row==0 ? light : dark);
                detail = new SolidBrush(row==0 ? dark : light);
                outline = new Pen(dark,3.4f){LineJoin=LineJoin.Round};
                ink = new Pen(detail,3){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
                for (int i=0;i<6;i++)
                {
                    g.ResetTransform();
                    g.TranslateTransform(i*256,row*256);
                    g.ScaleTransform(2.56f,2.56f);
                    Piece(i);
                }
                fill.Dispose(); detail.Dispose(); outline.Dispose(); ink.Dispose();
            }
            image.Save("Assets/Chess/Resources/ChessPieces.png",ImageFormat.Png);
        }
    }
}
