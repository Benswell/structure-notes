using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
public sealed class DeskRenderer : ToolStripProfessionalRenderer {
    public DeskRenderer(){RoundedEdges=false;}
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Look.Card);}
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
        using(var p=new Pen(Look.Rule))e.Graphics.DrawLine(p,0,e.ToolStrip.Height-1,e.ToolStrip.Width,e.ToolStrip.Height-1);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        var b=e.Item as ToolStripButton;e.TextColor=!e.Item.Enabled?Color.FromArgb(116,120,134):b!=null&&b.Checked?Look.Accent:Look.Ink;base.OnRenderItemText(e);
    }
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e){
        var btn=e.Item as ToolStripButton;
        var r=new RectangleF(0,0,e.Item.Width-1,e.Item.Height-1);if(r.Height<10||r.Width<10)return;
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        Color c=btn!=null&&btn.Checked?Look.Pale:e.Item.Selected?Look.Raised:Look.ControlFill;
        using(var path=Look.Round(r,10))using(var brush=new SolidBrush(c))e.Graphics.FillPath(brush,path);
    }
}
public class Wordmark : Control {
    readonly Font word=new Font("Microsoft YaHei UI",16,FontStyle.Bold);
    public Wordmark(){Dock=DockStyle.Fill;DoubleBuffered=true;}
    protected override void Dispose(bool disposing){if(disposing)word.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int y=Height/2;
        using(var path=Look.Round(new Rectangle(5,y-16,34,34),10))using(var brush=new SolidBrush(Look.Accent))g.FillPath(brush,path);
        using(var pen=new Pen(Color.White,2.6f)){
            g.DrawLines(pen,new[]{new Point(14,y+6),new Point(14,y-6),new Point(29,y-6),new Point(29,y+6),new Point(22,y+6),new Point(22,y)});}
        TextRenderer.DrawText(g,"结构手记",word,new Rectangle(50,0,Width-51,Height),Look.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
    }
}

