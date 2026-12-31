using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public enum Glyph { None, Compass, Book, Lab, Play, Search, Arrow, Stack, List, Graph, Code, Film, Keys, Reset, Calendar }

public static class Symbols {
    public static void Draw(Graphics g, Glyph icon, float cx, float cy, Color color, float size=20) {
        if(icon==Glyph.None)return;
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform(cx-size/2,cy-size/2);
        g.ScaleTransform(size/20,size/20);
        using(var p=new Pen(color,1.55f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
        using(var b=new SolidBrush(color)) {
            switch(icon) {
            case Glyph.Compass:
                g.DrawEllipse(p,2,2,16,16);
                g.DrawPolygon(p,new[]{new Point(14,6),new Point(11,11),new Point(6,14),new Point(9,9)});
                break;
            case Glyph.Calendar:
                using(var outline=Look.Round(new Rectangle(2,4,16,14),5))g.DrawPath(p,outline);
                g.DrawLine(p,2,8,18,8);g.DrawLine(p,6,2,6,6);g.DrawLine(p,14,2,14,6);
                g.DrawLines(p,new[]{new Point(7,13),new Point(9,15),new Point(13,11)});break;
            case Glyph.Book:
                g.DrawBezier(p,2,4,5,3,8,3,10,5);g.DrawBezier(p,10,5,13,3,15,3,18,4);
                g.DrawBezier(p,2,15,5,14,8,14,10,16);g.DrawBezier(p,10,16,13,14,15,14,18,15);
                g.DrawLine(p,2,4,2,15);g.DrawLine(p,10,5,10,16);g.DrawLine(p,18,4,18,15);
                break;
            case Glyph.Lab:
                g.DrawLine(p,10,7,10,10);g.DrawLine(p,5,10,15,10);g.DrawLine(p,5,10,5,13);g.DrawLine(p,15,10,15,13);
                foreach(int i in new[]{0,1,2})using(var path=Look.Round(new Rectangle(i==0?7:i==1?2:12,i==0?2:13,6,5),2))g.DrawPath(p,path);
                break;
            case Glyph.Play:
                using(var q=Look.Round(new Rectangle(2,4,16,13),5))g.DrawPath(p,q);
                g.FillPolygon(b,new[]{new PointF(8,7),new PointF(13.5f,10.5f),new PointF(8,14)});break;
            case Glyph.Search:g.DrawEllipse(p,2,2,12,12);g.DrawLine(p,13,13,17,17);break;
            case Glyph.Arrow:g.DrawLine(p,3,10,17,10);g.DrawLines(p,new[]{new Point(11,4),new Point(17,10),new Point(11,16)});break;
            case Glyph.List:g.DrawEllipse(p,1,7,6,6);g.DrawEllipse(p,13,7,6,6);g.DrawLine(p,7,10,13,10);break;
            case Glyph.Stack:
                g.DrawPolygon(p,new[]{new Point(2,6),new Point(10,2),new Point(18,6),new Point(10,10)});
                for(int y=10;y<=14;y+=4)g.DrawLines(p,new[]{new Point(2,y),new Point(10,y+4),new Point(18,y)});
                break;
            case Glyph.Graph:
                g.DrawLine(p,4,14,10,5);g.DrawLine(p,10,5,16,14);g.DrawLine(p,4,14,16,14);
                g.FillEllipse(b,1,11,6,6);g.FillEllipse(b,7,2,6,6);g.FillEllipse(b,13,11,6,6);break;
            case Glyph.Code:
                g.DrawLines(p,new[]{new Point(5,6),new Point(1,10),new Point(5,14)});
                g.DrawLines(p,new[]{new Point(15,6),new Point(19,10),new Point(15,14)});g.DrawLine(p,12,3,8,17);break;
            case Glyph.Film:
                g.DrawEllipse(p,2,2,16,16);g.FillPolygon(b,new[]{new Point(8,6),new Point(14,10),new Point(8,14)});break;
            case Glyph.Keys:
                using(var r=Look.Round(new Rectangle(1,4,18,12),4))g.DrawPath(p,r);
                for(int y=7;y<=10;y+=3)for(int x=4;x<=16;x+=3)g.FillEllipse(b,x-.7f,y-.7f,1.4f,1.4f);
                g.DrawLine(p,7,13,13,13);break;
            case Glyph.Reset:
                g.DrawArc(p,3,3,14,14,-132,290);g.DrawLines(p,new[]{new Point(4,1),new Point(4,6),new Point(9,6)});break;
            }
        }
        g.Restore(state);
    }
    public static void Box(Graphics g,RectangleF rect,Color fill,int diameter,Color edge) {
        using(var path=Look.Round(rect,diameter))
        using(var brush=new SolidBrush(fill)){
            g.FillPath(brush,path);
            if(edge.A>0)using(var pen=new Pen(edge))g.DrawPath(pen,path);
        }
    }
    public static void Text(Graphics g,string s,Font font,Rectangle r,Color color,TextFormatFlags align=TextFormatFlags.Left) {
        if(r.Width<1||r.Height<1)return;
        TextRenderer.DrawText(g,s,font,r,color,align|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|
            TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
    }
}

public class StudioButton : Button {
    public bool Navigation, TabStyle;
    public Glyph Icon;
    public string Hint="";
    protected bool hot, down;
    public StudioButton() {
        DoubleBuffered=true;
        SetStyle(ControlStyles.ResizeRedraw,true);
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);down=hot=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e) {
        if(Width<4||Height<4)return;
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.Clear(Parent==null?Look.Page:Parent.BackColor);
        var bg=!Enabled?Look.ControlFill:down?FlatAppearance.MouseDownBackColor:hot?FlatAppearance.MouseOverBackColor:BackColor;
        if(TabStyle){
            bool selected=BackColor==Look.Pale;
            var tone=selected?Look.Accent:hot?Look.Ink:Look.Muted;
            if(hot||Focused&&ShowFocusCues)
                Symbols.Box(g,new Rectangle(2,5,Width-5,Height-12),Look.Card,14,Focused&&ShowFocusCues?Look.Accent:Color.Transparent);
            Symbols.Draw(g,Icon,Width<100?14:19,Height/2f-2,tone,18);
            Symbols.Text(g,Text,Font,new Rectangle(Width<100?29:35,0,Width-32,Height-4),tone);
            if(selected)Symbols.Box(g,new Rectangle(7,Height-3,Width-14,3),Look.Accent,3,Color.Transparent);
            return;
        }
        Symbols.Box(g,new Rectangle(0,0,Width-1,Height-1),bg,Navigation?17:14,
            Focused&&ShowFocusCues?Look.Accent:bg==Look.ControlFill?Look.RuleStrong:Color.Transparent);
        var fg=Enabled?ForeColor:Look.Disabled;
        if(Icon!=Glyph.None)Symbols.Draw(g,Icon,22,Height/2f,fg==Look.Body?Look.Muted:fg);
        bool left=Navigation||TextAlign==ContentAlignment.MiddleLeft||Icon!=Glyph.None;
        int x=Icon!=Glyph.None?43:left?13:3;
        int end=Hint.Length>0?(Hint.StartsWith("P")?40:60):4;
        Symbols.Text(g,Text,Font,new Rectangle(x,0,Width-x-end,Height),fg,left?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter);
        if(Hint.Length>0){
            using(var f=Look.Mono(9.5f,FontStyle.Regular)){
                bool action=!Hint.StartsWith("P");
                int w=Hint.Length>3?54:31;
                if(action)Symbols.Box(g,new Rectangle(Width-w-9,Height/2-11,w,22),Look.Side,10,Look.Rule);
                Symbols.Text(g,Hint,f,new Rectangle(Width-w-9,0,w,Height),action?Look.Body:Look.Faint,TextFormatFlags.HorizontalCenter);
            }
        }
    }
}

public class BookHeader : Control {
    public int Step;
    public string Section="",Heading="",Intro="",Kind="";
    readonly Font title=Look.Ui(21,FontStyle.Bold),meta=Look.Ui(9.5f,FontStyle.Regular),lead=Look.Ui(10.5f,FontStyle.Regular);
    public BookHeader(){DoubleBuffered=true;Dock=DockStyle.Fill;Margin=Padding.Empty;ResizeRedraw=true;}
    protected override void Dispose(bool d){if(d){title.Dispose();meta.Dispose();lead.Dispose();}base.Dispose(d);}
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.Clear(Look.Page);g.SmoothingMode=SmoothingMode.AntiAlias;
        int offset=Step>0?148:0;
        Symbols.Draw(g,Glyph.Stack,11,11,Look.Accent,16);
        Symbols.Text(g,Section,meta,new Rectangle(27,0,Width-30-offset,21),Look.Muted);
        Symbols.Text(g,Heading,title,new Rectangle(0,22,Width-6-offset,41),Look.Ink);
        Symbols.Text(g,Intro,lead,new Rectangle(2,63,Width-8,27),Look.Body);
        if(Step<=0)return;
        int x=Width-136;
        Symbols.Text(g,Step>3?"练习完成":"指针练习     "+Step+" / 3",meta,new Rectangle(x,6,135,22),Step>3?Look.Success:Look.Muted,TextFormatFlags.Right);
        for(int i=0;i<3;i++){
            Color c=i<Step-1?Look.Success:i==Step-1?Look.Accent:Look.RuleStrong;
            Symbols.Box(g,new Rectangle(x+46*i,37,42,4),c,4,Color.Transparent);
        }
    }
}
