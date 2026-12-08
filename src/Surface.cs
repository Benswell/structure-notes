using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class Surface : Panel {
    public Surface(){Dock=DockStyle.Fill;DoubleBuffered=true;Padding=new Padding(14);BackColor=Look.Page;}
    protected override void OnPaintBackground(PaintEventArgs e){
        base.OnPaintBackground(e);if(Width<20||Height<20)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Look.Round(new RectangleF(1,1,Width-3,Height-3),24))
        using(var fill=new SolidBrush(Look.Card))using(var pen=new Pen(Look.Rule)){
            g.FillPath(fill,path);g.DrawPath(pen,path);
        }
    }
    public static Surface Wrap(Control child,Padding padding){
        var s=new Surface{Padding=padding,Margin=Padding.Empty};child.Dock=DockStyle.Fill;child.BackColor=Look.Card;s.Controls.Add(child);return s;
    }
}
public class FilterPicker : ComboBox {
    public FilterPicker(){
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        MaxDropDownItems=24;
        FlatStyle=FlatStyle.Flat;BackColor=Look.ControlFill;ForeColor=Look.Ink;DrawMode=DrawMode.OwnerDrawFixed;
        DrawItem+=(o,e)=>{if(e.Index<0)return;
            using(var brush=new SolidBrush((e.State&DrawItemState.Selected)!=0?Look.Raised:Look.ControlFill))e.Graphics.FillRectangle(brush,e.Bounds);
            TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,e.Bounds,Look.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};
    }
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Parent==null?Look.Card:Parent.BackColor);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var shape=Look.Round(new Rectangle(0,0,Width-1,Height-1),9))
        using(var fill=new SolidBrush(Look.ControlFill))
        using(var border=new Pen(Focused?Look.Accent:Look.RuleStrong)){
            e.Graphics.FillPath(fill,shape);e.Graphics.DrawPath(border,shape);
        }
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(8,0,Math.Max(1,Width-33),Height),
            Look.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        int x=Width-14,y=Height/2;
        using(var pen=new Pen(Focused?Look.Accent:Look.Muted,1.6f))
            e.Graphics.DrawLines(pen,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
    }
    protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}
public class NavGlyph {
    public static void Draw(Graphics g,int which,int x,int y,Color color){
        var state=g.Save();g.TranslateTransform(x,y);g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=new Pen(color,1.5f)){
            p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
            switch(which%10){
            case 0:g.DrawEllipse(p,0,4,6,6);g.DrawEllipse(p,11,4,6,6);g.DrawLine(p,6,7,11,7);break;
            case 1:for(int i=0;i<3;i++)g.DrawRectangle(p,i*6,3,5,9);break;
            case 2:for(int i=0;i<3;i++)g.DrawLine(p,1,3+i*4,15,3+i*4);break;
            case 3:g.DrawLine(p,0,7,15,7);g.DrawLines(p,new[]{new Point(11,3),new Point(15,7),new Point(11,11)});break;
            case 4:g.DrawLine(p,5,1,3,14);g.DrawLine(p,12,1,10,14);g.DrawLine(p,1,5,16,5);g.DrawLine(p,0,10,15,10);break;
            case 5:case 6:g.DrawLines(p,new[]{new Point(2,13),new Point(8,3),new Point(15,13)});g.DrawEllipse(p,6,0,4,4);break;
            case 7:g.DrawPolygon(p,new[]{new Point(1,6),new Point(9,1),new Point(15,12),new Point(4,13)});break;
            case 8:g.DrawLine(p,2,13,2,9);g.DrawLine(p,8,13,8,5);g.DrawLine(p,14,13,14,1);break;
            case 9:g.DrawEllipse(p,1,1,10,10);g.DrawLine(p,10,10,15,14);break;
            }
        }
        g.Restore(state);
    }
}

